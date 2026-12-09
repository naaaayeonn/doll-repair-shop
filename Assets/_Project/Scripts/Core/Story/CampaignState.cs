using System;
using System.Collections.Generic;
using System.Globalization;
using DollShop.Core.Spec;

namespace DollShop.Core
{
    [Serializable] public sealed class CampaignValue { public string id, value; }

    // Stage 1 state contract; daily checkpoints and disk persistence are connected in stage 2.
    [Serializable] public sealed class CampaignState
    {
        public List<CampaignValue> values = new List<CampaignValue>();
        public List<StoryEvidence> evidenceRecords = new List<StoryEvidence>();
        public List<string> publishedRuleIds = new List<string>();
        public void Set(string id, object value)
        {
            var item = values.Find(v => v.id == id);
            if (item == null) { item = new CampaignValue { id = id }; values.Add(item); }
            item.value = Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        public object Get(string id, object fallback = null)
        {
            var text = values.Find(v => v.id == id)?.value;
            if (text == null) return fallback;
            if (bool.TryParse(text, out bool b)) return b;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double n)) return n;
            return text;
        }
        public void Initialize(GameSpecDatabase database)
        {
            foreach (var row in database.stateFields)
            {
                string id = row.Get("ID");
                if (values.Exists(v => v.id == id)) continue;
                string initial = row.Get("초기값");
                if (initial != "" && !initial.StartsWith("TBD", StringComparison.OrdinalIgnoreCase)) Set(id, initial);
            }
            foreach (var row in database.flags)
                if (!values.Exists(v => v.id == row.Get("ID"))) Set(row.Get("ID"), false);
        }
        public ConditionContext Apply(ConditionContext context)
        {
            foreach (var item in values) context.Set(item.id, Get(item.id));
            return context;
        }
    }
}
