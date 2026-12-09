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
            yield return StartShift();
            var db = GameSpecDatabase.Load();
            var shop = DollShop.View.GameFlowController.Instance.Shop;
            var day = db.Day(1);
            Assert.IsNotNull(shop.Session.Spec);
            Assert.AreEqual((day.endMinute - day.startMinute) / day.minutesPerSecond, shop.Session.Duration, .001f);
            if (day.dollIds.Length > 0) Assert.AreEqual(db.Doll(day.dollIds[0]).displayName, shop.Session.Current.Template.name);
            Button("OpenJournal").onClick.Invoke(); Button("JournalRulesTab").onClick.Invoke();
            string rules = db.RulesText(1, "책 본문");
            if (!string.IsNullOrEmpty(rules)) Assert.AreEqual(rules, GameObject.Find("RulesProse").GetComponent<Text>().text);
            Button("CloseJournal").onClick.Invoke();
            float before = shop.Session.SpecMinute;
            shop.ReportSpecAction("수리_완료");
            Assert.AreEqual(before + db.Event("EV_002").delta, shop.Session.SpecMinute, .001f);
            float offset = shop.Session.Spec.State.clockOffset;
            DollShop.View.GameFlowController.Instance.ReturnToTitle(); yield return WaitForScene("Title");
            Button("ContinueGame").onClick.Invoke(); yield return WaitForScene("Day01");
            Assert.AreEqual(offset, DollShop.View.GameFlowController.Instance.Shop.Session.Spec.State.clockOffset);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
