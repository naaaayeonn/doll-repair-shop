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

        private static void BeginWork(NightShiftController shop)
        {
            Assert.AreEqual(CampaignDayPhase.Intro,shop.Session.Progress.phase);
            shop.ContinueCampaignProgress(); Assert.AreEqual(CampaignDayPhase.Manual,shop.Session.Progress.phase);
            shop.ContinueCampaignProgress();
            Assert.AreEqual(CampaignDayPhase.Manual,shop.Session.Progress.phase);
            var book=shop.Rulebook;
            for(int i=0;i<book.PageCount;i++) { book.Scroll.verticalNormalizedPosition=0; book.Turn(1); }
            book.Confirm(); Assert.AreEqual(CampaignDayPhase.Working,shop.Session.Progress.phase);
            Assert.IsTrue(SaveSystem.HasDayStart);
        }
        [UnityTest]
        public IEnumerator PrologueOrientationAndFirstWorkDayUseDifferentModes()
        {
            var flow=GameFlowController.Instance; flow.StartNewGame(); yield return WaitForScene("Prologue");
            GameObject.Find("StartDay01").GetComponent<Button>().onClick.Invoke(); yield return WaitForScene("Day01");
            Assert.IsNull(flow.Shop.Session.Current); Assert.AreEqual(0,flow.Shop.Session.OrderCount);
            BeginWork(flow.Shop); flow.Shop.Session.Advance(900); Assert.AreEqual(0,flow.Shop.Session.Elapsed);
            flow.Shop.ContinueCampaignProgress(); Assert.AreEqual(CampaignDayPhase.Outro,flow.Shop.Session.Progress.phase);
            flow.Shop.ContinueCampaignProgress(); flow.Shop.ContinueCampaignProgress();
            Assert.AreEqual(CampaignDayPhase.Complete,flow.Shop.Session.Progress.phase);
            flow.AdvanceDay(); yield return WaitForScene("Day02"); BeginWork(flow.Shop);
            var shift=flow.Shop.Session;
            while(shift.Current!=null && shift.Phase!=ShiftPhase.Ended) {
                shift.Move(RoomId.WORKSHOP); Assert.IsTrue(shift.Accept());
                while(shift.Phase==ShiftPhase.Repair) {
                    if(shift.CurrentRepairAction==RepairAction.Prepare) Assert.IsTrue(shift.PrepareStep(shift.Current.Id,shift.RepairStep));
                    else Assert.IsTrue(shift.CompleteRepairStep(shift.Current.Id,shift.RepairStep,100));
                }
                shift.Move(RoomId.SHOWROOM); int slot=-1;
                for(int i=0;i<shift.Slots.Count;i++) if(shift.Slots[i]==null || shift.Collect(i)) { slot=i; break; }
                if(slot<0) { shift.Advance(shift.CollectionSeconds+1); Assert.IsTrue(shift.Collect(0)); slot=0; }
                Assert.IsTrue(shift.Place(slot));
            }
            Assert.AreEqual(CampaignDayPhase.Outro,shift.Progress.phase); Assert.IsFalse(shift.Report.Value.RestartRequired);
            flow.Shop.ContinueCampaignProgress(); flow.Shop.ContinueCampaignProgress();
            Assert.AreEqual(shift.Report.Value.Total,GameState.Gold);
            flow.AdvanceDay(); flow.AdvanceDay(); yield return WaitForScene("Day03");
            Assert.AreEqual(CampaignDayPhase.Intro,flow.Shop.Session.Progress.phase); LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator RetryRestoresCurrentDayStartAndContinueKeepsWorkPosition()
        {
            yield return SceneManager.LoadSceneAsync("Day07"); yield return null; yield return null;
            var flow=GameFlowController.Instance; Assert.AreEqual(7,GameState.CurrentDay); BeginWork(flow.Shop);
            flow.Shop.Session.Advance(4); float elapsed=flow.Shop.Session.Elapsed;
            flow.ReturnToTitle(); yield return WaitForScene("Title"); flow.ContinueGame(); yield return WaitForScene("Day07");
            Assert.AreEqual(CampaignDayPhase.Working,flow.Shop.Session.Progress.phase);
            Assert.GreaterOrEqual(flow.Shop.Session.Elapsed,elapsed);
            flow.RestartShift(); yield return WaitForScene("Day07");
            Assert.AreEqual(7,GameState.CurrentDay); Assert.AreEqual(CampaignDayPhase.Working,flow.Shop.Session.Progress.phase);
            Assert.Less(flow.Shop.Session.Elapsed,1); Assert.AreEqual(100,flow.Shop.Session.Sanity);
            while(flow.Shop.Session.Current!=null) Assert.IsTrue(flow.Shop.Session.Reject());
            flow.Shop.ContinueCampaignProgress(); flow.Shop.ContinueCampaignProgress(); flow.AdvanceDay(); yield return null;
            Assert.AreEqual("Day07",SceneManager.GetActiveScene().name); Assert.IsFalse(flow.IsLoading);
            LogAssert.NoUnexpectedReceived();
        }
        [UnityTest]
        public IEnumerator DayTenDoesNotOpenManualOrCreateWork()
        {
            yield return SceneManager.LoadSceneAsync("Day10"); yield return null; yield return null;
            var shop=GameFlowController.Instance.Shop; Assert.IsNull(shop.Session.Current);
            Assert.AreEqual(CampaignDayPhase.Ending,shop.Session.Progress.phase);
            shop.Session.Advance(10000); Assert.AreEqual(0,shop.Session.Elapsed); Assert.IsFalse(shop.Session.Report.HasValue);
            GameFlowController.Instance.Back(); Assert.IsTrue(shop.Session.Paused);
            GameFlowController.Instance.ReturnToTitle(); yield return WaitForScene("Title");
            LogAssert.NoUnexpectedReceived();
        }
    }
}
