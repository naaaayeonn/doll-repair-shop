using System;
using UnityEngine;

namespace DollShop.Core.Spec
{
    public sealed class RuleDef : SpecDefinition
    {
        public int day = 1, order = 1;
        [TextArea] public string text;
        public bool isTrue = true;
        public string violationCondition, placement, storyboard;
        public string entryCondition = "true", obeyAction, route = "COMMON";
        public string[] obeyEvents = Array.Empty<string>(), violationEvents = Array.Empty<string>();
    }
}
