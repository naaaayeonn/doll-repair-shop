using System;
using System.Collections.Generic;
using System.Linq;

namespace DollShop.Core.Spec
{
    public enum RuleVerdict { Unjudged, Obeyed, Violated }
    [Serializable] public sealed class RuleIncident
    {
        public int day, orderId, sequence;
        public string kind;
        public string[] ruleIds = Array.Empty<string>();
        public string Key => day + ":" + orderId + ":" + kind + ":" + sequence;
    }
    [Serializable] public sealed class RuleResolutionState
    {
        public List<string> appliedEvents = new List<string>();
        public List<string> resolvedRules = new List<string>();
    }
    public sealed class RuleResult
    {
        public RuleVerdict verdict;
        public string[] events = Array.Empty<string>();
    }
    public static class RuleResolution
    {
        public static RuleResult Evaluate(RuleDef rule, RuleIncident incident, CampaignState state,
            ConditionContext context, string action, RuleResolutionState history)
        {
            var result = new RuleResult();
            if (rule == null || !rule.active || incident == null || history == null || state == null || context == null || string.IsNullOrEmpty(action) ||
                incident.day < rule.day || incident.day > 9 || !incident.ruleIds.Contains(rule.id) ||
                !state.publishedRuleIds.Contains(rule.id) ||
                (rule.route != "COMMON" && !Equals(state.Get("ROUTE"), rule.route))) return result;
            string resolved = incident.Key + ":" + rule.id;
            if (history.resolvedRules.Contains(resolved)) return result;
            context.Set("RULE_ACTIVE", rule.id).Set("ACTION", action);
            if (!Test(rule.entryCondition, context)) return result;
            bool violated = Test(rule.violationCondition, context);
            if (!violated && action != rule.obeyAction) return result;
            result.verdict = violated ? RuleVerdict.Violated : RuleVerdict.Obeyed;
            history.resolvedRules.Add(resolved);
            result.events = (violated ? rule.violationEvents : rule.obeyEvents).Distinct()
                .Where(id => !history.appliedEvents.Contains(incident.Key + ":" + id)).ToArray();
            foreach (string id in result.events) history.appliedEvents.Add(incident.Key + ":" + id);
            return result;
        }
        internal static bool Test(string expression, ConditionContext context) =>
            ConditionParser.TryParse(expression, out var parsed, out _) && parsed.Evaluate(context);
    }
}
