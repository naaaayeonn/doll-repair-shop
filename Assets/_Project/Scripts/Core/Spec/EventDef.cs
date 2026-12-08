namespace DollShop.Core.Spec
{
    public sealed class EventDef : SpecDefinition
    {
        public string displayName, condition, statId, presentation;
        public float delta, intervalMinutes;
        public int firstDay = 1, lastDay = 10;
    }
}
