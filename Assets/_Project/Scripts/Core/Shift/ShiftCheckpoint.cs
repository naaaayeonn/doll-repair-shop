using System;
using System.Collections.Generic;
using UnityEngine;

namespace DollShop.Core
{
    [Serializable]
    public sealed class ShiftCheckpoint
    {
        public string config;
        public int seed, issued, pendingReward, earned, penalty, completed, rejected, faints, repairStep, scoredSteps;
        public float elapsed, sanity, repairStartedAt, accuracySum;
        public ShiftPhase phase;
        public RoomId room;
        public SavedShiftOrder current;
        public SavedDisplayDoll[] slots;
        public bool restartRequired;
        public Spec.SpecRuntimeState specState;
        public CampaignProgression progression;
    }

    [Serializable]
    public sealed class SavedShiftOrder
    {
        public int id;
        public string templateId;
        public Oddity oddity;
        public bool requestRead, turnedAround, monitorChecked;
    }

    [Serializable]
    public sealed class SavedDisplayDoll
    {
        public SavedShiftOrder order;
        public bool damaged, resolved, incidentActive;
        public float secondsOnShelf, incidentSeconds;
        public int approachStage;
    }

    public sealed partial class ShiftSession
    {
        private readonly int initialSeed;

        public ShiftCheckpoint Capture() => new ShiftCheckpoint {
            config = JsonUtility.ToJson(config), seed = initialSeed, issued = issued,
            pendingReward = pendingReward, earned = earned, penalty = penalty, completed = completed,
            rejected = rejected, faints = Faints, repairStep = RepairStep, scoredSteps = scoredSteps,
            elapsed = Elapsed, sanity = Sanity, repairStartedAt = repairStartedAt, accuracySum = accuracySum,
            phase = Phase, room = Room, current = SaveOrder(Current), slots = CaptureSlots(),
            restartRequired = Report?.RestartRequired ?? false,
            progression = JsonUtility.FromJson<CampaignProgression>(JsonUtility.ToJson(Progress)),
            specState = Spec == null ? null : JsonUtility.FromJson<DollShop.Core.Spec.SpecRuntimeState>(JsonUtility.ToJson(Spec.State))
        };

        private SavedDisplayDoll[] CaptureSlots()
        {
            var result = new SavedDisplayDoll[slots.Length];
            for (int i = 0; i < slots.Length; i++) {
                var doll = slots[i];
                // JsonUtility does not preserve null class elements: an empty order represents an empty slot.
                result[i] = new SavedDisplayDoll();
                if (doll == null) continue;
                result[i] = new SavedDisplayDoll { order = SaveOrder(doll.Order), damaged = doll.Damaged,
                    resolved = doll.Resolved, incidentActive = doll.IncidentActive,
                    secondsOnShelf = doll.SecondsOnShelf, incidentSeconds = doll.IncidentSeconds, approachStage = doll.ApproachStage };
            }
            return result;
        }

        private static SavedShiftOrder SaveOrder(ShiftOrder order) => order == null ? null : new SavedShiftOrder {
            id = order.Id, templateId = order.Template.id, oddity = order.Oddity,
            requestRead = order.RequestRead, turnedAround = order.TurnedAround, monitorChecked = order.MonitorChecked
        };

        public static ShiftSession Restore(ShiftConfig config, ShiftCheckpoint saved, DollShop.Core.Spec.GameSpecDatabase specDatabase = null)
        {
            if (saved == null || !CompatibleConfig(config, saved.config))
                throw new ArgumentException("수선 데이터가 변경되어 이 저장을 이어갈 수 없습니다.");
            config.Validate();
            if (saved.slots == null || saved.slots.Length != config.slotCount || saved.issued < (config.nonWorkDay ? 0 : 1) || saved.issued > config.orderCount ||
                !Enum.IsDefined(typeof(ShiftPhase), saved.phase) || !Enum.IsDefined(typeof(RoomId), saved.room) ||
                saved.repairStep < 0 || saved.completed < 0 || saved.rejected < 0 || saved.completed + saved.rejected > saved.issued ||
                saved.faints < 0 || saved.scoredSteps < 0 || saved.pendingReward < 0 || saved.earned < 0 || saved.penalty < 0)
                throw new ArgumentException("저장된 영업 상태가 올바르지 않습니다.");
            foreach (float value in new[] { saved.elapsed, saved.sanity, saved.repairStartedAt, saved.accuracySum })
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0) throw new ArgumentException("저장 수치 오류");
            if (saved.sanity > config.maxSanity || saved.repairStartedAt > saved.elapsed) throw new ArgumentException("저장 범위 오류");

