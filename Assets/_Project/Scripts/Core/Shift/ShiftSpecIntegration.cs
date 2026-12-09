using System;
using DollShop.Core.Spec;

namespace DollShop.Core
{
    public sealed partial class ShiftSession
    {
        public SpecSessionRuntime Spec { get; private set; }
        public event Action<string, string> OnSpecEvent;
        public float SpecSpeed => config.specDay > 0 ? (Spec?.State.clockSpeed > 0 ? Spec.State.clockSpeed : config.specMinutesPerSecond) : 480 / config.durationSeconds;
        public float SpecMinute => (config.specDay > 0 ? config.specStartMinute : 1320) + Elapsed * SpecSpeed + (Spec?.State.clockOffset ?? 0);
        public string SpecEndingId => Spec?.State.endingId;
        public float InitialSanity => config.specDay > 0 ? config.specInitialSanity : config.maxSanity;
        public void ReportSpecAction(string action)
        {
            if (!CanAct || Spec == null || string.IsNullOrWhiteSpace(action)) return;
            Spec.Tick(action);
            Spec.Tick(); // Actions are pulses; a later identical action must be able to fire again.
            if (Remaining <= 0 && Phase != ShiftPhase.Ended && (!CampaignMode || HasWork && config.specDay <= 7)) FinishFromSpecClock();
            OnChanged?.Invoke();
        }
        public void ResolveSpecRule(string ruleId, bool violated)
        {
            if (!CanAct) return;
            Spec?.ResolveRule(ruleId, violated);
            if (Remaining <= 0 && Phase != ShiftPhase.Ended && (!CampaignMode || HasWork && config.specDay <= 7)) FinishFromSpecClock();
            OnChanged?.Invoke();
        }
        internal void NotifySpecEvent(string id, string presentation) { Story?.ApplyEvent(id); OnSpecEvent?.Invoke(id,presentation); }
        internal void SetSpecSanity(float value) { Sanity = Math.Max(0, Math.Min(MaxSanity, value)); }
        internal void FinishFromSpec(bool restart) => End(restart);
        private void FinishFromSpecClock() { Spec?.Tick(dayEnd: true); if (Phase != ShiftPhase.Ended && !CampaignMode) End(false); }
    }
}
