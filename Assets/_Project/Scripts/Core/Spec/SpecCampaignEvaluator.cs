using System;
using System.Linq;

namespace DollShop.Core.Spec
{
    public enum CampaignDecisionKind { None, Locked, Ending, IdentityOffer, RetryDay }
    public sealed class CampaignDecision
    {
        public CampaignDecisionKind kind;
        public string id;
    }
    // Returns a decision only; scene changes, completion records and checkpoints belong to later stages.
    public static class SpecCampaignEvaluator
    {
        public static CampaignDecision Evaluate(GameSpecDatabase database, CampaignState state, ConditionContext context, int day, bool storyLocked = false)
        {
            state.Apply(context).Set("DAY", day);
            if (storyLocked) context.Set("FLAG_STORY_LOCK", true);
            string pending = Convert.ToString(state.Get("PENDING_END", "NONE"));
            if (day == 10)
            {
                var unlock = database.unlocks.FirstOrDefault(r => r.Get("ID") == "UNLOCK_IDENTITY");
                bool validOffer = pending == "IDENTITY_OFFER" && unlock != null && RuleResolution.Test(unlock.Get("조건 또는 값"), context) &&
                    Equals(state.Get("FLAG_IDENTITY_CORRECT", false), true) && Equals(state.Get("CHOICE_D9", "NONE"), "REVEAL_IDENTITY");
                if (pending == "IDENTITY_OFFER" && !validOffer) return new CampaignDecision();
                if (validOffer && Equals(state.Get("CHOICE_JOB_OFFER", "NONE"), "NONE"))
                    return new CampaignDecision { kind = CampaignDecisionKind.IdentityOffer, id = pending };
                var ending = database.endings.FirstOrDefault(e => e != null && e.active && e.kind != "업무 실패" && e.kind != "게임오버" &&
                    (pending == "IDENTITY_OFFER" || e.id == pending) && RuleResolution.Test(e.condition, context));
                if (ending != null) return new CampaignDecision { kind = CampaignDecisionKind.Ending, id = ending.id };
            }
            if (storyLocked || Equals(state.Get("FLAG_STORY_LOCK", false), true)) return new CampaignDecision { kind = CampaignDecisionKind.Locked };
            // Common priority: fainting before timeout regardless of authored row order.
            foreach (string id in new[] { "END_INSANE", "END_TIMEOUT" })
            {
                if (day < 2 || day > (id == "END_INSANE" ? 9 : 7)) continue;
                var ending = database.endings.FirstOrDefault(e => e != null && e.active && e.id == id);
                if (ending != null && RuleResolution.Test(ending.condition, context))
                    return new CampaignDecision { kind = CampaignDecisionKind.RetryDay, id = id };
            }
            return new CampaignDecision();
        }
    }
}
