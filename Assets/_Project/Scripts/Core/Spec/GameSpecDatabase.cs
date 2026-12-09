using System;
using System.Text;
using System.Linq;
using UnityEngine;

namespace DollShop.Core.Spec
{
    [Serializable]
    public sealed class SpecRecord
    {
        public int chapter, tableRow, sourceLine;
        public SpecField[] fields;
        public string section;
        public string Get(string column) => Array.Find(fields ?? Array.Empty<SpecField>(), f => f.column == column).value ?? "";
    }

    public sealed class GameSpecDatabase : ScriptableObject
    {
        public string sourceHash;
        public bool campaignSpec;
        public SpecRecord[] flags = Array.Empty<SpecRecord>(), choices = Array.Empty<SpecRecord>(), unlocks = Array.Empty<SpecRecord>(), stateFields = Array.Empty<SpecRecord>();
        public StatDef[] stats = Array.Empty<StatDef>();
        public EventDef[] events = Array.Empty<EventDef>();
        public RuleDef[] rules = Array.Empty<RuleDef>();
        public DollDef[] dolls = Array.Empty<DollDef>();
        public DayData[] days = Array.Empty<DayData>();
        public EndingDef[] endings = Array.Empty<EndingDef>();
        public SpecRecord[] overview = Array.Empty<SpecRecord>(), screens = Array.Empty<SpecRecord>();

        public static GameSpecDatabase Load() => Resources.Load<GameSpecDatabase>("GameSpec/GameSpecDatabase");

        public DayData Day(int day) => Array.Find(days, item => item != null && item.active && item.day == day);
        public DollDef Doll(string id) => Array.Find(dolls, item => item != null && item.active && item.id == id);
        public StatDef Stat(string id) => Array.Find(stats, item => item != null && item.active && item.id == id);
        public EventDef Event(string id) => Array.Find(events, item => item != null && item.active && item.id == id);

        // Only published, route-appropriate text crosses into the player-facing book.
        public RuleDef[] PublishedRules(int day, CampaignState state)
        {
            if (day < 1 || day > 9 || state == null) return Array.Empty<RuleDef>();
            string route = Convert.ToString(state.Get("ROUTE", "NONE"));
            return rules.Where(r => r != null && r.active && r.day <= day && !string.IsNullOrEmpty(r.text) &&
                state.publishedRuleIds.Contains(r.id) && (r.route == "COMMON" || r.route == route))
                .OrderBy(r => r.day).ThenBy(r => r.order).ThenBy(r => r.id).ToArray();
        }
        public string RulesText(int day, string placement, string route = "NONE")
        {
            var text = new StringBuilder();
            var ordered = (RuleDef[])rules.Clone();
            Array.Sort(ordered, (a, b) => (a?.day ?? 0) != (b?.day ?? 0) ? (a?.day ?? 0).CompareTo(b?.day ?? 0) : (a?.order ?? 0).CompareTo(b?.order ?? 0));
            var settings = Day(day);
            foreach (var rule in ordered)
            {
                if (rule == null || !rule.active || rule.placement != placement) continue;
                bool belongs = settings != null && settings.ruleIds.Length > 0
                    ? Array.IndexOf(settings.ruleIds, rule.id) >= 0 : rule.day == day;
                if (campaignSpec) belongs = day <= 9 && rule.day <= day && (rule.route == "COMMON" || rule.route == route);
                if (!belongs || string.IsNullOrEmpty(rule.text)) continue;
                if (text.Length > 0) text.Append("\n\n");
                text.Append(rule.order).Append(". ").Append(rule.text);
            }
            return text.ToString();
        }
    }
}
