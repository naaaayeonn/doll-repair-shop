using System.Collections;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DollShop.PlayTests
{
    public sealed partial class W5FlowPlayTests
    {
        [UnityTest] public IEnumerator MarkdownDataDrivesTheSceneAndActionClockSurvivesContinue()
        {
            GameSpecDatabase.Load().Day(1).dollIds = sourceDayOneDolls;
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Day02"); yield return null; yield return null;
            var controller=DollShop.View.GameFlowController.Instance.Shop;
            yield return OpeningStoryTestDriver.Drain(controller);
            controller.ContinueCampaignProgress();
            for(int i=0;i<controller.Rulebook.PageCount;i++) { controller.Rulebook.Scroll.verticalNormalizedPosition=0; controller.Rulebook.Turn(1); }
            controller.Rulebook.Confirm();yield return OpeningStoryTestDriver.Drain(controller);
            var db = GameSpecDatabase.Load();
            var shop = DollShop.View.GameFlowController.Instance.Shop;
            var day = db.Day(2);
            Assert.IsNotNull(shop.Session.Spec);
            Assert.AreEqual((day.endMinute - day.startMinute) / day.minutesPerSecond, shop.Session.Duration, .001f);
            if (day.dollIds.Length > 0) Assert.AreEqual(db.Doll(day.dollIds[0]).displayName, shop.Session.Current.Template.name);
            Button("OpenJournal").onClick.Invoke(); Button("JournalRulesTab").onClick.Invoke();
            string rules = db.PublishedRules(2,shop.Session.Spec.State.campaign)[0].text;
            if (!string.IsNullOrEmpty(rules)) Assert.AreEqual(rules, shop.Rulebook.CurrentText);
            shop.Rulebook.Dismiss();
            float before = shop.Session.SpecMinute;
            shop.ReportSpecAction("수리_완료");
            Assert.AreEqual(before + db.Event("EV_002").delta, shop.Session.SpecMinute, .001f);
            float offset = shop.Session.Spec.State.clockOffset;
            DollShop.View.GameFlowController.Instance.ReturnToTitle(); yield return WaitForScene("Title");
            Button("ContinueGame").onClick.Invoke(); yield return WaitForScene("Day02");
            Assert.AreEqual(offset, DollShop.View.GameFlowController.Instance.Shop.Session.Spec.State.clockOffset);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
