using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class SpecCampaignTests
    {
        private DollShop.Editor.GameSpecImportPlan plan;
        private GameSpecDatabase db;
        private CampaignState state;
        [SetUp] public void Setup()
        {
            plan = SpecImportTests.Current(); db = ScriptableObject.CreateInstance<GameSpecDatabase>();
            db.endings = plan.definitions.OfType<EndingDef>().ToArray(); db.unlocks = plan.unlocks.ToArray();
            state = new CampaignState(); state.Set("FLAG_STORY_LOCK", false);
        }
        [TearDown] public void Cleanup() { Object.DestroyImmediate(db); plan.Dispose(); }
        [TestCase("DOLL", "ESCAPE_ALONE", "NONE", "END_A")]
        [TestCase("DOLL", "KEEP_WORKING", "NONE", "END_B")]
        [TestCase("DOLL", "DESTROY_DOLLS", "STAY", "END_C")]
        [TestCase("DOLL", "DESTROY_DOLLS", "FLEE", "END_D")]
        [TestCase("DOLL", "CALL_VISITOR_AGAIN", "NONE", "END_E")]
        [TestCase("CORP", "FOLLOW_VISITOR", "NONE", "END_F")]
        [TestCase("CORP", "GIVE_UP_ESCAPE", "NONE", "END_G")]
        [TestCase("CORP", "AMBUSH_VISITOR", "NONE", "END_H")]
        public void AuthoredEndingsBeatFaintAndClock(string route, string choice, string after, string ending)
        {
            state.Set("ROUTE", route); state.Set("CHOICE_D9", choice); state.Set("CHOICE_AFTER_DESTROY", after);
            state.Set("PENDING_END", ending); state.Set("FLAG_STORY_LOCK", true);
            var result = SpecCampaignEvaluator.Evaluate(db, state, new ConditionContext().Set("STAT_SANITY", 0).Set("STAT_TIME", 2000), 10);
            Assert.AreEqual(CampaignDecisionKind.Ending, result.kind); Assert.AreEqual(ending, result.id);
        }
        [Test] public void HiddenOfferNeedsAcceptanceAndCurrentRunEvidence()
        {
            state.Set("ROUTE", "CORP"); state.Set("CHOICE_D9", "REVEAL_IDENTITY"); state.Set("FLAG_IDENTITY_CORRECT", true);
            state.Set("PENDING_END", "IDENTITY_OFFER");
            state.Set("META_CLEAR_COUNT", 1); state.Set("RUN_INDEX", 2);
            foreach (string flag in new[] { "FLAG_CLUE_CARD", "FLAG_CLUE_DEVELOPMENT", "FLAG_CLUE_B11" }) state.Set(flag, true);
            var context = new ConditionContext();
            Assert.AreEqual(CampaignDecisionKind.IdentityOffer, SpecCampaignEvaluator.Evaluate(db, state, context, 10).kind);
            state.Set("CHOICE_JOB_OFFER", "ACCEPT"); state.Set("RUN_INDEX", 1);
            Assert.AreEqual(CampaignDecisionKind.None, SpecCampaignEvaluator.Evaluate(db, state, context, 10).kind);
            state.Set("META_CLEAR_COUNT", 1); state.Set("RUN_INDEX", 2);
            foreach (string flag in new[] { "FLAG_CLUE_CARD", "FLAG_CLUE_DEVELOPMENT", "FLAG_CLUE_B11" }) state.Set(flag, true);
            Assert.AreEqual("END_I", SpecCampaignEvaluator.Evaluate(db, state, context, 10).id);
            state.Set("CHOICE_JOB_OFFER", "REJECT");
            Assert.AreEqual("END_F", SpecCampaignEvaluator.Evaluate(db, state, context, 10).id);
        }
        [Test] public void LockAndDayRangesAndFailurePriorityAreCommonRules()
        {
            var context = new ConditionContext().Set("STAT_SANITY", 0).Set("STAT_TIME", 1500).Set("DAY_END_TIME", 1440).Set("FLAG_DAY_WORK_CLEARED", false);
            Assert.AreEqual("END_INSANE", SpecCampaignEvaluator.Evaluate(db, state, context, 2).id);
            state.Set("FLAG_STORY_LOCK", true);
            Assert.AreEqual(CampaignDecisionKind.Locked, SpecCampaignEvaluator.Evaluate(db, state, context, 2).kind);
            state.Set("FLAG_STORY_LOCK", false); context.Set("STAT_SANITY", 100);
            Assert.AreEqual("END_TIMEOUT", SpecCampaignEvaluator.Evaluate(db, state, context, 7).id);
            Assert.AreEqual(CampaignDecisionKind.None, SpecCampaignEvaluator.Evaluate(db, state, context, 8).kind);
            context.Set("STAT_SANITY", 0);
            Assert.AreEqual(CampaignDecisionKind.None, SpecCampaignEvaluator.Evaluate(db, state, context, 1).kind);
        }
        [Test] public void UnknownRightHandVariableCannotBecomeAnEnumLiteral()
        {
            Assert.IsTrue(ConditionParser.TryParse("STAT_TIME >= DAY_END_TIME", out var condition, out _));
            CollectionAssert.Contains(condition.Identifiers, "DAY_END_TIME");
            Assert.IsFalse(condition.Evaluate(new ConditionContext().Set("STAT_TIME", 2000)));
            Assert.IsTrue(condition.Evaluate(new ConditionContext().Set("STAT_TIME", 2000).Set("DAY_END_TIME", 1440)));
        }
    }
}
