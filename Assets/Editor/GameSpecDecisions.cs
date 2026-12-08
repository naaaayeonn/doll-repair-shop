using System;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using DollShop.Core.Spec;
using UnityEngine;

namespace DollShop.Editor
{
    // Explicit adapter for the approved Q-01~16 prose format; unknown/missing values fail validation.
    // No story conversion and no guessed balance values live here.
    public static class GameSpecDecisions
    {
        public static void Apply(GameSpecImportPlan plan, string markdown)
        {
            if (!plan.campaignSpec) return;
            string text = GameSpecMarkdown.Clean(markdown.Replace("\r\n", "\n"));
            string Section(int number)
            {
                var match = Regex.Match(text, @"(?ms)^Q-" + number.ToString("00") + @"\.[^\n]*\n(.*?)(?=^Q-\d+\.|\z)");
                if (!match.Success) throw new FormatException("decisions.md에 Q-" + number.ToString("00") + " 결정이 없습니다.");
                return match.Groups[1].Value;
            }
            float Number(string source, string pattern)
            {
                var match = Regex.Match(source, pattern);
                if (!match.Success) throw new FormatException("decisions.md의 수치 형식을 확인하세요: " + pattern);
                return float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            }
            try
            {
                for (int i = 1; i <= 16; i++) Section(i);
                float sanity = Number(Section(4), @"업무 시작 시 정신력을 (\d+)");
                foreach (var day in plan.definitions.OfType<DayData>().Where(d => d.day <= 9))
                { day.initialSanity = sanity; day.carrySanity = false; day.useStatSanity = false; }
                foreach (var item in plan.definitions.Where(d => d.id == "EV_001" || d.id == "EV_004" || d.id == "STAT_TBD")) item.active = false;
                var midnight = plan.definitions.OfType<EventDef>().FirstOrDefault(e => e.id == "EV_003");
                if (midnight != null)
                {
                    var threshold = Regex.Match(midnight.condition, @">=\s*(\d+)");
                    if (!threshold.Success) throw new FormatException("EV_003의 시간 조건이 없습니다.");
                    midnight.condition = "(" + midnight.condition + ") AND DAY_END_TIME > " + threshold.Groups[1].Value;
                    // decisions R-04 owns cadence even if the lower-priority spec interval changes.
                    var cadence = Regex.Match(text, @"(?ms)^R-04\.[^\n]*\n(.*?)(?=^R-\d+\.|\z)");
                    if (!cadence.Success) throw new FormatException("decisions.md R-04의 경계 결정이 없습니다.");
                    midnight.fixedIntervalBoundaries = true;
                    midnight.intervalAnchorMinute = Number(cadence.Groups[1].Value, @"자정\((\d+)\)");
                    midnight.intervalMinutes = Number(cadence.Groups[1].Value, @"여러\s+(\d+)분 경계");
                }
                var money = ScriptableObject.CreateInstance<StatDef>();
                var moneySection = Section(11);
                money.id = Regex.Match(moneySection, @"STAT_[A-Z_]+").Value;
                if (money.id == "") throw new FormatException("돈 스탯 ID가 없습니다.");
                money.displayName = Regex.Match(moneySection, @"\(([^,]+), 단위").Groups[1].Value;
                money.initialValue = Number(moneySection, @"시작값 (\d+)");
                money.minimum = Number(moneySection, @"최솟값 (\d+)");
                money.hasMinimum = true; money.hasMaximum = false; money.chapter = 2;
                money.description = "decisions.md Q-11";
                if (!plan.definitions.Any(d => d.id == money.id)) plan.definitions.Add(money); else UnityEngine.Object.DestroyImmediate(money);
                var bunnySection = Section(8);
                var bunny = ScriptableObject.CreateInstance<DollDef>();
                bunny.id = Regex.Match(bunnySection, @"DOLL_[A-Z_]+").Value;
                bunny.displayName = Regex.Match(bunnySection, @"- ([^\n]+?) 데이터:").Groups[1].Value;
                bunny.modelFile = Regex.Match(bunnySection, @"[A-Za-z_]+\.glb").Value;
                bunny.variant = "RABBIT"; bunny.firstDay = (int)Number(bunnySection, @"첫 등장 Day(\d+)");
                bunny.damage = Regex.Match(bunnySection, @"손상 부위 ([^,\n]+)").Groups[1].Value.TrimEnd('.');
                bunny.symptoms = Regex.Match(bunnySection, @"(귀 끝[^\n.]+)").Value;
                bunny.mandatory = true; bunny.chapter = 5;
                if (bunny.id == "" || bunny.modelFile == "") throw new FormatException("토끼 데이터의 ID/모델이 없습니다.");
                if (!plan.definitions.Any(d => d.id == bunny.id)) plan.definitions.Add(bunny); else UnityEngine.Object.DestroyImmediate(bunny);
            }
            catch (FormatException e) { plan.diagnostics.Add(new SpecDiagnostic { error = true, message = e.Message }); }
        }
    }
}
