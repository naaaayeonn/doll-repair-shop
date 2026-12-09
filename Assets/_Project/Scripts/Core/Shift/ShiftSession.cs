using System;
using System.Collections.Generic;

namespace DollShop.Core
{
    /// <summary>One shift; instance-owned state makes reload, retry and deterministic tests independent.</summary>
    public sealed partial class ShiftSession
    {
        private readonly ShiftConfig config;
        private readonly Random random;
        private readonly DisplayDoll[] slots;
        private readonly IReadOnlyList<DisplayDoll> readOnlySlots;
        private int issued, pendingReward, earned, penalty, completed, rejected, secondsShown = -1;
        private float repairStartedAt;
        private float accuracySum;
        private int scoredSteps;
        private bool fainting;
        public event Action OnChanged;
        public event Action<string> OnNotice;
        public event Action<ShiftClue> OnClueEmitted;
        public event Action<int> OnFaint;
        public event Action<ShiftReport> OnEnded;
        public ShiftPhase Phase { get; private set; }
        public ShiftOrder Current { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => config.nonWorkDay ? 0 : config.specDay > 0 ? Math.Max(0,
            (config.specStartMinute + config.durationSeconds * config.specMinutesPerSecond - SpecMinute) / SpecSpeed)
            : Math.Max(0, config.durationSeconds - Elapsed);
        public float Duration => config.durationSeconds;
        public float CollectionSeconds => config.incidentDelay + config.incidentDeadline;
        public int FaintLimit => config.faintLimit;
        public float FaintTimeLoss => config.faintTimeLoss;
        public float Sanity { get; private set; }
        public float MaxSanity => config.maxSanity;
        public int Money => earned - penalty;
        public int Faints { get; private set; }
        public int RepairStep { get; private set; }
        public RepairAction CurrentRepairAction => Current == null ? RepairAction.Prepare : Current.Template.ActionAt(RepairStep);
        public int Completed => completed;
        public int OrderCount => config.orderCount;
        public bool Paused { get; private set; }
        public RoomId Room { get; private set; } = RoomId.WORKSHOP;
        public RoomId? WatchedRoom { get; private set; }
        public IReadOnlyList<DisplayDoll> Slots => readOnlySlots;
        public ShiftReport? Report { get; private set; }
        public bool CanAct => !StoryBlocksWork && !Paused && Phase != ShiftPhase.Ended && (!CampaignMode || Progress.phase == CampaignDayPhase.Working);
        public int ActiveIncidents
        {
            get { int count = 0; foreach (var doll in slots) if (doll != null && doll.IncidentActive) count++; return count; }
        }

        public ShiftSession(ShiftConfig settings, int seed, DollShop.Core.Spec.GameSpecDatabase specDatabase = null)
        {
            settings.Validate(); config = settings; initialSeed = seed; random = new Random(seed);
            slots = new DisplayDoll[config.slotCount]; readOnlySlots = Array.AsReadOnly(slots);
            Sanity = config.maxSanity; IssueNext();
            if (config.specDay > 0)
            {
                Sanity = config.specInitialSanity;
                var database = specDatabase != null ? specDatabase : DollShop.Core.Spec.GameSpecDatabase.Load();
                if (database != null) Spec = new DollShop.Core.Spec.SpecSessionRuntime(this, database, config.specDay);
                if (CampaignMode && config.specDay == 10) Progress.phase = CampaignDayPhase.Ending;
                if (CampaignMode) Spec?.State.campaign.Set("FLAG_STORY_LOCK", true);
            }
        }

        private void IssueNext()
        {
            if (issued >= config.orderCount) { Current = null; Phase = ShiftPhase.Waiting; return; }
            var template = config.templates[issued % config.templates.Length];
            var oddity = random.NextDouble() < config.abnormalChance ? (Oddity)random.Next(1, 7) : Oddity.None;
            Current = new ShiftOrder(++issued, template, oddity);
            if (CampaignMode && Spec != null) { Spec.State.campaign.Set("FLAG_BEFORE_PHOTO", false); Spec.State.campaign.Set("FLAG_AFTER_PHOTO", false); }
            RepairStep = 0; accuracySum = 0; scoredSteps = 0; Phase = ShiftPhase.Review;
        }

        public void SetPaused(bool value) { Paused = value; OnChanged?.Invoke(); }

        public void Advance(float seconds)
        {
            if (!CanAdvanceClock || float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0) return;
            // Bounded steps give identical rules with uneven frame rates and prevent skipping deadlines.
            while (seconds > 0 && CanAdvanceClock)
            {
                float dt = Math.Min(.1f, seconds); seconds -= dt; Elapsed += dt;
                Drain(config.passiveDrainPerSecond * dt * (config.specDay > 0 ? SpecSpeed / config.specMinutesPerSecond : 1));
                Spec?.Tick();
                if (Phase == ShiftPhase.Ended) break;
                for (int i = 0; i < slots.Length && Phase != ShiftPhase.Ended; i++) AdvanceDoll(i, dt);
                if (Phase == ShiftPhase.Ended) break;
                if (Remaining <= 0 && (!CampaignMode || config.specDay <= 7)) { FinishFromSpecClock(); break; }
                int second = (int)Elapsed;
                if (second != secondsShown) { secondsShown = second; OnChanged?.Invoke(); }
            }
        }

        public void Observe(ObservationTarget target)
        {
            if(!CanAct || Current==null) return;
            if(target==ObservationTarget.Request) Current.RequestRead=true;
            else if(target==ObservationTarget.DollTurn) Current.TurnedAround=true;
            else if(target==ObservationTarget.Monitor) Current.MonitorChecked=true;
            if (target == ObservationTarget.DollTurn && Enum.TryParse<DollId>(Current.Template.variant, out var doll))
                NoteSystem.Discover(doll, ClueChannel.SIGHT);
            ReportSpecAction(target == ObservationTarget.DollTurn ? "인형_돌려보기" : target == ObservationTarget.Request ? "의뢰서_확인" : "모니터_확인");
            OnChanged?.Invoke();
        }

        public bool Accept()
        {
            if (!CanAct || Room != RoomId.WORKSHOP || Phase != ShiftPhase.Review) return false;
            Phase = ShiftPhase.Repair; repairStartedAt = Elapsed;
            if (Current.HasEarlyClue)
            {
                OnNotice?.Invoke("인형을 받아 든 순간, 차가운 기운이 손목을 타고 올라왔다.");
                Drain(config.acceptanceShock);
            }
            OnChanged?.Invoke(); return true;
        }

        public bool Reject()
        {
            if (!CanAct || MandatoryOrder || Room != RoomId.WORKSHOP || (Phase != ShiftPhase.Review && Phase != ShiftPhase.Repair)) return false;
            Story?.Rejected(Current.Id); rejected++; IssueNext(); CheckCampaignWorkCleared(); OnNotice?.Invoke("의뢰를 돌려보냈습니다. 수입은 없습니다."); OnChanged?.Invoke(); return true;
        }

        public bool PrepareStep(int orderId, int step)
        {
            if (!CanRepair(orderId) || step != RepairStep || CurrentRepairAction != RepairAction.Prepare || RepairStep >= Current.Template.steps.Length - 1) return false;
            RepairStep++; OnChanged?.Invoke(); return true;
        }

        private bool CanRepair(int id) => CanAct && Room == RoomId.WORKSHOP && Phase == ShiftPhase.Repair && Current?.Id == id;

        public bool SubmitRepair(int orderId, float accuracy)
        {
            if (!CanRepair(orderId) || RepairStep != Current.Template.steps.Length - 1) return false;
            return CompleteRepairStep(orderId, RepairStep, accuracy);
        }

        public bool CompleteRepairStep(int orderId, int step, float accuracy)
        {
            if (!CanRepair(orderId) || step != RepairStep || CurrentRepairAction == RepairAction.Prepare ||
                float.IsNaN(accuracy) || float.IsInfinity(accuracy) || accuracy < 0 || accuracy > 100) return false;
            if (accuracy < config.minimumAccuracy)
            { OnNotice?.Invoke("수선이 불안정합니다. 표시된 부위를 다시 작업해 주세요."); return false; }
            accuracySum += accuracy; scoredSteps++;
            if (RepairStep < Current.Template.steps.Length - 1)
            {
                RepairStep++; OnNotice?.Invoke("작업 완료. 다음 수선 단계를 진행하세요.");
                OnChanged?.Invoke(); return true;
            }
            accuracy = accuracySum / scoredSteps;
            float speed = Elapsed - repairStartedAt <= Current.Template.targetSeconds ? 1.2f : 1f;
            float quality = accuracy >= 95 ? 1.5f : accuracy >= 80 ? 1.2f : 1;
            pendingReward = (int)Math.Round(Current.Template.price * speed * quality);
            Phase = ShiftPhase.ReadyToPlace; Sanity = Math.Min(MaxSanity, Sanity + config.repairRecovery);
            ReportSpecAction("수리_완료");
            OnNotice?.Invoke("수선 완료. 진열실의 빈 칸을 눌러 배치하세요."); OnChanged?.Invoke(); return true;
        }

        public bool Place(int index)
        {
            if (!CanAct || Room != RoomId.SHOWROOM || Phase != ShiftPhase.ReadyToPlace || index < 0 || index >= slots.Length) return false;
            if (slots[index] != null) { OnNotice?.Invoke("이미 인형이 놓여 있는 자리입니다."); return false; }
            Story?.Placed(Current.Id);
            slots[index] = new DisplayDoll(Current); earned += pendingReward; pendingReward = 0; completed++;
            IssueNext(); CheckCampaignWorkCleared(); OnNotice?.Invoke("진열 완료. 수선료가 지급되었습니다."); OnChanged?.Invoke(); return true;
        }

        public bool Collect(int index)
        {
            if (!CanAct || Room != RoomId.SHOWROOM || index < 0 || index >= slots.Length || slots[index] == null) return false;
            var doll = slots[index];
            if (doll.IncidentActive || doll.SecondsOnShelf < config.incidentDelay + config.incidentDeadline)
            { OnNotice?.Invoke("아직 인수 시간이 아닙니다. 이상 징후를 먼저 살펴보세요."); return false; }
            slots[index] = null; OnNotice?.Invoke("손님이 인형을 찾아갔습니다."); OnChanged?.Invoke(); return true;
        }

        public bool Move(RoomId target)
        {
            if (!CanAct || Room == target) return false;
            WatchedRoom = null; Room = target; Advance(config.movementSeconds); OnChanged?.Invoke(); return true;
        }

        public void Watch(RoomId? room)
        {
            if (room.HasValue && (!CanAct || !Enum.IsDefined(typeof(RoomId),room.Value))) return;
            WatchedRoom = room; OnChanged?.Invoke();
            if (room.HasValue) DiscoverWatchedClues();
        }

        public bool RespondAtDoor()
        {
            if (!CanAct) return false;
            int target = -1;
            for (int i = 0; i < slots.Length; i++) {
                var doll = slots[i];
                if (doll == null || !doll.IncidentActive || doll.Order.Oddity != Oddity.Wander || doll.ApproachStage < 2) continue;
                if (target < 0 || doll.IncidentSeconds > slots[target].IncidentSeconds) target = i;
            }
            if (target >= 0) return Respond(target, ResponseTool.Thread);
            OnNotice?.Invoke("현관에는 아직 아무도 없습니다."); return false;
        }

        public bool Respond(int index, ResponseTool tool)
        {
            if (!CanAct || index < 0 || index >= slots.Length || slots[index] == null || !slots[index].IncidentActive) return false;
            var doll = slots[index];
            var requiredRoom = doll.Order.Oddity == Oddity.Wander && doll.ApproachStage >= 2 ? RoomId.FRONT : RoomId.SHOWROOM;
            if (Room != requiredRoom || WatchedRoom.HasValue) { OnNotice?.Invoke("해당 방으로 이동해 직접 대응해야 합니다."); return false; }
            var correctTool = doll.Order.Oddity == Oddity.Fire ? ResponseTool.Blanket :
                doll.Order.Oddity == Oddity.Assault ? ResponseTool.Scissors : ResponseTool.Thread;
            if (tool != correctTool) { OnNotice?.Invoke("도구가 맞지 않습니다. 상황 설명을 확인하세요."); Drain(config.wrongToolPenalty); OnChanged?.Invoke(); return false; }
            doll.Resolved = true; doll.IncidentActive = false;
            if (Enum.TryParse<DollId>(doll.Order.Template.variant, out var id)) NoteSystem.Discover(id, ClueChannel.TRACE);
            OnNotice?.Invoke("이상 행동이 멈췄습니다."); OnChanged?.Invoke(); return true;
        }

        private void AdvanceDoll(int index, float dt)
        {
            var doll = slots[index]; if (doll == null) return;
            doll.SecondsOnShelf += dt;
            if (doll.Resolved || doll.Order.Oddity < Oddity.Assault) return;
            if (!doll.IncidentActive)
            {
                if (doll.SecondsOnShelf < config.incidentDelay) return;
                doll.IncidentActive = true; doll.ApproachStage = 1;
                EmitClue(index, doll, doll.Order.Oddity == Oddity.Assault ? "인형의 실이 옆 칸으로 뻗었다. 가위로 끊어야 한다." :
                    doll.Order.Oddity == Oddity.Fire ? "선반 아래에 연기가 고인다. 방염포로 덮어야 한다." : "진열대 한 칸이 비었다. 실로 묶을 준비를 하자.");
            }
            Drain(config.incidentDrainPerSecond * dt);
            if (Phase == ShiftPhase.Ended) return;
            var room = doll.Order.Oddity == Oddity.Wander && doll.ApproachStage >= 2 ? RoomId.FRONT : RoomId.SHOWROOM;
            if (doll.Order.Oddity == Oddity.Wander && WatchedRoom == room) return;
            doll.IncidentSeconds += dt;
            if (doll.Order.Oddity == Oddity.Wander)
            {
                int stage = Math.Min(3, 1 + (int)(doll.IncidentSeconds / (config.incidentDeadline / 3)));
                if (stage != doll.ApproachStage)
                {
                    doll.ApproachStage = stage;
                    EmitClue(index, doll, stage == 2 ? "현관에 인형의 그림자가 남았다. 실로 묶어 접근을 막자." : "문 바로 앞에서 바늘 소리가 들린다.");
                    Drain(config.approachShock);
                }
            }
            if (doll.IncidentSeconds < config.incidentDeadline || Phase == ShiftPhase.Ended) return;
            doll.IncidentActive = false; doll.Resolved = true;
            if (doll.Order.Oddity == Oddity.Wander) Drain(config.acceptanceShock);
            else
            {
                bool damaged = false;
                for (int i = index / 3 * 3; i < Math.Min(slots.Length, index / 3 * 3 + 3); i++)
                {
                    if (i == index || slots[i] == null || slots[i].Damaged) continue;
                    slots[i].Damaged = true; penalty += config.damagePenalty; damaged = true;
                    if (doll.Order.Oddity == Oddity.Assault) break;
                }
                if (!damaged && doll.Order.Oddity == Oddity.Fire) { doll.Damaged = true; penalty += config.damagePenalty; }
            }
            OnNotice?.Invoke("대응 시간을 놓쳤습니다. 인형과 정산 내역을 확인하세요."); OnChanged?.Invoke();
        }

        private void EmitClue(int index, DisplayDoll doll, string message)
        { DiscoverWatchedClues(); OnClueEmitted?.Invoke(new ShiftClue(index, doll.Order.Oddity, message)); OnChanged?.Invoke(); }

        private void DiscoverWatchedClues()
        {
            if (!CanAct || !WatchedRoom.HasValue) return;
            foreach (var doll in slots) {
                if (doll == null || !doll.IncidentActive) continue;
                var room = doll.Order.Oddity == Oddity.Wander && doll.ApproachStage >= 2 ? RoomId.FRONT : RoomId.SHOWROOM;
                if (WatchedRoom == room && Enum.TryParse<DollId>(doll.Order.Template.variant, out var id))
                    NoteSystem.Discover(id, ClueChannel.SOUND);
            }
        }

        private void Drain(float amount)
        {
            Sanity = Math.Max(0, Sanity - Math.Max(0, amount));
            if (Sanity > 0 || fainting || Phase == ShiftPhase.Ended) return;
            Spec?.Tick();
            if (Phase == ShiftPhase.Ended || Sanity > 0) return;
            if (CampaignMode) return; // Campaign failure has one owner: SpecCampaignEvaluator.
            fainting = true; Faints++; OnFaint?.Invoke(Faints);
            if (Faints >= config.faintLimit) End(true);
            else
            {
                Sanity = Math.Min(MaxSanity, config.faintRestore);
                // Consume the blackout in the same simulation; threats still advance.
                Advance(config.faintTimeLoss);
            }
            fainting = false; OnChanged?.Invoke();
        }

        private void End(bool restart)
        {
            if (Phase == ShiftPhase.Ended) return;
            Phase = ShiftPhase.Ended; WatchedRoom = null;
            int bonus = penalty == 0 && Faints == 0 && completed > 0 ? config.noAccidentBonus : 0;
            Report = new ShiftReport(earned, penalty, bonus, completed, rejected, Faints, restart);
            OnChanged?.Invoke(); OnEnded?.Invoke(Report.Value);
        }
    }
}
