using System;
using System.IO;
using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class CampaignProgressionTests
    {
        private DollShop.Editor.GameSpecImportPlan plan;
        private GameSpecDatabase db;
        private string directory;
        private ShiftConfig config;
        [SetUp] public void Setup()
        {
            directory = Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/CampaignProgressionTests",Guid.NewGuid().ToString("N")));
            SaveSystem.UseDirectory(directory); SaveSystem.NewGame();
            plan = SpecImportTests.Current();
            Assert.IsFalse(plan.HasErrors);
            db = ScriptableObject.CreateInstance<GameSpecDatabase>(); db.campaignSpec = true;
            db.stats = plan.definitions.OfType<StatDef>().ToArray(); db.days = plan.definitions.OfType<DayData>().ToArray();
            db.events = plan.definitions.OfType<EventDef>().ToArray(); db.rules = plan.definitions.OfType<RuleDef>().ToArray();
            db.endings = plan.definitions.OfType<EndingDef>().ToArray(); db.dolls = plan.definitions.OfType<DollDef>().ToArray();
            db.flags = plan.flags.ToArray(); db.stateFields = plan.stateFields.ToArray(); db.unlocks = plan.unlocks.ToArray();
        }
        [TearDown] public void Cleanup()
        { UnityEngine.Object.DestroyImmediate(db); plan.Dispose(); SaveSystem.UseDirectory(null); SaveSystem.NewGame(); }
        private ShiftSession Session(int day, bool begin = true)
        {
            GameState.SelectDay(day);
            var data=db.Day(day); if (data.hasWork) { data.startMinute=1380; data.endMinute=1500; data.minutesPerSecond=1; }
            data.anomalyPercent=0; data.sanityDrainPerHour=0;
            config=GameSpecAdapter.Apply(JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text),db,day,12);
            if(data.hasWork) config.orderCount=2;
            var session=new ShiftSession(config,71,db); session.BindCampaign(GameState.Campaign);
            if(begin && day!=10) { Assert.IsTrue(session.FinishArrival()); Assert.IsTrue(session.BeginCampaignWork()); }
            return session;
        }
        [TestCase(1)] [TestCase(10)] public void NonWorkDaysHaveNoOrdersOrClockAndRoundTrip(int day)
        {
            var session=Session(day); Assert.IsFalse(session.HasWork); Assert.IsNull(session.Current);
            session.Advance(10000); Assert.AreEqual(0,session.Elapsed); Assert.AreEqual(0,session.Remaining);
            Assert.IsFalse(float.IsNaN(session.SpecMinute));
            var restored=ShiftSession.Restore(config,JsonUtility.FromJson<ShiftCheckpoint>(JsonUtility.ToJson(session.Capture())),db);
            Assert.IsNull(restored.Current); Assert.AreEqual(session.Progress.phase,restored.Progress.phase);
            if(day==1) Assert.IsTrue(session.CompleteAuthoredDay()); else Assert.IsFalse(session.CompleteAuthoredDay());
        }
        [Test] public void ArrivalAndManualPauseClocksButRemainSelectable()
        {
            var session=Session(3,false); session.Advance(5); Assert.AreEqual(0,session.Elapsed);
            Assert.IsFalse(session.Accept()); Assert.IsTrue(session.FinishArrival()); session.Advance(5); Assert.AreEqual(0,session.Elapsed);
            Assert.IsTrue(session.BeginCampaignWork()); Assert.IsTrue(session.Accept()); session.Advance(2); Assert.Greater(session.Elapsed,0);
        }
        [Test] public void NestedClockLocksDoNotBlockActionsOrReleaseOtherLocks()
        {
            var session=Session(3); var first=session.ClockLocks.Acquire(); var second=session.ClockLocks.Acquire();
            session.Advance(20); Assert.AreEqual(0,session.Elapsed); Assert.IsTrue(session.Accept());
            first.Dispose(); first.Dispose(); session.Advance(20); Assert.AreEqual(0,session.Elapsed);
            second.Dispose(); session.Advance(1); Assert.Greater(session.Elapsed,0);
        }
        [Test] public void AllHandledOrdersImmediatelyEndWorkAndProtectOutro()
        {
            var session=Session(3); Assert.IsTrue(session.Reject()); Assert.IsTrue(session.Reject());
            Assert.AreEqual(CampaignDayPhase.Outro,session.Progress.phase); Assert.AreEqual(0,session.Elapsed);
            Assert.IsFalse(session.Report.Value.RestartRequired); Assert.AreEqual(true,session.Spec.State.campaign.Get("FLAG_DAY_WORK_CLEARED"));
            session.Spec.State.clockOffset=999; session.Spec.Tick(); Assert.IsNull(session.SpecEndingId);
            Assert.IsTrue(session.FinishOutro()); Assert.IsTrue(session.FinishNightRecord());
        }
        [TestCase(2)] [TestCase(7)] public void IncompleteWorkTimesOutAndNeverReportsSuccess(int day)
        {
            var session=Session(day); session.Spec.State.clockOffset=121; session.Spec.Tick();
            Assert.AreEqual("END_TIMEOUT",session.SpecEndingId); Assert.IsTrue(session.Report.Value.RestartRequired);
        }
        [TestCase(8)] [TestCase(9)] public void InvestigationDaysIgnoreClockAndMoneyAndRequireStoryCompletion(int day)
        {
            var session=Session(day); db.Event("EV_003").active=false;
            session.Spec.State.clockOffset=10000; session.Advance(1);
            Assert.IsFalse(session.Report.HasValue); Assert.IsTrue(session.CompleteAuthoredDay());
            Assert.IsFalse(session.Report.Value.RestartRequired);
        }
        [Test] public void FaintBeatsTimeoutWithoutLegacyRecovery()
        {
            var session=Session(3); session.Spec.State.clockOffset=121; session.SetSpecSanity(0); session.Spec.Tick();
            Assert.AreEqual("END_INSANE",session.SpecEndingId); Assert.AreEqual(0,session.Sanity); Assert.AreEqual(0,session.Faints);
        }
        [Test] public void RetryRestoresStartNotAutosaveAndKeepsPriorRouteGalleryAndGold()
        {
            GameState.Campaign.Set("ROUTE","COMPANY"); GameState.Gold=120;
            GameState.Persistent.SeenEndings.Add("END_F");
            var session=Session(8); Assert.IsTrue(SaveSystem.CaptureDayStart(session));
            session.Spec.State.campaign.Set("FLAG_CLUE_B11",true); session.Spec.State.campaign.Set("FLAG_BEFORE_PHOTO",true);
            session.Spec.BeginIncident(new RuleIncident { day=8, orderId=1, kind="switch", sequence=1 });
            session.Spec.State.ruleHistory.appliedEvents.Add("during-work"); session.Advance(3);
            Assert.IsTrue(SaveSystem.TrySave(session)); Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var resumed)); Assert.Greater(resumed.Elapsed,0);
            Assert.AreEqual(true,resumed.Spec.State.campaign.Get("FLAG_CLUE_B11"));
            Assert.IsTrue(SaveSystem.TryRetryDay()); Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var retry));
            Assert.AreEqual(0,retry.Elapsed); Assert.AreEqual(100,retry.Sanity); Assert.AreEqual(CampaignDayPhase.Working,retry.Progress.phase);
            Assert.AreEqual("COMPANY",retry.Spec.State.campaign.Get("ROUTE")); Assert.AreEqual(false,retry.Spec.State.campaign.Get("FLAG_CLUE_B11"));
            Assert.IsNull(retry.Spec.State.incident); Assert.IsEmpty(retry.Spec.State.ruleHistory.appliedEvents);
            Assert.AreEqual(120,GameState.Gold); CollectionAssert.Contains(GameState.Persistent.SeenEndings,"END_F");
        }
        [Test] public void FailedRetrySaveRollsBackCurrentProgress()
        {
            var session=Session(3); SaveSystem.CaptureDayStart(session); session.Advance(2); SaveSystem.TrySave(session);
            Directory.CreateDirectory(Path.Combine(directory,"save.tmp")); Assert.IsFalse(SaveSystem.TryRetryDay());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored)); Assert.AreEqual(session.Elapsed,restored.Elapsed);
        }
        [Test] public void SettlementPaysCumulativeMoneyOnceAcrossSaveAndReload()
        {
            GameState.Gold=200; var session=Session(2); session.Accept();
            while(session.Phase==ShiftPhase.Repair) {
                if(session.CurrentRepairAction==RepairAction.Prepare) session.PrepareStep(session.Current.Id,session.RepairStep);
                else session.CompleteRepairStep(session.Current.Id,session.RepairStep,100);
            }
            session.Move(RoomId.SHOWROOM); session.Place(0); session.Move(RoomId.WORKSHOP); session.Reject();
            Assert.IsFalse(session.SettleCampaignMoney()); session.FinishOutro(); session.FinishNightRecord();
            Assert.IsTrue(session.SettleCampaignMoney()); int total=200+session.Report.Value.Total;
            Assert.AreEqual(total,GameState.Gold); SaveSystem.TrySave(session); SaveSystem.Load();
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored)); Assert.IsFalse(restored.SettleCampaignMoney());
            Assert.AreEqual(total,GameState.Gold); Assert.AreEqual(total,Convert.ToInt32(restored.Spec.State.campaign.Get("STAT_MONEY")));
        }
        [Test] public void NextDayKeepsRunEvidenceButResetsDayClearAndSanity()
        {
            var session=Session(3); session.Spec.State.campaign.Set("FLAG_CLUE_CARD",true); session.Spec.State.campaign.Set("ROUTE","DOLL");
            session.Spec.State.campaign.Set("FLAG_DAY_WORK_CLEARED",true); session.SetSpecSanity(7); SaveSystem.TrySave(session);
            Assert.IsTrue(SaveSystem.TryStartDay(4,7)); var next=Session(4);
            Assert.AreEqual(100,next.Sanity); Assert.AreEqual("DOLL",next.Spec.State.campaign.Get("ROUTE"));
            Assert.AreEqual(true,next.Spec.State.campaign.Get("FLAG_CLUE_CARD")); Assert.AreEqual(false,next.Spec.State.campaign.Get("FLAG_DAY_WORK_CLEARED"));
        }
        [Test] public void SavedDaySevenAndPreChoiceSnapshotsRemainIndependent()
        {
            var seventh=Session(7); Assert.IsTrue(SaveSystem.CaptureDayStart(seventh));
            Assert.IsTrue(SaveSystem.TryStartDay(9)); var ninth=Session(9);
            Assert.IsTrue(SaveSystem.CaptureDayStart(ninth));
            Assert.IsTrue(SaveSystem.CaptureChoiceCheckpoint("CHOICE_D9",ninth));
            ninth.Spec.State.campaign.Set("CHOICE_D9","KEEP_WORKING"); Assert.IsTrue(SaveSystem.TrySave(ninth));
            Assert.IsTrue(SaveSystem.Load());
            var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(Path.Combine(directory,"save.json")));
            Assert.IsTrue(data.hasDaySevenStart); Assert.AreEqual(7,data.daySevenStart.day);
            Assert.IsTrue(data.hasLastChoice); Assert.AreEqual("CHOICE_D9",data.choiceCheckpointId);
            Assert.AreEqual("NONE",data.lastChoice.shift.specState.campaign.Get("CHOICE_D9"));
            Assert.AreEqual("KEEP_WORKING",GameState.Campaign.Get("CHOICE_D9"));
        }
        [Test] public void ReloadedProfileSurvivesNewGameWithoutContinuingOldWork()
        {
            GameState.Persistent.ClearCount=1; GameState.Persistent.RunIndex=2;
            GameState.Persistent.SeenEndings.Add("END_F"); GameState.RunCompleted=true; SaveSystem.TrySave();
            SaveSystem.UseDirectory(directory); SaveSystem.LoadProfile(); SaveSystem.NewGame();
            Assert.AreEqual(1,GameState.CurrentDay); Assert.AreEqual(1,GameState.Persistent.ClearCount);
            Assert.AreEqual(3,GameState.Persistent.RunIndex); CollectionAssert.Contains(GameState.Persistent.SeenEndings,"END_F");
        }
        [Test] public void NewGamePreservesMetaButResetsRunAndOnlyCompletedRunIncrementsIndex()
        {
            GameState.Persistent.ClearCount=2; GameState.Persistent.SeenEndings.Add("END_A");
            GameState.Campaign.Set("FLAG_CLUE_CARD",true); GameState.Gold=100;
            SaveSystem.NewGame(); Assert.AreEqual(0,GameState.Gold); Assert.AreEqual(1,GameState.Persistent.RunIndex);
            Assert.AreEqual(false,GameState.Campaign.Get("FLAG_CLUE_CARD",false)); Assert.AreEqual(2,GameState.Persistent.ClearCount);
            GameState.RunCompleted=true; SaveSystem.NewGame(); Assert.AreEqual(2,GameState.Persistent.RunIndex);
            Assert.AreEqual(2,GameState.Persistent.ClearCount); CollectionAssert.Contains(GameState.Persistent.SeenEndings,"END_A");
        }
    }
}
