using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DollShop.Core;
using DollShop.Core.Spec;
using DollShop.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace DollShop.Tests
{
    public sealed class GameSpecTests
    {
        private static string Source => File.ReadAllText("Assets/Tests/EditMode/Fixtures/game_spec_template.md");

        [TestCase("STAT_TIME >= 1080 AND ACTION = 인형_눈_마주침", true)]
        [TestCase("STAT_TIME < 1080 OR ACTION = 다른행동 AND RULE_BROKEN = true", false)]
        [TestCase("(STAT_TIME < 1080 OR ACTION = 인형_눈_마주침) AND RULE_BROKEN = false", true)]
        [TestCase("STAT_TIME >= 종료시각 AND 클리어조건 = false", true)]
        [TestCase("ACTION != '다른 행동'", true)]
        [TestCase("ACTION != \"\"", true)]
        [TestCase("UNKNOWN != 0", false)]
        [TestCase("true AND false OR true", true)]
        [TestCase("STAT_TIME < '많음'", false)]
        public void ConditionsRespectPrecedenceAndUnicode(string expression, bool expected)
        {
            Assert.IsTrue(ConditionParser.TryParse(expression, out var condition, out string error), error);
            var c = new ConditionContext().Set("STAT_TIME", 1080).Set("ACTION", "인형_눈_마주침").Set("RULE_BROKEN", false)
                .Set("종료시각", 1080).Set("클리어조건", false);
            Assert.AreEqual(expected, condition.Evaluate(c));
        }
        [TestCase("STAT_TIME >=")]
        [TestCase("STAT_TIME > 1 AND")]
        [TestCase("(STAT_TIME = 1")]
        [TestCase("ACTION = \"열린 따옴표")]
        [TestCase("STAT_TIME => 1")]
        [TestCase("STAT_TIME = 1 garbage")]
        [TestCase("STAT_TIME = 1 \"\"")]
        public void MalformedConditionsHaveAnOffset(string expression)
        {
            Assert.IsFalse(ConditionParser.TryParse(expression, out _, out string error));
            StringAssert.Contains("번째 문자", error);
        }
        [Test] public void TemplateImportsAllTablesAndPreservesExtraColumns()
        {
            using (var plan = GameSpecMarkdown.Parse(Source))
            {
                Assert.IsFalse(plan.HasErrors, string.Join("\n", plan.diagnostics.Where(d => d.error)));
                Assert.AreEqual(8, plan.tables); Assert.AreEqual(29, plan.definitions.Count);
                Assert.AreEqual(7, plan.overview.Count); Assert.AreEqual(6, plan.screens.Count);
                Assert.Greater(plan.tbdCount, 100);
                Assert.IsNotNull(plan.definitions.Single(d => d.id == "STAT_TBD"));
                var day = (DayData)plan.definitions.Single(d => d.id == "DAY_01");
                Assert.AreEqual(1.8f, day.minutesPerSecond); Assert.AreEqual("DOLL_TEDDY", day.dollIds[0]);
                var midnight = (EventDef)plan.definitions.Single(d => d.id == "EV_003");
                Assert.AreEqual(-5, midnight.delta); Assert.AreEqual(10, midnight.intervalMinutes); Assert.AreEqual(3, midnight.firstDay);
            }
            // Test a standalone malformed table too: row/physical line diagnostics must remain accurate.
            using (var plan = GameSpecMarkdown.Parse("## 2. 수치\n| ID | 이름 |\n| --- | --- |\n| STAT_X | 이름 | 여분 |"))
            {
                var error = plan.diagnostics.First(d => d.error && d.row == 1);
                Assert.AreEqual(2, error.chapter); Assert.AreEqual(4, error.line);
            }
        }
        [Test] public void BadNumbersDuplicateIdsAndMissingReferencesBlockTheWholeImport()
        {
            foreach (string changed in new[] {
                Source.Replace("| 1 | 540 |", "| 1 | 오백 |"),
                Source.Replace("EV\\_004", "EV\\_001"),
                Source.Replace("DOLL\\_TEDDY | R\\_D1", "DOLL\\_MISSING | R\\_D1"),
                Source.Replace("STAT_TIME >= 1080 AND ACTION", "STAT_TIME >= AND ACTION"),
                Source.Replace("RULE_BROKEN", "RULE_BROKNE") })
                using (var plan = GameSpecMarkdown.Parse(changed)) Assert.IsTrue(plan.HasErrors);
        }
        [Test] public void EscapedPipesFencesAndExtraColumnsArePreserved()
        {
            string changed = Source.Replace("| 플랫폼 / 해상도 | PC / 1920x1080 |", "| 플랫폼 / 해상도 | PC \\| Android |");
            using (var plan = GameSpecMarkdown.Parse(changed + "\n```\n| fake | table |\n```"))
            {
                Assert.IsFalse(plan.HasErrors); Assert.AreEqual(8, plan.tables);
                Assert.AreEqual("PC | Android", plan.overview[5].fields[1].value);
            }
            // New columns remain available even before a dedicated runtime field exists.
            // Exercise additional columns without relying on a hand-written fixed column count.
            string[] lines = Source.Split('\n'); bool inOverview = false;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("| 항목 |")) inOverview = true;
                if (inOverview && lines[i].StartsWith("|")) lines[i] += lines[i].Contains("---") ? " --- |" : " 추가 |";
                else if (inOverview) break;
            }
            using (var plan = GameSpecMarkdown.Parse(string.Join("\n", lines)))
            { Assert.IsFalse(plan.HasErrors); Assert.AreEqual("추가", plan.overview[0].fields[2].value); }
        }
        [Test] public void ReimportPreservesGuidAndRetiredIdsCanReturn()
        {
            string original = Source;
            string userSource = File.ReadAllText(GameSpecImporter.SourcePath);
            try
            {
                File.WriteAllText(GameSpecImporter.SourcePath, original);
                Assert.IsTrue(GameSpecImporter.Import());
                string path = GameSpecImporter.OutputPath + "/StatDef/STAT_TBD.asset";
                string guid = AssetDatabase.AssetPathToGUID(path);
                var heldReference = AssetDatabase.LoadAssetAtPath<StatDef>(path);
                File.WriteAllText(GameSpecImporter.SourcePath, original.Replace("(추가 수치: 돈, 평판, 의심도 등)", "참조 유지 테스트"));
                Assert.IsTrue(GameSpecImporter.Import()); Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
                Assert.AreEqual("참조 유지 테스트", heldReference.displayName);
                string changed = Regex.Replace(original, @"^\| STAT\\_TBD .*\r?\n", "", RegexOptions.Multiline);
                File.WriteAllText(GameSpecImporter.SourcePath, changed); Assert.IsTrue(GameSpecImporter.Import());
                Assert.IsFalse(heldReference.active); Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(path));
                File.WriteAllText(GameSpecImporter.SourcePath, original); Assert.IsTrue(GameSpecImporter.Import()); Assert.IsTrue(heldReference.active);
                File.WriteAllText(GameSpecImporter.SourcePath, original.Replace("| 1 | 540 |", "| 1 | 오류 |"));
                string before = EditorJsonUtility.ToJson(heldReference);
                Assert.IsFalse(GameSpecImporter.Import()); Assert.AreEqual(before, EditorJsonUtility.ToJson(heldReference));
            }
            finally { File.WriteAllText(GameSpecImporter.SourcePath, userSource); GameSpecImporter.Import(); }
        }
        [UnityTest] public IEnumerator PostprocessorImportsAnEditedMd()
        {
            string original = Source;
            string userSource = File.ReadAllText(GameSpecImporter.SourcePath);
            try
            {
                string changed = original.Replace("| 장르 | TBD |", "| 장르 | 자동임포트 검증 |");
                File.WriteAllText(GameSpecImporter.SourcePath, changed);
                AssetDatabase.ImportAsset(GameSpecImporter.SourcePath, ImportAssetOptions.ForceUpdate);
                for (int i = 0; i < 120; i++)
                {
                    var db = AssetDatabase.LoadAssetAtPath<GameSpecDatabase>(GameSpecImporter.DatabasePath);
                    if (db != null && db.sourceHash == GameSpecImporter.Hash(changed)) yield break;
                    yield return null;
                }
                Assert.Fail("AssetPostprocessor가 md 변경을 반영하지 않았습니다.");
            }
            finally { File.WriteAllText(GameSpecImporter.SourcePath, userSource); GameSpecImporter.Import(); }
        }
        [Test] public void RuntimeUsesDaysRulesEventsAndCheckpointWithoutDoubleApplying()
        {
            using (var plan = GameSpecMarkdown.Parse(Source))
            {
                var db = ScriptableObject.CreateInstance<GameSpecDatabase>();
                try
                {
                    db.stats = plan.definitions.OfType<StatDef>().ToArray(); db.days = plan.definitions.OfType<DayData>().ToArray();
                    db.events = plan.definitions.OfType<EventDef>().ToArray(); db.rules = plan.definitions.OfType<RuleDef>().ToArray();
                    db.dolls = plan.definitions.OfType<DollDef>().ToArray(); db.endings = plan.definitions.OfType<EndingDef>().ToArray();
                    var legacy = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("Days/Day01").text);
                    var config = GameSpecAdapter.Apply(legacy, db, 1, 61);
                    Assert.AreEqual(1, config.orderCount); Assert.AreEqual("BEAR", config.templates[0].variant);
                    Assert.AreEqual(300, config.durationSeconds, .001f); Assert.AreEqual(0, config.passiveDrainPerSecond);
                    var session = new ShiftSession(config, 2, db);
                    session.ReportSpecAction("수리_완료"); Assert.AreEqual(570, session.SpecMinute, .001f);
                    session.ReportSpecAction("수리_완료"); Assert.AreEqual(600, session.SpecMinute, .001f);
                    session.ResolveSpecRule("R_D1_01", true); Assert.AreEqual(80, session.Sanity);
                    var saved = session.Capture(); var restored = ShiftSession.Restore(config, saved, db);
                    Assert.AreEqual(session.SpecMinute, restored.SpecMinute); Assert.AreEqual(80, restored.Sanity);
                    restored.Advance(1); Assert.AreEqual(80, restored.Sanity); Assert.AreEqual(601.8f, restored.SpecMinute, .01f);
                    var day2 = GameSpecAdapter.Apply(legacy, db, 2, restored.Sanity); Assert.AreEqual(80, day2.specInitialSanity);
                    StringAssert.Contains("오후 6시", db.RulesText(1, "책 본문"));
                    var pendingRule = db.rules.Single(r => r.id == "R_D1_02");
                    pendingRule.violationEvents = Array.Empty<string>();
                    restored.ResolveSpecRule(pendingRule.id, true); Assert.AreEqual(60, restored.Sanity);
                    restored.ResolveSpecRule(pendingRule.id, true); Assert.AreEqual(40, restored.Sanity);
                    // The example rule dispatches EV_001 explicitly and via RULE_BROKEN; it must fire once.
                    session.Spec.State.clockOffset = 1080 - config.specStartMinute;
                    session.ReportSpecAction("인형_눈_마주침"); Assert.AreEqual(60, session.Sanity);
                    Assert.AreEqual("END_TIMEOUT", session.SpecEndingId); Assert.IsTrue(session.Report.Value.RestartRequired);
                }
                finally { UnityEngine.Object.DestroyImmediate(db); }
            }
        }
        [Test] public void PeriodicEventsResumeTheirIntervalAndZeroSanityUsesAuthoredEnding()
        {
            using (var plan = GameSpecMarkdown.Parse(Source))
            {
                var db = Database(plan);
                try
                {
                    var day = db.Day(3); day.startMinute = 1440; day.endMinute = 1560; day.minutesPerSecond = 2;
                    day.initialSanity = 100; day.sanityDrainPerHour = 0; day.anomalyPercent = 0;
                    var config = GameSpecAdapter.Apply(JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("Days/Day03").text), db, 3, 100);
                    var session = new ShiftSession(config, 1, db);
                    session.Advance(1); Assert.AreEqual(95, session.Sanity);
                    session.Advance(3); Assert.AreEqual(95, session.Sanity);
                    var restored = ShiftSession.Restore(config, session.Capture(), db);
                    restored.Advance(2); Assert.AreEqual(90, restored.Sanity);
                    // Turn a normal action into a lethal authored event; the faint system must not override the ending.
                    var lethal = db.Event("EV_002"); lethal.statId = "STAT_SANITY"; lethal.delta = -100;
                    restored.ReportSpecAction("수리_완료");
                    Assert.AreEqual("END_INSANE", restored.SpecEndingId); Assert.AreEqual(0, restored.Faints);
                    Assert.IsTrue(restored.Report.Value.RestartRequired);
                    var ended = ShiftSession.Restore(config, restored.Capture(), db);
                    Assert.AreEqual("END_INSANE", ended.SpecEndingId); Assert.AreEqual(ShiftPhase.Ended, ended.Phase);
                }
                finally { UnityEngine.Object.DestroyImmediate(db); }
            }
        }
        [Test] public void SpeedEventsKeepTheClockContinuousAndCarriedSanityDoesNotInvalidateResume()
        {
            using (var plan = GameSpecMarkdown.Parse(Source))
            {
                var db = Database(plan);
                try
                {
                    var day = db.Day(2); day.anomalyPercent = 0; day.sanityDrainPerHour = 0;
                    var legacy = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("Days/Day02").text);
                    var config = GameSpecAdapter.Apply(legacy, db, 2, 77);
                    var session = new ShiftSession(config, 1, db);
                    var speedEvent = db.Event("EV_004"); speedEvent.condition = "ACTION = 가속"; speedEvent.statId = "STAT_TIME_SPEED"; speedEvent.delta = 1;
                    session.Advance(5); float before = session.SpecMinute;
                    session.ReportSpecAction("가속"); Assert.AreEqual(before, session.SpecMinute, .001f);
                    session.Advance(1); Assert.AreEqual(before + 2.8f, session.SpecMinute, .001f);
                    var saved = session.Capture();
                    config.specInitialSanity = 55; // SaveSystem reloads the current sanity, not the day-start value.
                    var restored = ShiftSession.Restore(config, saved, db);
                    Assert.AreEqual(77, restored.Sanity); Assert.AreEqual(2.8f, restored.SpecSpeed, .001f);
                    restored.Advance(1); Assert.AreEqual(before + 5.6f, restored.SpecMinute, .002f);
                }
                finally { UnityEngine.Object.DestroyImmediate(db); }
            }
        }
        private static GameSpecDatabase Database(GameSpecImportPlan plan)
        {
            var db = ScriptableObject.CreateInstance<GameSpecDatabase>();
            db.stats = plan.definitions.OfType<StatDef>().ToArray(); db.days = plan.definitions.OfType<DayData>().ToArray();
            db.events = plan.definitions.OfType<EventDef>().ToArray(); db.rules = plan.definitions.OfType<RuleDef>().ToArray();
            db.dolls = plan.definitions.OfType<DollDef>().ToArray(); db.endings = plan.definitions.OfType<EndingDef>().ToArray();
            return db;
        }
    }
}