            var session = new ShiftSession(config, saved.seed, specDatabase);
            // Reproduce only the random draws; no rewards, observations or other gameplay events run here.
            while (session.issued < saved.issued) session.IssueNext();
            session.Current = session.RestoreOrder(saved.current);
            if ((saved.phase == ShiftPhase.Review || saved.phase == ShiftPhase.Repair || saved.phase == ShiftPhase.ReadyToPlace) && session.Current == null)
                throw new ArgumentException("진행 중인 의뢰가 없습니다.");
            if (session.Current != null && (session.Current.Id != saved.issued || saved.repairStep >= session.Current.Template.steps.Length))
                throw new ArgumentException("수선 단계 오류");
            var ids = new HashSet<int>();
            if (session.Current != null) ids.Add(session.Current.Id);
            for (int i = 0; i < saved.slots.Length; i++) {
                var slot = saved.slots[i];
                var order = session.RestoreOrder(slot?.order);
                if (order == null) continue;
                if (!ids.Add(order.Id) || order.Id > saved.issued || slot.approachStage < 0 || slot.approachStage > 3 ||
                    !FiniteNonnegative(slot.secondsOnShelf) || !FiniteNonnegative(slot.incidentSeconds)) throw new ArgumentException("진열 상태 오류");
                session.slots[i] = new DisplayDoll(order) { Damaged = slot.damaged, Resolved = slot.resolved,
                    IncidentActive = slot.incidentActive, SecondsOnShelf = slot.secondsOnShelf,
                    IncidentSeconds = slot.incidentSeconds, ApproachStage = slot.approachStage };
            }
            session.pendingReward = saved.pendingReward; session.earned = saved.earned; session.penalty = saved.penalty;
            session.completed = saved.completed; session.rejected = saved.rejected; session.Faints = saved.faints;
            session.RepairStep = saved.repairStep; session.scoredSteps = saved.scoredSteps;
            session.Elapsed = saved.elapsed; session.Sanity = saved.sanity;
            session.repairStartedAt = saved.repairStartedAt; session.accuracySum = saved.accuracySum;
            session.Phase = saved.phase; session.Room = saved.room;
            session.Spec?.Restore(saved.specState);
            if (saved.progression != null) {
                if (!Enum.IsDefined(typeof(CampaignDayPhase), saved.progression.phase)) throw new ArgumentException("저장된 하루 진행 위치가 올바르지 않습니다.");
                session.Progress = JsonUtility.FromJson<CampaignProgression>(JsonUtility.ToJson(saved.progression));
            }
            if (session.Phase == ShiftPhase.Ended) {
                int bonus = saved.penalty == 0 && saved.faints == 0 && saved.completed > 0 ? config.noAccidentBonus : 0;
                session.Report = new ShiftReport(saved.earned, saved.penalty, bonus, saved.completed, saved.rejected, saved.faints, saved.restartRequired);
            }
            if(config.openingStory && (session.Progress.story==null || session.Progress.story.completed==null || session.Progress.story.effects==null || session.Progress.story.nodeIndex<0 || session.Progress.story.occurrence<0))throw new ArgumentException("저장된 장면 상태가 올바르지 않습니다.");
            if(config.openingStory && !string.IsNullOrEmpty(session.Progress.story?.activeScene)) {
                if(session.Story.Scene==null || session.Story.Node==null)throw new ArgumentException("저장된 장면 위치가 올바르지 않습니다.");
            }
            return session;
        }

        // Art and request copy can change without invalidating an otherwise identical shift.
        // IDs, order, repair steps/actions, prices, timing and all rule settings still match exactly.
        private static bool CompatibleConfig(ShiftConfig current, string savedJson)
        {
            string currentJson = JsonUtility.ToJson(current);
            if (savedJson == currentJson) return true;
            if (string.IsNullOrEmpty(savedJson)) return false;
            ShiftConfig previous;
            try { previous = JsonUtility.FromJson<ShiftConfig>(savedJson); }
            catch (ArgumentException) { return false; }
            if (previous?.templates == null || current?.templates == null ||
                previous.templates.Length != current.templates.Length) return false;
            // A carried start value is irrelevant once the actual checkpoint sanity has been restored.
            previous.specInitialSanity = current.specInitialSanity;
            for (int i = 0; i < current.templates.Length; i++)
            {
                var before = previous.templates[i];
                var after = current.templates[i];
                if (before == null || after == null || before.id != after.id) return false;
                before.name = after.name;
                before.variant = after.variant;
                before.note = after.note;
                before.suspiciousNote = after.suspiciousNote;
                before.story = after.story;
            }
            return JsonUtility.ToJson(previous) == currentJson;
        }

        private static bool FiniteNonnegative(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;
        private ShiftOrder RestoreOrder(SavedShiftOrder saved)
        {
            if (saved == null || saved.id == 0) return null;
            if (saved.id < 1 || saved.id > config.orderCount || !Enum.IsDefined(typeof(Oddity), saved.oddity))
                throw new ArgumentException("의뢰 정보 오류");
            var template = config.templates[(saved.id - 1) % config.templates.Length];
            if (template.id != saved.templateId) throw new ArgumentException("의뢰 템플릿 오류");
            return new ShiftOrder(saved.id, template, saved.oddity) {
                RequestRead = saved.requestRead, TurnedAround = saved.turnedAround, MonitorChecked = saved.monitorChecked
            };
        }
    }
}
