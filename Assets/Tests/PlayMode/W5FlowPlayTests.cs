using TMPro;
using System;
using System.Collections;
using System.IO;
using DollShop.Core;
using DollShop.Core.Spec;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed partial class W5FlowPlayTests
    {
        private string[] sourceDayOneDolls;
        private static GameSpecDatabase pinnedSpec;
        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
        [UnitySetUp] public IEnumerator SetUp()
        {
            if(GameFlowController.Instance!=null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/W5PlaySaves",Guid.NewGuid().ToString("N"))));
            SaveSystem.NewGame();
            // Scene transitions unload unused Resources. Pin the in-memory test fixture through those transitions.
            pinnedSpec = GameSpecDatabase.Load();
            var specDay = pinnedSpec?.Day(1);
            if (specDay != null)
            {
                sourceDayOneDolls = specDay.dollIds;
                // Workbench regressions use the complete legacy repair sequence, independent of a designer's day-one selection.
                specDay.dollIds = Array.Empty<string>();
            }
            yield return SceneManager.LoadSceneAsync("Title"); yield return null; yield return null;
        }
        [UnityTearDown] public IEnumerator RestoreSpecFixture()
        {
            var specDay = pinnedSpec?.Day(1);
            if (specDay != null && sourceDayOneDolls != null) specDay.dollIds = sourceDayOneDolls;
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            pinnedSpec = null;
        }
        private static IEnumerator WaitForScene(string scene)
        {
            float deadline=Time.realtimeSinceStartup+15;
            while((SceneManager.GetActiveScene().name!=scene || GameFlowController.Instance.IsLoading) && Time.realtimeSinceStartup<deadline)
            {
                if (scene == "Day01" && SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            yield return null;
            Assert.AreEqual(scene,SceneManager.GetActiveScene().name); Assert.IsFalse(GameFlowController.Instance.IsLoading);
        }
        private static IEnumerator StartShift()
        {
            Button("NewGame").onClick.Invoke(); yield return WaitForScene("Day01");
            Assert.IsNotNull(GameFlowController.Instance.Shop);
        }
        [UnityTest] public IEnumerator TitleSettingsPauseAndContinueRestoreShift()
        {
            Assert.IsFalse(Button("ContinueGame").interactable); yield return Capture("title");
            Button("TitleSettings").onClick.Invoke();
            GameObject.Find("BgmSlider").GetComponent<Slider>().value=.27f;
            Button("HapticToggle").onClick.Invoke(); yield return Capture("settings");
            Button("CloseSettings").onClick.Invoke(); Assert.IsFalse(Haptics.Enabled);
            yield return StartShift(); var session=GameFlowController.Instance.Shop.Session;
            session.Advance(13); session.Reject();
            Button("Pause").onClick.Invoke(); float elapsed=session.Elapsed;
            yield return new WaitForSecondsRealtime(.15f); Assert.AreEqual(elapsed,session.Elapsed); Assert.IsTrue(DayTimer.IsPaused);
            yield return Capture("pause",true);
            Button("PauseSettings").onClick.Invoke(); Button("CloseSettings").onClick.Invoke();
            Assert.IsTrue(session.Paused); Button("SaveToTitle").onClick.Invoke(); yield return WaitForScene("Title");
            Assert.IsTrue(Button("ContinueGame").interactable); Assert.AreEqual(.27f,SaveSystem.Settings.bgm);
            Button("ContinueGame").onClick.Invoke(); yield return WaitForScene("Day01");
            var restored=GameFlowController.Instance.Shop.Session;
            Assert.AreEqual(session.Current?.Id,restored.Current?.Id); Assert.AreEqual(session.Phase,restored.Phase);
            Assert.GreaterOrEqual(restored.Elapsed,elapsed);
            Assert.Less(restored.Elapsed,elapsed+2); Assert.IsFalse(restored.Paused); Assert.IsFalse(DayTimer.IsPaused);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator NotebookShowsOnlyDiscoveredCluesAndKeepsTimeRunning()
        {
            yield return StartShift(); NoteSystem.Discover(DollId.RABBIT,ClueChannel.SIGHT);
            Button("OpenJournal").onClick.Invoke(); Button("JournalCluesTab").onClick.Invoke();
            float elapsed=GameFlowController.Instance.Shop.Session.Elapsed; yield return new WaitForSecondsRealtime(.1f);
            Assert.Greater(GameFlowController.Instance.Shop.Session.Elapsed,elapsed);
            var records=GameObject.Find("CluePage").GetComponentsInChildren<TextMeshProUGUI>();
            string text=string.Join("\n",Array.ConvertAll(records,t=>t.text));
            StringAssert.Contains("진열장 천이 반듯하게",text); StringAssert.Contains("아직 기록하지 못한 이야기",text);
            yield return Capture("notebook",true);
            Button("NextDoll").onClick.Invoke(); StringAssert.Contains("문어",GameObject.Find("ClueDoll").GetComponent<TextMeshProUGUI>().text);
            Button("JournalRulesTab").onClick.Invoke(); Assert.IsNull(GameObject.Find("CluePage"));
            Button("CloseJournal").onClick.Invoke(); LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator MissingCutsceneCompletesOnceAndRestartKeepsKnowledge()
        {
            yield return StartShift(); NoteSystem.Discover(DollId.RABBIT,ClueChannel.SIGHT);
            LoopSystem.EndRun(DollId.RABBIT); LoopSystem.EndRun(DollId.RABBIT);
            yield return null; yield return null; yield return null;
            Assert.IsTrue(GameFlowController.Instance.Shop.Session.Paused); Assert.AreEqual(1,LoopSystem.DeathCount);
            Assert.IsNotNull(GameObject.Find("DeathResult")); Assert.IsFalse(SaveSystem.HasSeenCutscene("RABBIT"));
            yield return Capture("death");
            Button("DeathToTitle").onClick.Invoke(); yield return WaitForScene("Title");
            Button("ContinueGame").onClick.Invoke(); yield return WaitForScene("Day01"); yield return null; yield return null;
            Assert.IsNotNull(GameObject.Find("DeathResult")); Assert.AreEqual(1,LoopSystem.DeathCount);
            Button("RestartAfterDeath").onClick.Invoke(); yield return WaitForScene("Day01");
            Assert.IsNull(GameObject.Find("DeathScreen")); Assert.IsTrue(NoteSystem.IsUnlocked("CLUE_RABBIT_SIGHT"));
            Assert.IsFalse(GameFlowController.Instance.Shop.Session.Paused); Assert.AreEqual(SavedScreen.Playing,SaveSystem.Screen);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator EndingAndNewGameConfirmationPreserveSettings()
        {
            yield return StartShift(); NoteSystem.Discover(DollId.BEAR,ClueChannel.TRACE);
            GameFlowController.Instance.ShowEnding(); yield return null;
            Assert.IsTrue(GameFlowController.Instance.Shop.Session.Paused); Assert.AreEqual(SavedScreen.Ending,SaveSystem.Screen);
            yield return Capture("ending"); Button("EndingToTitle").onClick.Invoke(); yield return WaitForScene("Title");
            Button("ContinueGame").onClick.Invoke(); yield return WaitForScene("Day01"); Assert.IsNotNull(GameObject.Find("EndingScreen"));
            Button("EndingToTitle").onClick.Invoke(); yield return WaitForScene("Title");
            Button("NewGame").onClick.Invoke(); Assert.IsNotNull(GameObject.Find("NewGameConfirmation"));
            Button("CancelNewGame").onClick.Invoke(); Assert.IsTrue(SaveSystem.HasSave);
            Button("NewGame").onClick.Invoke(); Button("ConfirmNewGame").onClick.Invoke(); yield return WaitForScene("Day01");
            Assert.AreEqual(0,NoteSystem.Unlocked.Count); Assert.AreEqual(SavedScreen.Playing,SaveSystem.Screen);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
