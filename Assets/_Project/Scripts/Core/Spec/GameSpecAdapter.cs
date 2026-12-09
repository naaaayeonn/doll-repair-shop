using System;
using System.Collections.Generic;
using UnityEngine;

namespace DollShop.Core.Spec
{
    public static class GameSpecAdapter
    {
        // Legacy JSON remains the fallback for workbench actions and authored values still marked TBD.
        public static ShiftConfig Apply(ShiftConfig legacy, GameSpecDatabase database, int day, float carriedSanity)
        {
            var data = database?.Day(day);
            if (data == null) return legacy;
            // Non-work days retain presentation assets but never issue an order or run a work clock.
            var config = JsonUtility.FromJson<ShiftConfig>(JsonUtility.ToJson(legacy));
            config.campaignMode = database.campaignSpec; config.nonWorkDay = !data.hasWork;
            config.specDay = day; config.specStartMinute = data.startMinute; config.specMinutesPerSecond = data.minutesPerSecond;
            config.durationSeconds = data.hasWork ? (data.endMinute - data.startMinute) / data.minutesPerSecond : 0;
            var sanity = database.Stat("STAT_SANITY");
            config.maxSanity = sanity?.maximum ?? legacy.maxSanity;
            config.specInitialSanity = Mathf.Clamp(data.carrySanity ? carriedSanity : data.initialSanity, 0, config.maxSanity);
            config.abnormalChance = data.anomalyPercent / 100f;
            config.passiveDrainPerSecond = data.sanityDrainPerHour * data.minutesPerSecond / 60f;
            var templates = new List<ShiftTemplate>();
            var requested = data.dollIds;
            if (requested.Length > 0)
            {
                foreach (string id in requested)
                {
                    var doll = database.Doll(id);
                    if (doll == null) continue;
                    var original = Array.Find(legacy.templates, t => t.variant == doll.variant) ?? legacy.templates[0];
                    templates.Add(ApplyDoll(original, doll));
                }
                config.orderCount = templates.Count;
            }
            else
            {
                foreach (var original in legacy.templates)
                {
                    var doll = Array.Find(database.dolls, d => d != null && d.active && d.variant == original.variant);
                    // Omitted models retain their legacy template; no content is invented for pending days.
                    if (doll == null || doll.firstDay <= day) templates.Add(doll == null ? original : ApplyDoll(original, doll));
                }
            }
            config.templates = templates.ToArray();
            // TBD: game_spec 6장 — work-day counts keep the existing JSON fallback until authored day data arrives.
            if (!data.hasWork) config.orderCount = 0;
            config.Validate();
            return config;
        }

        private static ShiftTemplate ApplyDoll(ShiftTemplate original, DollDef doll)
        {
            var template = JsonUtility.FromJson<ShiftTemplate>(JsonUtility.ToJson(original));
            template.id = doll.id; template.name = doll.displayName;
            if (!string.IsNullOrEmpty(doll.variant)) template.variant = doll.variant;
            if (!doll.useExistingSeconds) template.targetSeconds = doll.repairSeconds;
            if (!doll.useExistingSteps)
            {
                template.steps = new string[doll.repairSteps]; template.actions = new RepairAction[doll.repairSteps];
                for (int i = 0; i < doll.repairSteps; i++)
                {
                    template.steps[i] = string.IsNullOrEmpty(doll.damage) ? $"수선 {i + 1}단계" : $"{doll.damage} · {i + 1}단계";
                    template.actions[i] = i == doll.repairSteps - 1 ? RepairAction.Seam : RepairAction.Prepare;
                }
            }
            return template;
        }
    }
}
