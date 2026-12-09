using System;
using DollShop.Core;
using DollShop.Core.Spec;
using UnityEngine;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private RulebookPanel rulebook;
        private IDisposable journalClock, requestClock;
        public RulebookPanel Rulebook => rulebook;
        private bool RulebookOpen => rulebook != null && rulebook.gameObject.activeSelf;
        private void BuildRulebook()
        {
            var source=Resources.Load<GameObject>("UI/RulebookPanel").GetComponentInChildren<RulebookPanel>(true);
            rulebook=Instantiate(source,safe,false); rulebook.gameObject.SetActive(false);
            var journal=safe.Find("OpenJournal"); if(journal!=null)journal.gameObject.SetActive(DayNumber!=10);
        }
        public void OpenRulebook(bool mandatory=false)
        {
            if (OpeningStoryOpen || StoryRecordsOpen || DayNumber==10 || Session==null || Session.Paused || Is3DWorkbenchOpen ||
                (mandatory ? Session.Progress.phase!=CampaignDayPhase.Manual : !CanUseShop)) return;
            CloseStorybook(); CloseRequestPresentation(); CloseInspect(); CloseCctv();
            rulebook.Show(GameSpecDatabase.Load(),Session,DayNumber,mandatory,() => {
                if(Session.Progress.phase!=CampaignDayPhase.Manual || Session.Paused)return;
                if(Session.BeginCampaignWork() && !SaveSystem.CaptureDayStart(Session))ShowNotice(SaveSystem.LastError);
                RefreshCampaignProgress(); RefreshInteractionAvailability(); GameFlowController.Instance?.SaveCheckpoint();
            },() => { RefreshCampaignProgress(); RefreshInteractionAvailability(); });
            RefreshCampaignProgress(); RefreshInteractionAvailability();
        }
        private void CloseRulebook() { if(rulebook!=null)rulebook.Hide(); }
        private void ReleaseReadingLocks() { journalClock?.Dispose(); journalClock=null; requestClock?.Dispose(); requestClock=null; }
    }
}
