using System;
using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class RulebookContentTests
    {
        [TestCase(1,3,0)] [TestCase(2,2,1)] [TestCase(3,2,1)]
        public void DailyBodyAndNotesMatchCanonicalPublication(int day,int body,int notes)
        {
            var db=GameSpecDatabase.Load(); var state=new CampaignState();
            foreach(var r in db.rules) state.publishedRuleIds.Add(r.id);
            var visible=db.PublishedRules(day,state); var added=visible.Where(r=>r.day==day).ToArray();
            Assert.AreEqual(body,added.Count(r=>r.placement=="책 본문")); Assert.AreEqual(notes,added.Count(r=>r.placement=="쪽지"));
            Assert.IsTrue(visible.All(r=>r.day<=day)); Assert.AreEqual(day==3?9:day==2?6:3,visible.Length);
        }
        [TestCase(8,"DOLL",2)] [TestCase(8,"CORP",2)] [TestCase(9,"DOLL",1)] [TestCase(9,"CORP",1)]
        public void OtherRouteNeverLeaksEvenIfItsIdIsInTheSavedHistory(int day,string route,int added)
        {
            var db=GameSpecDatabase.Load(); var state=new CampaignState(); state.Set("ROUTE",route);
            foreach(var r in db.rules) state.publishedRuleIds.Add(r.id);
            var visible=db.PublishedRules(day,state);
            Assert.AreEqual(added,visible.Count(r=>r.day==day)); Assert.IsTrue(visible.All(r=>r.route=="COMMON" || r.route==route));
            CollectionAssert.AreEqual(visible.OrderBy(r=>r.day).ThenBy(r=>r.order).Select(r=>r.id),visible.Select(r=>r.id));
        }
        [Test] public void UnpublishedFutureAndDayTenAreHidden()
        {
            var db=GameSpecDatabase.Load(); var state=new CampaignState(); state.publishedRuleIds.Add("R_D1_01"); state.publishedRuleIds.Add("R_D8_01");
            CollectionAssert.AreEqual(new[]{"R_D1_01"},db.PublishedRules(3,state).Select(r=>r.id));
            Assert.IsEmpty(db.PublishedRules(10,state)); Assert.IsEmpty(db.PublishedRules(9,null));
        }
    }
}
