using System;

namespace DollShop.Core.Spec
{
    public sealed class DayData : SpecDefinition
    {
        public int day = 1;
        public bool hasWork = true;
        public float startMinute = 540, endMinute = 1080, minutesPerSecond = 1.8f;
        public float initialSanity = 100, anomalyPercent, sanityDrainPerHour;
        public bool carrySanity, clearAllDolls;
        public bool useStatStart, useStatEnd, useStatSanity, useStatSpeed;
        public string clearCondition, notes;
        public string[] dollIds = Array.Empty<string>(), ruleIds = Array.Empty<string>();
    }
}
