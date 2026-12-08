using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DollShop.Core.Spec
{
    [Serializable] public sealed class SpecNumber { public string id; public float value; }
    [Serializable] public sealed class SpecTrigger { public string id; public float minute; }
    [Serializable] public sealed class SpecRuntimeState
    {
        public float clockOffset, clockSpeed;
        public string endingId;
        public CampaignState campaign = new CampaignState();
        public RuleResolutionState ruleHistory = new RuleResolutionState();
        public RuleIncident incident;
        public List<SpecNumber> numbers = new List<SpecNumber>();
        public List<SpecTrigger> triggers = new List<SpecTrigger>();
        public List<string> activeConditions = new List<string>();
    }

    public sealed class SpecSessionRuntime
    {
        private readonly GameSpecDatabase database;
        private readonly ShiftSession session;
        private readonly Dictionary<string, SpecCondition> conditions = new Dictionary<string, SpecCondition>();
        private bool evaluating;
        public SpecRuntimeState State { get; private set; } = new SpecRuntimeState();
        public EndingDef Ending => Array.Find(database.endings, e => e != null && e.active && e.id == State.endingId);
        public int Day { get; }

        public SpecSessionRuntime(ShiftSession session, GameSpecDatabase database, int day)
        {
            this.session = session; this.database = database; Day = day;
            State.campaign.Initialize(database);
            foreach (var rule in database.rules.Where(r => r != null && r.active && r.day <= day && r.route == "COMMON")) State.campaign.publishedRuleIds.Add(rule.id);
            foreach (var stat in database.stats) if (stat != null && stat.active)
                State.numbers.Add(new SpecNumber { id = stat.id, value = stat.initialValue });
        }
        public void Restore(SpecRuntimeState state)
        {
            if (state == null) return;
            if (!Finite(state.clockOffset) || !Finite(state.clockSpeed) || state.clockSpeed < 0 || state.numbers == null || state.triggers == null || state.activeConditions == null ||
                state.numbers.Any(n => n == null || !Finite(n.value)) || state.triggers.Any(t => t == null || !Finite(t.minute)))
                throw new ArgumentException("명세서 저장 상태가 올바르지 않습니다.");
            State = JsonUtility.FromJson<SpecRuntimeState>(JsonUtility.ToJson(state));
            State.campaign = State.campaign ?? new CampaignState();
            State.ruleHistory = State.ruleHistory ?? new RuleResolutionState();
            foreach (var stat in database.stats) if (stat != null && stat.active && !State.numbers.Any(n => n.id == stat.id))
                State.numbers.Add(new SpecNumber { id = stat.id, value = stat.initialValue });
        }
        private static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        private bool Test(string expression, ConditionContext context)
        {
            if (!conditions.TryGetValue(expression, out var condition))
            {
                if (!ConditionParser.TryParse(expression, out condition, out _)) return false;
                conditions.Add(expression, condition);
            }
            return condition.Evaluate(context);
        }
        public ConditionContext Context(string action = "", bool broken = false)
        {
            var c = State.campaign.Apply(new ConditionContext());
            foreach (var stat in State.numbers) c.Set(stat.id, stat.value);
            var data = database.Day(Day);
            c.Set("STAT_SANITY", session.Sanity).Set("STAT_TIME", session.SpecMinute).Set("STAT_TIME_SPEED", session.SpecSpeed)
                .Set("ACTION", action).Set("RULE_BROKEN", broken).Set("DAY", Day).Set("DAY_END_TIME", data?.endMinute ?? 0)
                .Set("종료시각", data?.endMinute ?? 1080).Set("수리완료수", session.Completed).Set("클리어조건", IsClear(c));
            return c;
        }
        private bool IsClear(ConditionContext context)
        {
            var day = database.Day(Day);
            bool all = session.Completed >= session.OrderCount;
            if (day == null || day.clearCondition == "") return all;
            if (day.clearAllDolls) return all;
            // Custom clear conditions can compare these values without referring to themselves.
            context.Set("STAT_SANITY", session.Sanity).Set("STAT_TIME", session.SpecMinute)
                .Set("수리완료수", session.Completed).Set("전체인형수", session.OrderCount).Set("DAY", Day);
            return Test(day.clearCondition, context);
        }
        private bool RuleBelongs(RuleDef rule)
        {
            var ids = database.Day(Day)?.ruleIds;
            return rule != null && rule.active && ((ids?.Length ?? 0) > 0 ? Array.IndexOf(ids, rule.id) >= 0 : rule.day == Day);
        }

        public void BeginIncident(RuleIncident incident)
        {
            if (incident == null || incident.day != Day) throw new ArgumentException("사건 날짜가 현재 날짜와 다릅니다.");
            State.incident = incident;
        }
        public void Tick(string action = "", bool dayEnd = false) => TickCore(action, dayEnd, false, null);
        private void TickCore(string action, bool dayEnd, bool reportedViolation, HashSet<string> dispatched)
        {
            if (evaluating || State.endingId != null && State.endingId != "") return;
            evaluating = true;
            try
            {
                var explicitEvents = dispatched ?? new HashSet<string>();
                bool broken = reportedViolation;
                foreach (var rule in database.rules)
                {
                    if (database.campaignSpec)
                    {
                        var resolved = RuleResolution.Evaluate(rule, State.incident, State.campaign, Context(action), action, State.ruleHistory);
                        broken |= resolved.verdict == RuleVerdict.Violated;
                        foreach (var id in resolved.events) if (explicitEvents.Add(id)) Fire(database.Event(id));
                        continue;
                    }
                    if (!RuleBelongs(rule)) continue;
                    bool violated = Test(rule.violationCondition, Context(action));
                    if (!Triggered("rule:" + rule.id, violated, 0)) continue;
                    broken = true;
                    foreach (var id in rule.violationEvents) if (explicitEvents.Add(id)) Fire(database.Event(id));
                }
                foreach (var item in database.events)
                {
                    if (item == null || !item.active || Day < item.firstDay || Day > item.lastDay) continue;
                    bool matches = Test(item.condition, Context(action, broken));
                    bool trigger = Triggered("event:" + item.id, matches, item.intervalMinutes);
                    if (trigger && !explicitEvents.Contains(item.id)) Fire(item);
                }
                if (database.campaignSpec)
                {
                    var decision = SpecCampaignEvaluator.Evaluate(database, State.campaign, Context(action, broken), Day);
                    if (decision.kind == CampaignDecisionKind.RetryDay)
                    { State.endingId = decision.id; session.FinishFromSpec(true); }
                    return; // Story playback and pending endings are owned by later campaign stages.
                }
                foreach (var ending in database.endings)
                {
                    if (ending == null || !ending.active) continue;
                    bool due = ending.timing == "즉시" || dayEnd && (ending.timing == "Day 종료 시" || ending.timing == $"Day{Day} 종료 시");
                    if (!due || !Test(ending.condition, Context(action, broken))) continue;
                    State.endingId = ending.id;
                    session.FinishFromSpec(ending.kind == "게임오버");
                    break;
                }
            }
            finally { evaluating = false; }
        }
        // Used by explicit interaction scripts: obey events cannot be inferred from an unrelated click.
        public void ResolveRule(string ruleId, bool violated)
        {
            var rule = Array.Find(database.rules, r => r != null && r.id == ruleId);
            if (database.campaignSpec || !RuleBelongs(rule) || evaluating) return; // Campaign rules require an authored incident + ACTION, never a UI-supplied verdict.
            var dispatched = new HashSet<string>();
            evaluating = true;
            try { foreach (var id in (violated ? rule.violationEvents : rule.obeyEvents).Distinct()) if (dispatched.Add(id)) Fire(database.Event(id)); }
            finally { evaluating = false; }
            TickCore("", false, violated, dispatched);
            Tick();
        }
        private bool Triggered(string id, bool matches, float interval)
        {
            bool wasActive = State.activeConditions.Contains(id);
            if (!matches) { State.activeConditions.Remove(id); return false; }
            if (!wasActive) State.activeConditions.Add(id);
            var prior = State.triggers.Find(t => t.id == id);
            float minute = session.SpecMinute;
            // TBD: game_spec 3장 / open_questions R-04. A multi-interval clock jump currently fires once, preserving the existing runtime policy.
            bool fire = !wasActive || interval > 0 && (prior == null || minute - prior.minute >= interval);
            if (fire)
            {
                if (prior == null) { prior = new SpecTrigger { id = id }; State.triggers.Add(prior); }
                prior.minute = minute;
            }
            return fire;
        }
        private void Fire(EventDef item)
        {
            if (item == null || !item.active || Day < item.firstDay || Day > item.lastDay) return;
            var stat = database.Stat(item.statId);
            if (item.statId == "NONE") { session.NotifySpecEvent(item.id, item.presentation); return; }
            if (stat == null || database.campaignSpec && Day == 1 && item.delta != 0) return;
            float value = item.statId == "STAT_SANITY" ? session.Sanity : item.statId == "STAT_TIME" ? session.SpecMinute : item.statId == "STAT_TIME_SPEED" ? session.SpecSpeed
                : State.numbers.Find(n => n.id == stat.id)?.value ?? stat.initialValue;
            float changed = value + item.delta;
            if (stat.hasMinimum) changed = Math.Max(stat.minimum, changed);
            // The clock may exceed its shift boundary; END_TIMEOUT and midnight conditions need that value.
            if (stat.hasMaximum && item.statId != "STAT_TIME") changed = Math.Min(stat.maximum, changed);
            if (item.statId == "STAT_SANITY") session.SetSpecSanity(changed);
            else if (item.statId == "STAT_TIME") State.clockOffset += changed - value;
            else if (item.statId == "STAT_TIME_SPEED")
            {
                changed = Math.Max(.001f, changed);
                State.clockOffset += session.Elapsed * (session.SpecSpeed - changed);
                State.clockSpeed = changed;
            }
            else
            {
                var number = State.numbers.Find(n => n.id == stat.id);
                if (number == null) State.numbers.Add(new SpecNumber { id = stat.id, value = changed }); else number.value = changed;
            }
            session.NotifySpecEvent(item.id, item.presentation);
        }
    }
}
