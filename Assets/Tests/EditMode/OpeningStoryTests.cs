using System;
using System.IO;
using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class OpeningStoryTests
    {
        private GameSpecDatabase db; private StoryDatabase data; private ShiftConfig config;
        [SetUp] public void Setup()
        {
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/OpeningStoryTests",Guid.NewGuid().ToString("N"))));SaveSystem.NewGame();
            db=GameSpecDatabase.Load();data=StoryDatabase.Load();
        }
        [TearDown] public void Cleanup(){SaveSystem.UseDirectory(null);SaveSystem.NewGame();}
        private ShiftSession Session(int day)
        {
            GameState.SelectDay(day);config=GameSpecAdapter.Apply(JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("Days/Day"+day.ToString("00")).text),db,day,100);
            data.Configure(config,db);var session=new ShiftSession(config,123,db);session.BindCampaign(GameState.Campaign);return session;
        }
        public static void Drain(ShiftSession session,Func<StoryNodeDef,int> choose=null)
        {
            int guard=0;while(session.Story.Refresh()) {
                Assert.Less(guard++,100,"Story graph must terminate"); var node=session.Story.Node;
                if(node.choices.Length>0)Assert.IsTrue(session.Story.Choose(choose?.Invoke(node)??0));else Assert.IsTrue(session.Story.Advance());
            }
        }
        private void StartWork(ShiftSession session,Func<StoryNodeDef,int> choose=null)
        { Drain(session,choose);Assert.AreEqual(CampaignDayPhase.Manual,session.Progress.phase);Assert.IsTrue(session.BeginCampaignWork());Assert.IsTrue(SaveSystem.CaptureDayStart(session));Drain(session,choose); }
        private void Repair(ShiftSession session,Func<StoryNodeDef,int> choose=null)
        {
            Assert.IsTrue(session.Accept());Drain(session,choose);
            while(session.Phase==ShiftPhase.Repair) {
                if(session.CurrentRepairAction==RepairAction.Prepare)Assert.IsTrue(session.PrepareStep(session.Current.Id,session.RepairStep));
                else Assert.IsTrue(session.CompleteRepairStep(session.Current.Id,session.RepairStep,100));
            }
            Drain(session,choose);
        }
        [Test] public void AuthoredGraphReferencesCanonicalRulesAndDesignIds()
        {
            Assert.DoesNotThrow(()=>data.Validate(db));Assert.AreEqual(17,data.scenes.Length);
            foreach(var s in data.scenes)Assert.That(s.day,Is.InRange(1,3));
            Assert.IsTrue(data.scenes.SelectMany(s=>s.nodes).Any(n=>n.artId=="ITEM_STAFF_BADGE"));
            Assert.IsFalse(data.scenes.SelectMany(s=>s.nodes).Any(n=>n.text.Contains("실험 시설") || n.text.Contains("현장 운영 담당")));
        }
        [Test] public void DayOneIsOrientationOnlyAndCannotBypassTheOpening()
        {
            var session=Session(1);Assert.IsFalse(session.FinishArrival());Assert.IsNull(session.Current);session.Advance(999);Assert.AreEqual(0,session.Elapsed);
            Drain(session);Assert.AreEqual(CampaignDayPhase.Manual,session.Progress.phase);Assert.IsTrue(session.BeginCampaignWork());Drain(session);
            Assert.AreEqual(CampaignDayPhase.Complete,session.Progress.phase);Assert.AreEqual(0,session.Money);Assert.AreEqual(100,session.Sanity);
            Assert.AreEqual(true,session.Spec.State.campaign.Get("FLAG_STORY_STAFF_BADGE"));Assert.AreEqual(0,GameState.Persistent.ClearCount);
        }
        [TestCase(0,false)] [TestCase(1,true)] public void ThreadOnlyReactsToConfirmedWristWrapping(int choice,bool tingles)
        {
            var session=Session(2);StartWork(session,n=>n.id=="thread_length"?choice:0);
            Assert.AreEqual(tingles,session.Spec.State.campaign.Get("FLAG_STORY_WRIST_TINGLE"));
            Assert.IsFalse(session.Reject());Assert.IsTrue(session.MandatoryOrder);Assert.AreEqual(RepairAction.Button,session.Current.Template.ActionAt(1));
        }
        [Test] public void ReadingTheRulerHintDoesNotDispatchAnyThreadEvent()
        {
            var session=Session(2);Drain(session);session.BeginCampaignWork();session.Story.Refresh();
            while(session.Story.Node.id!="thread_length") {if(session.Story.Node.choices.Length>0)session.Story.Choose(0);else session.Story.Advance();}
            int applied=session.Spec.State.ruleHistory.appliedEvents.Count;session.Story.Refresh();session.Advance(100);
            Assert.AreEqual(applied,session.Spec.State.ruleHistory.appliedEvents.Count);Assert.AreEqual(false,session.Spec.State.campaign.Get("FLAG_STORY_WRIST_TINGLE"));
        }
        [Test] public void MissingPhotosAndDamagedLabelImmediatelyCreateRecoveryRecords()
        {
            var session=Session(2);Func<StoryNodeDef,int> choose=n=>n.id=="before_photo" || n.id=="after_photo" || n.id=="maker_label"?1:0;
            StartWork(session,choose);Repair(session,choose);
            Assert.IsTrue(session.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="LABEL_RECEIPT"));
            Assert.IsTrue(session.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="RECEPTION_PHOTO"));
            var count=session.Spec.State.ruleHistory.appliedEvents.Count;session.Spec.Tick("CONFIRM_REPAIR_RECORD");Assert.AreEqual(count,session.Spec.State.ruleHistory.appliedEvents.Count);
        }
        [TestCase(0,false)] [TestCase(1,true)] public void DayThreeAlwaysHasBaseMarkAndOnlyBareTouchAddsSharedPain(int pain,bool shared)
        {
            var session=Session(3);StartWork(session);Repair(session,n=>n.id=="pain_voice"?pain:0);
            Assert.AreEqual(true,session.Spec.State.campaign.Get("FLAG_STORY_BASE_WRIST"));
            Assert.AreEqual(shared,session.Spec.State.campaign.Get("FLAG_STORY_SHARED_PAIN"));
            Assert.AreEqual(false,session.Spec.State.campaign.Get("FLAG_PAIN_VOICE_EVENT"));
            Assert.IsTrue(session.Move(RoomId.SHOWROOM));Assert.IsTrue(session.Place(0));Drain(session);
            Assert.IsTrue(session.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="CCTV_RECORD"));
        }
        [Test] public void RejectingDayThreeStillUnlocksEvidenceAndTheNightScene()
        {
            var session=Session(3);StartWork(session);Assert.IsTrue(session.Reject());Drain(session);
            while(session.Current!=null){Assert.IsTrue(session.Reject());Drain(session);}
            Drain(session);Assert.AreEqual(CampaignDayPhase.Complete,session.Progress.phase);
            Assert.IsTrue(session.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="PAIN_LOCATION"));
            Assert.Contains("D3_NIGHT",session.Progress.story.completed);
        }
        [Test] public void ChoiceCursorAndDeduplicationSurviveDiskContinueAndRetry()
        {
            var session=Session(2);Drain(session);session.BeginCampaignWork();SaveSystem.CaptureDayStart(session);session.Story.Refresh();
            while(session.Story.Node.id!="thread_length"){if(session.Story.Node.choices.Length>0)session.Story.Choose(0);else session.Story.Advance();}
            SaveSystem.TrySave(session);Assert.IsTrue(SaveSystem.Load());Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored));
            Assert.AreEqual("thread_length",restored.Story.Node.id);restored.Story.Choose(1);int applied=restored.Spec.State.ruleHistory.appliedEvents.Count;
            SaveSystem.TrySave(restored);SaveSystem.Load();SaveSystem.TryRestoreShift(config,out var again);again.Story.Refresh();
            Assert.AreEqual(applied,again.Spec.State.ruleHistory.appliedEvents.Count);Assert.IsTrue(SaveSystem.TryRetryDay());SaveSystem.TryRestoreShift(config,out var retry);
            Assert.AreEqual(false,retry.Spec.State.campaign.Get("FLAG_STORY_WRIST_TINGLE"));Assert.AreEqual(100,retry.Sanity);
            CollectionAssert.Contains(retry.Progress.story.completed,"D2_INTRO");Assert.IsFalse(retry.Progress.story.completed.Contains("D2_BUNNY"));
        }
        [Test] public void PriorDayRecordsSurviveNextDayButNewRunOnlyKeepsGalleryIds()
        {
            var session=Session(1);Drain(session);session.BeginCampaignWork();Drain(session);SaveSystem.TrySave(session);SaveSystem.TryStartDay(2);
            var next=Session(2);Assert.IsTrue(next.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="STAFF_BADGE"));
            SaveSystem.NewGame();Assert.IsEmpty(GameState.Campaign.evidenceRecords);Assert.Contains("STAFF_BADGE",GameState.Persistent.StoryEvidenceGallery);
        }
    }
}
