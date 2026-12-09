using System;
using System.Collections.Generic;

namespace DollShop.Core
{
    public enum ShiftPhase { Review, Repair, ReadyToPlace, Waiting, Ended }
    public enum Oddity { None, Note, Appearance, Motion, Assault, Fire, Wander }
    public enum ResponseTool { Thread, Scissors, Blanket }
    public enum RepairAction { Prepare, Seam, Button, Cut }
    public enum ObservationTarget { Request, DollTurn, Monitor }

    [Serializable]
    public sealed class ShiftConfig
    {
        public float durationSeconds = 300, abnormalChance = .25f, maxSanity = 100;
        public float passiveDrainPerSecond = .035f, acceptanceShock = 25;
        public float incidentDrainPerSecond = .4f, incidentDelay = 18, incidentDeadline = 25;
        public float faintRestore = 55, faintTimeLoss = 40, movementSeconds = 3;
        public float repairRecovery = 3, wrongToolPenalty = 5, approachShock = 8;
        public int faintLimit = 3, slotCount = 6, damagePenalty = 30, noAccidentBonus = 50;
        public int orderCount = 9;
        public float minimumAccuracy = 60;
        public int specDay;
        public bool campaignMode, nonWorkDay, openingStory;
        public float specStartMinute, specMinutesPerSecond, specInitialSanity;
        public ShiftTemplate[] templates = Array.Empty<ShiftTemplate>();

        public void Validate()
        {
            if (specDay != 0 && (specDay < 1 || specDay > 10 || float.IsNaN(specMinutesPerSecond) || float.IsInfinity(specMinutesPerSecond) ||
                (specMinutesPerSecond < 0 || specMinutesPerSecond == 0 && !nonWorkDay) || float.IsNaN(specStartMinute) || float.IsInfinity(specStartMinute) || specStartMinute < 0 ||
                float.IsNaN(specInitialSanity) || float.IsInfinity(specInitialSanity) || specInitialSanity < 0 || specInitialSanity > maxSanity))
                throw new ArgumentException("명세서 날짜/시간/정신력 설정이 올바르지 않습니다.");
            foreach (float value in new[] { durationSeconds, abnormalChance, maxSanity, passiveDrainPerSecond,
                acceptanceShock, incidentDrainPerSecond, incidentDelay, incidentDeadline, faintRestore,
                faintTimeLoss, movementSeconds, repairRecovery, wrongToolPenalty, approachShock, minimumAccuracy })
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0)
                    throw new ArgumentException("영업 설정에는 유한한 양수 또는 0만 사용할 수 있습니다.");
            if ((!nonWorkDay && durationSeconds <= 0) || maxSanity <= 0 || slotCount < 1 || orderCount < 0 || (!nonWorkDay && orderCount < 1) ||
                abnormalChance < 0 || abnormalChance > 1 || incidentDeadline <= 0 || incidentDelay < 0 ||
                faintLimit < 1 || faintRestore <= 0 || templates == null || templates.Length == 0)
                throw new ArgumentException("영업 설정이 올바르지 않습니다.");
            foreach (var t in templates)
            {
                if (t == null || string.IsNullOrEmpty(t.name) || t.steps == null || t.steps.Length == 0 || t.price < 0)
                    throw new ArgumentException("수선 템플릿에 이름, 단계, 가격이 필요합니다.");
                if (t.actions != null && t.actions.Length > 0 && t.actions.Length != t.steps.Length)
                    throw new ArgumentException("수선 단계와 조작 종류의 개수가 일치해야 합니다.");
                for (int i = 0; i < t.steps.Length; i++)
                    if (!Enum.IsDefined(typeof(RepairAction), t.ActionAt(i)))
                        throw new ArgumentException("알 수 없는 수선 조작입니다.");
                if (t.ActionAt(t.steps.Length - 1) == RepairAction.Prepare)
                    throw new ArgumentException("마지막 단계에는 수선 미니게임이 필요합니다.");
            }
        }
    }

    [Serializable]
    public sealed class ShiftTemplate
    {
        public string id, name, variant, note, suspiciousNote, story;
        public bool mandatory;
        public string[] steps;
        public RepairAction[] actions;
        public int price;
        public float targetSeconds;
        public RepairAction ActionAt(int step) => actions != null && actions.Length > 0
            ? actions[step] : step == steps.Length - 1 ? RepairAction.Seam : RepairAction.Prepare;
    }

    public sealed class ShiftOrder
    {
        public int Id { get; }
        public ShiftTemplate Template { get; }
        // Rule state. The UI must never expose this as an "abnormal" label before discovery.
        public Oddity Oddity { get; }
        public bool HasEarlyClue => Oddity == Oddity.Note || Oddity == Oddity.Appearance || Oddity == Oddity.Motion;
        public bool RequestRead { get; internal set; }
        public bool TurnedAround { get; internal set; }
        public bool MonitorChecked { get; internal set; }
        public bool ExtraCheckbox => Oddity == Oddity.Note && RequestRead;
        public bool ExtraSeam => Oddity == Oddity.Appearance;
        public bool ChangedPose => Oddity == Oddity.Motion && TurnedAround;
        public bool CameraMismatch => Oddity == Oddity.Motion && MonitorChecked;
        public bool ExtraButton => Oddity == Oddity.Appearance && MonitorChecked;
        public string Note => Oddity == Oddity.Note ? Template.suspiciousNote : Template.note;
        internal ShiftOrder(int id, ShiftTemplate template, Oddity oddity)
        { Id = id; Template = template; Oddity = oddity; }
    }

    public sealed class DisplayDoll
    {
        public ShiftOrder Order { get; }
        public bool Damaged { get; internal set; }
        public bool Resolved { get; internal set; }
        public bool IncidentActive { get; internal set; }
        public float SecondsOnShelf { get; internal set; }
        public float IncidentSeconds { get; internal set; }
        public int ApproachStage { get; internal set; }
        internal DisplayDoll(ShiftOrder order) { Order = order; }
    }

    public readonly struct ShiftClue
    {
        public readonly int Slot;
        public readonly Oddity Kind;
        public readonly string Message;
        public ShiftClue(int slot, Oddity kind, string message) { Slot = slot; Kind = kind; Message = message; }
    }

    public readonly struct ShiftReport
    {
        public readonly int Earned, Penalty, Bonus, Completed, Rejected, Faints;
        public readonly bool RestartRequired;
        public int Total => Earned - Penalty + Bonus;
        public ShiftReport(int earned, int penalty, int bonus, int completed, int rejected, int faints, bool restart)
        { Earned = earned; Penalty = penalty; Bonus = bonus; Completed = completed; Rejected = rejected; Faints = faints; RestartRequired = restart; }
    }
}
