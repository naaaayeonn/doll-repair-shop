using System;
using System.Collections.Generic;
using DollShop.Core.Spec;
using UnityEngine;

namespace DollShop.Core
{
    public enum CampaignDayPhase { Intro, Manual, Working, Outro, NightRecord, Complete, Ending }
    [Serializable] public sealed class CampaignProgression
    {
        public CampaignDayPhase phase = CampaignDayPhase.Intro;
        public string scenePosition;
        public StoryProgress story=new StoryProgress();
        public bool settlementApplied;
    }
    [Serializable] public sealed class DayStartCheckpoint
    {
        public int day, gold;
        public ShiftCheckpoint shift;
    }
    // Runtime leases are deliberately absent from saves. The saved day phase restores story locks;
    // a closed settings/book overlay must never leave a permanent lock after loading.
    public sealed class StoryClockLocks
    {
        private readonly HashSet<object> owners = new HashSet<object>();
        public bool IsLocked => owners.Count > 0;
        public IDisposable Acquire()
        {
            var owner = new object(); owners.Add(owner); return new Lease(() => owners.Remove(owner));
        }
        private sealed class Lease : IDisposable
        {
            private Action release;
            public Lease(Action release) { this.release = release; }
            public void Dispose() { var action = release; release = null; action?.Invoke(); }
        }
    }
    public sealed partial class ShiftSession
    {
        public CampaignProgression Progress { get; private set; } = new CampaignProgression();
        public StoryClockLocks ClockLocks { get; } = new StoryClockLocks();
        public bool CampaignMode => config.campaignMode;
        public bool HasWork => !config.nonWorkDay;
        public bool ClockLocked => ClockLocks.IsLocked || CampaignMode &&
            (StoryBlocksWork || Progress.phase != CampaignDayPhase.Working || Equals(Spec?.State.campaign.Get("FLAG_STORY_LOCK", false), true));
        public bool CanAdvanceClock => CanAct && HasWork && !ClockLocked;
        public int Handled => completed + rejected;

        public void BindCampaign(CampaignState previous)
        {
            if (!CampaignMode || Spec == null) return;
            var state = JsonUtility.FromJson<CampaignState>(JsonUtility.ToJson(previous ?? new CampaignState()));
            state.Initialize(Spec.Database);
            state.Set("DAY", config.specDay); state.Set("FLAG_DAY_WORK_CLEARED", false);
            state.Set("FLAG_STORY_LOCK", Progress.phase != CampaignDayPhase.Working);
            state.Set("STAT_MONEY", GameState.Gold);
            state.Set("FLAG_BEFORE_PHOTO", false); state.Set("FLAG_AFTER_PHOTO", false);
            Spec.State.campaign = state;
            PublishRules();
        }
        private void PublishRules()
        {
            if (Spec == null) return;
            string route = Convert.ToString(Spec.State.campaign.Get("ROUTE", "NONE"));
            foreach (var rule in Spec.Database.rules)
                if (rule != null && rule.active && rule.day <= config.specDay && config.specDay <= 9 &&
                    (rule.route == "COMMON" || rule.route == route) && !Spec.State.campaign.publishedRuleIds.Contains(rule.id))
                    Spec.State.campaign.publishedRuleIds.Add(rule.id);
        }
        public bool FinishArrival()
        {
            if(StoryBlocksWork)return false;
            if (!CampaignMode || Progress.phase != CampaignDayPhase.Intro) return false;
            Progress.phase = CampaignDayPhase.Manual; OnChanged?.Invoke(); return true;
        }
        public bool BeginCampaignWork()
        {
            if (!CampaignMode || Progress.phase != CampaignDayPhase.Manual || Paused) return false;
            Spec.State.campaign.Set("FLAG_MANUAL_CONFIRMED", true);
            Spec.State.campaign.Set("FLAG_STORY_LOCK", false);
            Sanity = InitialSanity; Progress.phase = CampaignDayPhase.Working;
            PublishRules(); OnChanged?.Invoke(); return true;
        }
        // Story stages 4-6 call this after their required authored events/choices, not on a timer.
        public bool CompleteAuthoredDay()
        {
            if (!CampaignMode || StoryBlocksWork || Progress.phase != CampaignDayPhase.Working || Paused || ClockLocks.IsLocked ||
                config.specDay == 10 || config.specDay >= 2 && config.specDay <= 7) return false;
            if (config.specDay == 1 && !Equals(Spec.State.campaign.Get("FLAG_MANUAL_CONFIRMED", false), true)) return false;
            ClearCampaignWork(); return true;
        }
        private void CheckCampaignWorkCleared()
        {
            if (CampaignMode && config.specDay >= 2 && config.specDay <= 7 && Handled >= OrderCount) ClearCampaignWork();
        }
        private void ClearCampaignWork()
        {
            Spec.State.campaign.Set("FLAG_DAY_WORK_CLEARED", true);
            Progress.phase = CampaignDayPhase.Outro; Spec.State.campaign.Set("FLAG_STORY_LOCK", true); End(false);
        }
        public bool FinishOutro()
        {
            if(StoryBlocksWork)return false;
            if (!CampaignMode || Progress.phase != CampaignDayPhase.Outro) return false;
            Progress.phase = CampaignDayPhase.NightRecord; OnChanged?.Invoke(); return true;
        }
        public bool FinishNightRecord()
        {
            if(StoryBlocksWork)return false;
            if (!CampaignMode || Progress.phase != CampaignDayPhase.NightRecord) return false;
            Progress.phase = CampaignDayPhase.Complete; Spec.State.campaign.Set("FLAG_STORY_LOCK", false); OnChanged?.Invoke(); return true;
        }
        public bool SettleCampaignMoney()
        {
            if (!CampaignMode || !Report.HasValue || Report.Value.RestartRequired || Progress.settlementApplied ||
                Progress.phase != CampaignDayPhase.Complete) return false;
            GameState.Gold = Math.Max(0, checked(GameState.Gold + Report.Value.Total));
            Spec.State.campaign.Set("STAT_MONEY", GameState.Gold);
            Progress.settlementApplied = true; return true;
        }
    }
}
