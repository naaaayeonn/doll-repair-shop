using System;
using System.Linq;
using DollShop.Core;
using DollShop.Core.Spec;
using NUnit.Framework;
using UnityEngine;

namespace DollShop.Tests
{
    public sealed class FixedIntervalEventTests
    {
        private DollShop.Editor.GameSpecImportPlan plan;
        private GameSpecDatabase database;
        private ShiftConfig config;
        [TearDown] public void Cleanup()
        { if (database != null) UnityEngine.Object.DestroyImmediate(database); plan?.Dispose(); }
        private ShiftSession Session(float start, int day = 3, float end = 1600)
        {
            plan = SpecImportTests.Current();
            Assert.IsFalse(plan.HasErrors, string.Join("\n", plan.diagnostics.Where(d => d.error)));
            database = ScriptableObject.CreateInstance<GameSpecDatabase>();
            database.campaignSpec = true;
            database.stats = plan.definitions.OfType<StatDef>().ToArray();
            database.days = plan.definitions.OfType<DayData>().ToArray();
            database.events = plan.definitions.OfType<EventDef>().ToArray();
            database.rules = plan.definitions.OfType<RuleDef>().ToArray();
            database.endings = plan.definitions.OfType<EndingDef>().ToArray();
            database.flags = plan.flags.ToArray(); database.stateFields = plan.stateFields.ToArray(); database.unlocks = plan.unlocks.ToArray();
            var data = database.Day(day); data.startMinute = start; data.endMinute = end;
            data.minutesPerSecond = 1; data.anomalyPercent = 0; data.sanityDrainPerHour = 0;
            config = GameSpecAdapter.Apply(JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text), database, day, 100);
            var session = new ShiftSession(config, 17, database);
            session.FinishArrival(); session.BeginCampaignWork(); return session;
        }
        private void SetClock(ShiftSession session, float minute)
        { session.Spec.State.clockOffset = minute - config.specStartMinute; session.Spec.Tick(); }
        [TestCase(1445, 1475, 3)]
        [TestCase(1435, 1475, 4)]
        [TestCase(1439, 1440, 1)]
        [TestCase(1445, 1449, 0)]
        [TestCase(1445, 1450, 1)]
        public void CrossedBoundariesAreAnchoredToMidnight(float from, float to, int count)
        {
            var session = Session(from); session.Spec.Tick();
            Assert.AreEqual(100, session.Sanity);
            var definition = database.Event("EV_003");
            Assert.IsTrue(definition.fixedIntervalBoundaries);
            Assert.AreEqual(1440, definition.intervalAnchorMinute);
            SetClock(session, to);
            Assert.AreEqual(100 - count * 5, session.Sanity);
            session.Spec.Tick(); Assert.AreEqual(100 - count * 5, session.Sanity, "Same boundary must not be repeated.");
        }
        [Test] public void ExactStartBoundaryIsEvaluatedOnce()
        {
            var session = Session(1440); session.Spec.Tick(); Assert.AreEqual(95, session.Sanity);
            session.Spec.Tick(); Assert.AreEqual(95, session.Sanity);
            SetClock(session, 1450); Assert.AreEqual(90, session.Sanity);
        }
        [Test] public void RepairClockJumpAppliesEveryBoundaryAndContinueDoesNotRepeatThem()
        {
            var session = Session(1445); session.Spec.Tick();
            session.ReportSpecAction("수리_완료");
            Assert.AreEqual(1475, session.SpecMinute); Assert.AreEqual(85, session.Sanity);
            var restored = ShiftSession.Restore(config, session.Capture(), database);
            restored.Spec.Tick(); Assert.AreEqual(85, restored.Sanity);
            restored.ReportSpecAction("수리_완료");
            Assert.AreEqual(1505, restored.SpecMinute); Assert.AreEqual(70, restored.Sanity);
        }
        [Test] public void SplittingTheSameClockProgressDoesNotChangeDamage()
        {
            var session = Session(1445); var start = session.Capture();
            SetClock(session, 1475); Assert.AreEqual(85, session.Sanity);
            var split = ShiftSession.Restore(config, start, database);
            foreach (float minute in new[] { 1450f, 1460f, 1470f, 1475f }) SetClock(split, minute);
            Assert.AreEqual(session.Sanity, split.Sanity);
        }
        [Test] public void EndAtMidnightDisablesTheEventEvenWhenClockJumpsPastIt()
        {
            var session = Session(1380, end: 1440); SetClock(session, 1475);
            Assert.AreEqual(100, session.Sanity);
        }
        [Test] public void ItDoesNotApplyBeforeDayThree()
        {
            var session = Session(1445, day: 2); SetClock(session, 1475);
            Assert.AreEqual(100, session.Sanity);
        }
        [Test] public void ManyBoundariesClampSanityWithoutLosingTheTotalDelta()
        {
            var session = Session(1445); SetClock(session, 1675);
            Assert.AreEqual(0, session.Sanity); Assert.AreEqual("END_INSANE", session.SpecEndingId);
        }
    }
}
