using System;
using UnityEngine;

namespace DollShop.Core.Spec
{
    [Serializable]
    public struct SpecField
    {
        public string column;
        [TextArea] public string value;
    }

    public abstract class SpecDefinition : ScriptableObject
    {
        public string id;
        public int chapter, tableRow, sourceLine;
        public bool active = true;
        public SpecField[] sourceFields = Array.Empty<SpecField>();
    }
}
