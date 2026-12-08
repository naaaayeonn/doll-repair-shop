using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using DollShop.Core.Spec;
using DollShop.Editor;
using NUnit.Framework;

namespace DollShop.Tests
{
    public sealed class SpecImportTests
    {
        public static GameSpecImportPlan Current() => GameSpecMarkdown.Parse(File.ReadAllText(GameSpecImporter.SourcePath), File.ReadAllText(GameSpecImporter.DecisionsPath));
        [Test] public void RepositoryGoogleExportImportsAllCampaignTablesAndDecisions()
        {
            using (var p = Current())
            {
                Assert.IsFalse(p.HasErrors, string.Join("\n", p.diagnostics.Where(d => d.error)));
                Assert.AreEqual(23, p.definitions.OfType<RuleDef>().Count());
                Assert.AreEqual(35, p.definitions.OfType<EventDef>().Count(e => e.id.StartsWith("EV_RULE_")));
                Assert.AreEqual(11, p.definitions.OfType<EndingDef>().Count());
                Assert.AreEqual(14, p.choices.Count); Assert.AreEqual(14, p.flags.Count);
                Assert.IsTrue(p.campaignSpec);
                var first = p.definitions.OfType<DayData>().Single(d => d.day == 1);
                Assert.IsFalse(first.hasWork); Assert.AreEqual(0, first.minutesPerSecond);
                Assert.IsEmpty(first.dollIds);
                Assert.AreEqual(100, p.definitions.OfType<DayData>().Single(d => d.day == 2).initialSanity);
                Assert.IsFalse(p.definitions.OfType<DayData>().Single(d => d.day == 2).carrySanity);
                Assert.IsFalse(p.definitions.Single(d => d.id == "EV_001").active);
                Assert.IsFalse(p.definitions.Single(d => d.id == "EV_004").active);
                Assert.IsTrue(p.definitions.OfType<DollDef>().Single(d => d.id == "DOLL_BUNNY").mandatory);
                Assert.IsFalse(p.definitions.OfType<StatDef>().Single(d => d.id == "STAT_MONEY").hasMaximum);
                Assert.IsTrue(p.definitions.OfType<EventDef>().Single(d => d.id == "EV_RULE_SURGE").deltaPending);
                StringAssert.Contains("DAY_END_TIME > 1440", p.definitions.OfType<EventDef>().Single(d => d.id == "EV_003").condition);
                var photo = p.definitions.OfType<RuleDef>().Single(r => r.id == "R_D2_01");
                Assert.AreEqual("CONFIRM_REPAIR_RECORD", photo.obeyAction);
                StringAssert.Contains("FLAG_BEFORE_PHOTO", photo.violationCondition);
                Assert.IsFalse(photo.entryCondition.Contains("FLAG_BEFORE_PHOTO"));
                Assert.AreEqual("CORP", p.definitions.OfType<RuleDef>().Single(r => r.id == "R_D8_03").route);
                Assert.IsFalse(p.definitions.Any(d => d.id == "END_GOOD"));
            }
        }
        [Test] public void DecorationsAreNormalizedWithoutChangingPhysicalDiagnosticLines()
        {
            string text = "> > ## **2\\. 수치**\n> > | ID | 이름 |\n> > | --- | --- |\n> > | STAT\\_X | 이름 | 여분 |";
            using (var p = GameSpecMarkdown.Parse(text))
            { Assert.IsTrue(p.diagnostics.Any(d => d.error && d.chapter == 2 && d.line == 4)); }
            Assert.AreEqual("STAT_TIME >= 1080 AND ACTION = 확인", GameSpecMarkdown.Clean(@"STAT\_TIME \>= 1080 AND ACTION \= 확인"));
        }
        [Test] public void DecisionCadenceTakesPriorityOverTheSpecInterval()
        {
            string source = File.ReadAllText(GameSpecImporter.SourcePath).Replace("10분마다", "20분마다");
            using (var p = GameSpecMarkdown.Parse(source, File.ReadAllText(GameSpecImporter.DecisionsPath)))
            {
                Assert.IsFalse(p.HasErrors, string.Join("\n", p.diagnostics.Where(d => d.error)));
                var periodic = p.definitions.OfType<EventDef>().Single(e => e.id == "EV_003");
                Assert.AreEqual(1440, periodic.intervalAnchorMinute); Assert.AreEqual(10, periodic.intervalMinutes);
            }
        }
        [Test] public void ImportDoesNotTreatExternalDocsAsAnAssetDatabasePath()
        {
            var invalidPaths = new List<string>();
            Application.LogCallback capture = (message, trace, type) =>
            { if (message.Contains("Invalid AssetDatabase path")) invalidPaths.Add(message); };
            Application.logMessageReceived += capture;
            try { Assert.IsTrue(GameSpecImporter.Import()); }
            finally { Application.logMessageReceived -= capture; }
            Assert.IsEmpty(invalidPaths, string.Join("\n", invalidPaths));
        }
        [Test] public void MissingOrMisspelledSymbolsAndDecisionSectionsRejectImport()
        {
            string source = File.ReadAllText(GameSpecImporter.SourcePath);
            string decisions = File.ReadAllText(GameSpecImporter.DecisionsPath);
            foreach (string bad in new[] { source.Replace("FLAG\\_BEFORE\\_PHOTO \\= false", "FLAG\\_BEFOR\\_PHOTO \\= false"), source.Replace("STAT\\_TIME \\>= DAY\\_END\\_TIME", "STAT\\_TIME \\>= STAT\\_END\\_TYPO") })
                using (var p = GameSpecMarkdown.Parse(bad, decisions)) Assert.IsTrue(p.HasErrors);
            using (var p = GameSpecMarkdown.Parse(source, "")) Assert.IsTrue(p.HasErrors);
        }
    }
}
