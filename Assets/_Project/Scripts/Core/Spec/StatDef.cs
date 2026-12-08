namespace DollShop.Core.Spec
{
    public sealed class StatDef : SpecDefinition
    {
        public string displayName, zeroResult, displayMode;
        public float initialValue, minimum, maximum = 100;
        public bool hasMinimum = true, hasMaximum = true;
        [UnityEngine.TextArea] public string description;
    }
}
