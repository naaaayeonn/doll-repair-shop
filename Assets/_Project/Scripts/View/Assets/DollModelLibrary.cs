using System;
using UnityEngine;

namespace DollShop.View
{
    /// <summary>Shared model and portrait paths for order variants and registry keys.</summary>
    public static class DollModelLibrary
    {
        public static string NormalizeVariant(string variant)
        {
            if (string.IsNullOrWhiteSpace(variant)) return null;
            string key = variant.Trim().ToUpperInvariant();
            if (key.StartsWith("VAR_", StringComparison.Ordinal))
            {
                var parts = key.Split('_');
                if (parts.Length != 3 || parts[2].Length == 0) return null;
                foreach (char digit in parts[2])
                    if (digit < '0' || digit > '9') return null;
                key = parts[1];
            }
            switch (key)
            {
                case "RABBIT": case "BEAR": case "FROG": case "SQUIRREL": case "SHEEP":
                    return key;
                default:
                    return null;
            }
        }

        public static GameObject LoadPrefab(string variant, bool repaired = false)
        {
            string key = NormalizeVariant(variant);
            if (key == null) return null;
            string name = key.Substring(0, 1) + key.Substring(1).ToLowerInvariant();
            var prefab = Resources.Load<GameObject>("DollModels/Drive/" + name);
            // The Drive models are static snapshots shared by both repair states.
            // Preserve the previous rabbit models as a fallback when the new asset is absent.
            if (prefab == null && key == "RABBIT")
                prefab = Resources.Load<GameObject>("DollModels/" + (repaired ? "RabbitRepaired" : "RabbitDamaged"));
            return prefab;
        }

        public static string PortraitResourcePath(string variant)
        {
            string key = NormalizeVariant(variant);
            return key == null ? null : "DollPortraits/" + key.ToLowerInvariant();
        }
    }
}
