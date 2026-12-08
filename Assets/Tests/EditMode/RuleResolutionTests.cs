using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class RuleResolutionTests
    {
        private DollShop.Editor.GameSpecImportPlan plan;
        private RuleResolutionState history;
        private CampaignState state;
        [SetUp] public void Setup()
        {
            plan = SpecImportTests.Current(); history = new RuleResolutionState(); state = new CampaignState();
            state.Set("ROUTE", "CORP");
            state.publishedRuleIds.AddRange(plan.definitions.OfType<RuleDef>().Select(r => r.id));
        }
        [TearDown] public void Cleanup() => plan.Dispose();
        private RuleDef Rule(string id) => plan.definitions.OfType<RuleDef>().Single(r => r.id == id);
        private RuleResult Resolve(string id, string action, int day = 8, int sequence = 1, ConditionContext context = null) =>
            RuleResolution.Evaluate(Rule(id), new RuleIncident { day = day, orderId = 1, sequence = sequence, kind = "TEST", ruleIds = new[] { id } }, state, context ?? state.Apply(new ConditionContext()), action, history);
        [TestCase(false, false, RuleVerdict.Violated)]
        [TestCase(true, false, RuleVerdict.Violated)]
        [TestCase(false, true, RuleVerdict.Violated)]
        [TestCase(true, true, RuleVerdict.Obeyed)]
        public void PhotosAreJudgedOnlyAtTheConfirmedAction(bool before, bool after, RuleVerdict expected)
        {
            state.Set("FLAG_BEFORE_PHOTO", before); state.Set("FLAG_AFTER_PHOTO", after);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D2_01", "").verdict);
            Assert.AreEqual(expected, Resolve("R_D2_01", "CONFIRM_REPAIR_RECORD", 2).verdict);
        }
        [Test] public void UnrelatedActionsAndInactiveEventsDoNotInferCompliance()
        {
            state.Set("FLAG_EYE_TRACKING_EVENT", false);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D3_01", "TURN_DOLL_FACE_DOWN").verdict);
            state.Set("FLAG_EYE_TRACKING_EVENT", true);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D3_01", "HOVER").verdict);
            Assert.AreEqual(RuleVerdict.Obeyed, Resolve("R_D3_01", "TURN_DOLL_FACE_DOWN").verdict);
        }
        [TestCase("R_D5_01", "ARCHIVE_INTERNAL_NOTE", "FLAG_INTERNAL_NOTE_FOUND")]
        [TestCase("R_D7_02", "TELL_OWN_PAIN", "FLAG_DOLL_ASKS_PAIN")]
        public void SceneLifecycleGatesAlsoApplyToCompliance(string rule, string action, string flag)
        {
            state.Set(flag, false);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve(rule, action).verdict);
            state.Set(flag, true);
            Assert.AreEqual(RuleVerdict.Obeyed, Resolve(rule, action).verdict);
        }
        [Test] public void SwitchRulesShareOneEffectAcrossSaveAndAllowNewIncidents()
        {
            Assert.AreEqual("EV_RULE_SURGE", Resolve("R_D8_03", "SWITCH_STABILIZER_OFF").events.Single());
            history = JsonUtility.FromJson<RuleResolutionState>(JsonUtility.ToJson(history));
            Assert.IsEmpty(Resolve("R_D8_04", "SWITCH_STABILIZER_OFF").events);
            Assert.IsEmpty(Resolve("R_D8_03", "SWITCH_STABILIZER_OFF").events);
            Assert.AreEqual("EV_RULE_SURGE", Resolve("R_D8_03", "SWITCH_STABILIZER_OFF", 8, 2).events.Single());
        }
        [Test] public void RefusingSwitchHasNoSurgeAndFiltersRoutePublicationAndDay()
        {
            Assert.AreEqual("EV_RULE_REMOTE_OVERRIDE", Resolve("R_D8_03", "REFUSE_STABILIZER_SWITCH").events.Single());
            Assert.IsEmpty(Resolve("R_D8_04", "REFUSE_STABILIZER_SWITCH").events);
            state.Set("ROUTE", "DOLL");
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D8_03", "SWITCH_STABILIZER_OFF", 8, 2).verdict);
            state.Set("ROUTE", "CORP"); state.publishedRuleIds.Remove("R_D8_03");
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D8_03", "SWITCH_STABILIZER_OFF", 8, 2).verdict);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D8_04", "SWITCH_STABILIZER_OFF", 7, 2).verdict);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D8_04", "SWITCH_STABILIZER_OFF", 10, 2).verdict);
        }
        [Test] public void RuntimeDispatchesNoneOnceAndBlocksDayOneStatPenalties()
        {
            var db = ScriptableObject.CreateInstance<GameSpecDatabase>();
            try
            {
                db.campaignSpec = true; db.stats = plan.definitions.OfType<StatDef>().ToArray();
                db.rules = plan.definitions.OfType<RuleDef>().ToArray(); db.events = plan.definitions.OfType<EventDef>().ToArray();
                db.days = plan.definitions.OfType<DayData>().ToArray(); db.endings = plan.definitions.OfType<EndingDef>().ToArray();
                db.flags = plan.flags.ToArray(); db.stateFields = plan.stateFields.ToArray();
                var config = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("Days/Day01").text);
                config.specDay = 1; config.specStartMinute = 540; config.specMinutesPerSecond = 1; config.specInitialSanity = 100;
                var session = new ShiftSession(config, 1, db);
                int calls = 0; session.OnSpecEvent += (id, presentation) => calls++;
                session.Spec.BeginIncident(new RuleIncident { day = 1, orderId = 1, sequence = 1, kind = "TOOL", ruleIds = new[] { "R_D1_02" } });
                session.ReportSpecAction("RETURN_TOOL_TO_STAND"); session.ReportSpecAction("RETURN_TOOL_TO_STAND");
                Assert.AreEqual(1, calls);
                db.Event("EV_RULE_RESERVED_SLOT").statId = "STAT_SANITY"; db.Event("EV_RULE_RESERVED_SLOT").delta = -20;
                session.Spec.BeginIncident(new RuleIncident { day = 1, orderId = 1, sequence = 2, kind = "SLOT", ruleIds = new[] { "R_D1_03" } });
                session.ReportSpecAction("PLACE_IN_B11"); Assert.AreEqual(100, session.Sanity);
            }
            finally { Object.DestroyImmediate(db); }
        }
        [Test] public void CheckedBadgeIsNotReclassifiedAndNoneEventsAreDispatched()
        {
            state.Set("FLAG_VISITOR_ID_CHECKED", true);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D6_01", "HAND_OVER_BADGE_UNCHECKED", 6).verdict);
            state.Set("FLAG_VISITOR_ID_CHECKED", false);
            Assert.AreEqual(RuleVerdict.Violated, Resolve("R_D6_01", "HAND_OVER_BADGE_UNCHECKED", 6).verdict);
            state.Set("FLAG_VISITOR_ID_CHECKED", true);
            Assert.AreEqual(RuleVerdict.Unjudged, Resolve("R_D6_01", "COMPARE_VISITOR_ID", 6).verdict);
            Assert.AreEqual("EV_RULE_NONE", Resolve("R_D1_02", "RETURN_TOOL_TO_STAND", 1).events.Single());
        }
    }
}
