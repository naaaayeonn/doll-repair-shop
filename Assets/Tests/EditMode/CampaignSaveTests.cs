using System;
using System.IO;
using DollShop.Core;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class CampaignSaveTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/CampaignSaveTests", Guid.NewGuid().ToString("N")));
            SaveSystem.UseDirectory(directory);
            SaveSystem.NewGame();
        }

        [TearDown]
        public void TearDown() { SaveSystem.UseDirectory(null); SaveSystem.NewGame(); }

        [Test]
        public void PrologueAndDayTenRoundTripAndLegacySavesSkipPrologue()
        {
            Assert.IsTrue(SaveSystem.TrySave());
            Assert.IsTrue(SaveSystem.Load());
            Assert.IsFalse(SaveSystem.PrologueCompleted);
            Assert.IsTrue(SaveSystem.TryStartDay(10));
            Assert.IsTrue(SaveSystem.Load());
            Assert.AreEqual(10, GameState.CurrentDay);
            Assert.IsTrue(SaveSystem.PrologueCompleted);

            var old = new SaveData { schemaVersion = 2 };
            old.run.day = 6;
            File.WriteAllText(Path.Combine(directory, "save.json"), JsonUtility.ToJson(old));
            Assert.IsTrue(SaveSystem.Load());
            Assert.AreEqual(6, GameState.CurrentDay);
            Assert.IsTrue(SaveSystem.PrologueCompleted);
        }

        [Test]
        public void SavingAnExistingShiftCompletesPrologue()
        {
            var config = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text);
            Assert.IsTrue(SaveSystem.TrySave(new ShiftSession(config, 11)));
            Assert.IsTrue(SaveSystem.Load());
            Assert.IsTrue(SaveSystem.PrologueCompleted);
        }

        [Test]
        public void FailedDaySaveRestoresDayAndShiftCheckpoint()
        {
            Assert.IsTrue(SaveSystem.TryStartDay(3));
            var config = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text);
            var session = new ShiftSession(config, 31);
            session.Advance(12);
            Assert.IsTrue(SaveSystem.TrySave(session));
            Directory.CreateDirectory(Path.Combine(directory, "save.tmp"));
            Assert.IsFalse(SaveSystem.TryStartDay(4));
            Assert.AreEqual(3, GameState.CurrentDay);
            Assert.IsTrue(SaveSystem.TryRestoreShift(config, out var restored));
            Assert.AreEqual(session.Elapsed, restored.Elapsed);
        }
    }
}
