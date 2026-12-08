using System;

namespace DollShop.Core.Spec
{
    public sealed class DollDef : SpecDefinition
    {
        public string displayName, modelFile, variant, figmaCharacter, damage, symptoms;
        public int firstDay = 1, repairSteps = 2;
        public float repairSeconds = 40;
        public bool useExistingSteps = true, useExistingSeconds = true;
        public bool mandatory;
        public string[] relatedRules = Array.Empty<string>();
    }
}
