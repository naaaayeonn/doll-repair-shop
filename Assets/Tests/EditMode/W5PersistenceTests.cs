using System;
using System.IO;
using DollShop.Core;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class W5PersistenceTests
    {
        private string directory;
        private ShiftConfig config;
        [SetUp] public void SetUp()
        {
            directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/W5SaveTests",Guid.NewGuid().ToString("N")));
            SaveSystem.UseDirectory(directory); SaveSystem.NewGame();
            NoteSystem.Initialize(Resources.Load<ClueTableSO>("ClueTableSO"));
            config=JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text);
            config.abnormalChance=0; config.passiveDrainPerSecond=0;
        }
        [TearDown] public void TearDown() { SaveSystem.UseDirectory(null); SaveSystem.NewGame(); }
        private ShiftSession ReadyToPlace()
        {
            var session=new ShiftSession(config,37); session.Accept();
            while(session.Phase==ShiftPhase.Repair) {
                if(session.CurrentRepairAction==RepairAction.Prepare) session.PrepareStep(session.Current.Id,session.RepairStep);
                else session.CompleteRepairStep(session.Current.Id,session.RepairStep,97);
            }
            return session;
        }
        [Test] public void SnapshotRestoresPendingRewardAndPaysOnlyOnce()
        {
            var session=ReadyToPlace(); session.Advance(12); session.SetPaused(true);
            Assert.IsTrue(SaveSystem.TrySave(session)); Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored));
            Assert.AreEqual(session.Elapsed,restored.Elapsed); Assert.AreEqual(ShiftPhase.ReadyToPlace,restored.Phase);
            Assert.IsFalse(restored.Paused); restored.Move(RoomId.SHOWROOM); Assert.IsTrue(restored.Place(2));
            int paid=restored.Money; Assert.Greater(paid,0); Assert.IsFalse(restored.Place(2)); Assert.AreEqual(paid,restored.Money);
            Assert.IsTrue(SaveSystem.TrySave(restored)); Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var again));
            Assert.IsNotNull(again.Slots[2]); Assert.IsNull(again.Slots[0]); Assert.AreEqual(paid,again.Money);
        }
        [Test] public void RandomSequenceAndObservationsSurviveJsonRoundTrip()
        {
            config.abnormalChance=1; var session=new ShiftSession(config,67);
            session.Reject(); session.Reject(); session.Observe(ObservationTarget.Request); session.Observe(ObservationTarget.DollTurn);
            var copy=JsonUtility.FromJson<ShiftCheckpoint>(JsonUtility.ToJson(session.Capture()));
            var restored=ShiftSession.Restore(config,copy);
            Assert.IsTrue(restored.Current.RequestRead); Assert.IsTrue(restored.Current.TurnedAround);
            for(int i=0;i<4;i++) {
                Assert.AreEqual(session.Current.Oddity,restored.Current.Oddity);
                session.Reject(); restored.Reject();
            }
        }
        [Test] public void SettingsDoNotOverwriteTitleSaveAndSurviveNewGame()
        {
            var session=new ShiftSession(config,1); session.Advance(19); SaveSystem.TrySave(session);
            string before=File.ReadAllText(Path.Combine(directory,"save.json"));
            Assert.IsTrue(SaveSystem.UpdateSettings(.31f,.42f,false));
            Assert.AreEqual(before,File.ReadAllText(Path.Combine(directory,"save.json")));
            SaveSystem.NewGame(); SaveSystem.LoadSettings();
            Assert.AreEqual(.31f,SaveSystem.Settings.bgm); Assert.IsFalse(SaveSystem.Settings.haptic);
            Assert.IsTrue(SaveSystem.Load()); Assert.AreEqual(.42f,SaveSystem.Settings.sfx);
        }
        [Test] public void CorruptPrimaryFallsBackAndResavingPreservesValidBackup()
        {
            var session=new ShiftSession(config,1); session.Advance(19); SaveSystem.TrySave(session);
            string target=Path.Combine(directory,"save.json"); File.WriteAllText(target,"{}");
            Assert.IsTrue(SaveSystem.HasSave); Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored)); Assert.AreEqual(session.Elapsed,restored.Elapsed);
            Assert.IsTrue(SaveSystem.TrySave(restored)); File.WriteAllText(target,"{broken"); Assert.IsTrue(SaveSystem.Load());
        }
        [Test] public void InvalidOrFutureSavesNeverResetCurrentMemory()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"save.json"),"{\"schemaVersion\":999,\"loop\":{},\"run\":{\"day\":1}}");
            NoteSystem.Discover(DollId.RABBIT,ClueChannel.SIGHT);
            Assert.IsFalse(SaveSystem.HasSave); Assert.IsFalse(SaveSystem.Load()); Assert.AreEqual(1,NoteSystem.Unlocked.Count);
        }
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void LegacyProgressIsRejectedButEmbeddedSettingsRemain(int version)
        {
            Directory.CreateDirectory(directory);
            var data=new SaveData { schemaVersion=version }; data.loop.unlockedClues.Add("CLUE_BEAR_SIGHT"); data.loop.deathCount=4;
            data.settings.bgm=.23f; data.settings.haptic=false;
            File.WriteAllText(Path.Combine(directory,"save.json"),JsonUtility.ToJson(data));
            Assert.IsFalse(SaveSystem.HasSave); Assert.IsFalse(SaveSystem.Load());
            SaveSystem.LoadSettings(); SaveSystem.NewGame();
            Assert.AreEqual(.23f,SaveSystem.Settings.bgm); Assert.IsFalse(SaveSystem.Settings.haptic);
            Assert.AreEqual(1,GameState.CurrentDay); Assert.IsFalse(NoteSystem.IsUnlocked("CLUE_BEAR_SIGHT"));
            Assert.AreEqual(0,LoopSystem.DeathCount);
        }
        [Test] public void NotesRejectDuplicatesUnknownIdsAndPersistAcrossDeath()
        {
            Assert.IsTrue(NoteSystem.Discover(DollId.RABBIT,ClueChannel.SIGHT));
            Assert.IsFalse(NoteSystem.Discover(DollId.RABBIT,ClueChannel.SIGHT));
            Assert.IsFalse(NoteSystem.TryAddClue(new ClueId("NOT_A_CLUE")));
            LoopSystem.EndRun(DollId.RABBIT); LoopSystem.EndRun(DollId.BEAR); Assert.AreEqual(1,LoopSystem.DeathCount);
            SaveSystem.NewGame(); Assert.IsTrue(SaveSystem.Load()); Assert.AreEqual(1,LoopSystem.DeathCount);
            Assert.IsTrue(NoteSystem.IsUnlocked("CLUE_RABBIT_SIGHT")); LoopSystem.RestartRun();
            Assert.AreEqual(1,NoteSystem.Unlocked.Count); LoopSystem.EndRun(DollId.BEAR); Assert.AreEqual(2,LoopSystem.DeathCount);
        }
        [Test] public void CompletedShiftReloadRetainsReport()
        {
            var session=ReadyToPlace(); session.Move(RoomId.SHOWROOM); session.Place(0); session.Advance(config.durationSeconds);
            Assert.IsTrue(SaveSystem.TrySave(session)); Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.TryRestoreShift(config,out var restored));
            Assert.AreEqual(ShiftPhase.Ended,restored.Phase); Assert.AreEqual(session.Report.Value.Total,restored.Report.Value.Total);
        }
        [Test] public void ChangedConfigAndInvalidSnapshotAreRejected()
        {
            var saved=new ShiftSession(config,3).Capture(); config.orderCount++;
            Assert.Throws<ArgumentException>(()=>ShiftSession.Restore(config,saved)); config.orderCount--;
            saved.repairStep=999; Assert.Throws<ArgumentException>(()=>ShiftSession.Restore(config,saved));
        }

        [Test] public void ModelAndRequestCopyUpdatesPreserveAnExistingRepair()
        {
            var previous=JsonUtility.FromJson<ShiftConfig>(JsonUtility.ToJson(config));
            previous.templates[3].variant="BEAR";
            previous.templates[3].name="곰 / 터져 나온 솜";
            previous.templates[3].note="이전 의뢰 내용";
            previous.templates[3].suspiciousNote="이전 이상 의뢰 내용";
            previous.templates[3].story="이전 인형 이야기";
            var session=new ShiftSession(previous,37);
            for(int i=0;i<3;i++) session.Reject();
            session.Accept(); session.PrepareStep(session.Current.Id,session.RepairStep);
            var checkpoint=session.Capture();
            string savedConfig=checkpoint.config;
            var restored=ShiftSession.Restore(config,checkpoint);
            Assert.AreEqual(session.Current.Id,restored.Current.Id);
            Assert.AreEqual(session.RepairStep,restored.RepairStep);
            Assert.AreEqual(session.Phase,restored.Phase);
            Assert.AreEqual(config.templates[3].variant,restored.Current.Template.variant);
            Assert.AreEqual(savedConfig,checkpoint.config,"Restoring must not mutate the saved snapshot.");
            Assert.IsTrue(restored.SubmitRepair(restored.Current.Id,97));
            restored.Move(RoomId.SHOWROOM); Assert.IsTrue(restored.Place(0));
            Assert.Greater(restored.Money,0);
        }

        [Test] public void ModelMigrationStillRejectsChangedRepairRulesOrTemplateOrder()
        {
            var checkpoint=new ShiftSession(config,3).Capture();
            config.templates[0].name="새 모델";
            config.templates[0].price++;
            Assert.Throws<ArgumentException>(()=>ShiftSession.Restore(config,checkpoint));
            config.templates[0].price--;
            var first=config.templates[0]; config.templates[0]=config.templates[1]; config.templates[1]=first;
            Assert.Throws<ArgumentException>(()=>ShiftSession.Restore(config,checkpoint));
        }
    }
}
