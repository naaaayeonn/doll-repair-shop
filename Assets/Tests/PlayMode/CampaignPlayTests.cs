using System.Collections;
using DollShop.Core;
using DollShop.Core.Spec;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed class CampaignPlayTests
    {
        private DayData[] specDays;
        private static GameSpecDatabase pinnedSpec;
        private float[] anomalyChances, drains;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.NewGame();
            pinnedSpec = GameSpecDatabase.Load();
            specDays = pinnedSpec?.days;
            if (specDays != null)
            {
                anomalyChances = System.Array.ConvertAll(specDays, day => day.anomalyPercent);
                drains = System.Array.ConvertAll(specDays, day => day.sanityDrainPerHour);
                foreach (var day in specDays) { day.anomalyPercent = 0; day.sanityDrainPerHour = 0; }
            }
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (specDays != null) for (int i = 0; i < specDays.Length; i++)
            { specDays[i].anomalyPercent = anomalyChances[i]; specDays[i].sanityDrainPerHour = drains[i]; }
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            pinnedSpec = null;
        }

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 20;
            while ((SceneManager.GetActiveScene().name != name || GameFlowController.Instance.IsLoading)
                && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            Assert.IsFalse(GameFlowController.Instance.IsLoading);
        }

        [UnityTest]
        public IEnumerator NewGameTraversesPrologueAndTenDaysAndResumesDaySeven()
        {
            var flow = GameFlowController.Instance;
            flow.StartNewGame();
            yield return WaitForScene("Prologue");
            Assert.IsNotNull(GameObject.Find("PrologueBody"));
            GameObject.Find("StartDay01").GetComponent<Button>().onClick.Invoke();
            yield return WaitForScene("Day01");

            for (int day = 1; day <= 10; day++)
            {
                Assert.AreEqual(day, flow.Shop.DayNumber);
                StringAssert.Contains(day + "일차", GameObject.Find("Clock").GetComponent<Text>().text);
                Assert.IsFalse(flow.Shop.Session.Report.HasValue);
                if (day == 7)
                {
                    flow.Shop.Session.Advance(12);
                    float elapsed = flow.Shop.Session.Elapsed;
                    flow.ReturnToTitle();
                    yield return WaitForScene("Title");
                    flow.ContinueGame();
                    yield return WaitForScene("Day07");
                    Assert.GreaterOrEqual(flow.Shop.Session.Elapsed, elapsed);
                }
                var shift = flow.Shop.Session;
                while (shift.Current != null && shift.Phase != ShiftPhase.Ended)
                {
                    shift.Move(RoomId.WORKSHOP); Assert.IsTrue(shift.Accept());
                    while (shift.Phase == ShiftPhase.Repair)
                    {
                        if (shift.CurrentRepairAction == RepairAction.Prepare) Assert.IsTrue(shift.PrepareStep(shift.Current.Id, shift.RepairStep));
                        else Assert.IsTrue(shift.CompleteRepairStep(shift.Current.Id, shift.RepairStep, 100));
                    }
                    shift.Move(RoomId.SHOWROOM);
                    int slot = -1;
                    for (int i = 0; i < shift.Slots.Count; i++)
                    { if (shift.Slots[i] == null) { slot = i; break; } if (shift.Collect(i)) { slot = i; break; } }
                    if (slot < 0) { shift.Advance(shift.CollectionSeconds + 1); Assert.IsTrue(shift.Collect(0)); slot = 0; }
                    Assert.IsTrue(shift.Place(slot));
                }
                flow.Shop.Session.Advance(flow.Shop.Session.Duration + 1);
                Assert.IsTrue(flow.Shop.Session.Report.HasValue);
                Assert.IsFalse(flow.Shop.Session.Report.Value.RestartRequired);
                var next = GameObject.Find("NextDay").GetComponent<Button>();
                next.onClick.Invoke();
                next.onClick.Invoke();
                if (day < 10) yield return WaitForScene(CampaignScenes.DayScene(day + 1));
            }
            Assert.AreEqual("Day10", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(GameObject.Find("EndingScreen"));
            Assert.AreEqual(SavedScreen.Ending, SaveSystem.Screen);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DirectDaySceneStartsItsOwnDateAndRetryStartsDayOne()
        {
            yield return SceneManager.LoadSceneAsync("Day04");
            yield return null;
            yield return null;
            var flow = GameFlowController.Instance;
            Assert.AreEqual(4, flow.Shop.DayNumber);
            Assert.AreEqual(4, GameState.CurrentDay);
            flow.RestartShift();
            yield return WaitForScene("Day01");
            Assert.AreEqual(1, GameState.CurrentDay);
        }
    }
}
