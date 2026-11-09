using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    // The four navigation illustrations (14-17) are intentionally outside this set.
    public enum DesignUiAsset
    {
        Background = 1,
        Rabbit = 2,
        InspectionBoard = 3,
        CctvMonitor = 4,
        DeskLamp = 5,
        Scissors = 6,
        Thread = 7,
        Cotton = 8,
        Buttons = 9,
        DayHud = 10,
        SanityHud = 11,
        MoneyHud = 12,
        DiamondHud = 13,
        Gingham = 18,
        Needle = 19,
        RotationArrows = 20,
        FabricScraps = 21,
        DisplayShelf = 22
    }

    /// <summary>Optional original artwork. Missing files leave the existing UI intact.</summary>
    public static class DesignUiAssets
    {
        public const string ResourceFolder = "DesignUI";
        private static readonly Dictionary<DesignUiAsset, Texture2D> textures = new Dictionary<DesignUiAsset, Texture2D>();
        private static readonly Dictionary<DesignUiAsset, Sprite> sprites = new Dictionary<DesignUiAsset, Sprite>();
        private static bool loaded;

        public static bool TryParseId(string filename, out DesignUiAsset id)
        {
            id = default;
            if (string.IsNullOrEmpty(filename)) return false;
            int length = 0;
            while (length < filename.Length && filename[length] >= '0' && filename[length] <= '9') length++;
            if (length == 0 || length > 2) return false;
            if (length < filename.Length && filename[length] != '_' && filename[length] != '-' &&
                filename[length] != ' ' && filename[length] != '.') return false;
            if (!int.TryParse(filename.Substring(0, length), out int number)) return false;
            id = (DesignUiAsset)number;
            return Enum.IsDefined(typeof(DesignUiAsset), id);
        }

        public static Texture2D Texture(DesignUiAsset id)
        {
            if (!loaded)
            {
                loaded = true;
                var duplicates = new HashSet<DesignUiAsset>();
                foreach (var texture in Resources.LoadAll<Texture2D>(ResourceFolder))
                {
                    if (!TryParseId(texture.name, out var key) || duplicates.Contains(key)) continue;
                    if (textures.ContainsKey(key))
                    {
                        textures.Remove(key);
                        duplicates.Add(key);
                        Debug.LogWarning($"Design UI has duplicate artwork number {(int)key:00}; using the existing UI for this item.");
                    }
                    else textures.Add(key, texture);
                }
            }
            return textures.TryGetValue(id, out var artwork) ? artwork : null;
        }

        public static bool TryApply(Image target, DesignUiAsset id, bool preserveAspect = false)
        {
            if (target == null) return false;
            var texture = Texture(id);
            if (texture == null) return false;
            if (!sprites.TryGetValue(id, out var sprite) || sprite == null)
            {
                sprite = Sprite.Create(texture, ArtworkRect(id, texture),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                sprite.name = texture.name;
                sprites[id] = sprite;
            }
            target.sprite = sprite;
            target.type = Image.Type.Simple;
            target.color = Color.white;
            target.preserveAspect = preserveAspect;
            var outline = target.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            return true;
        }

        // The supplied FIG embeds large transparent canvases around the illustrations.
        // These measured rectangles preserve the original PNGs and remove only the
        // unused margin for layout. Different-sized future exports use their full canvas.
        public static Rect ArtworkRect(DesignUiAsset id, Texture2D texture)
        {
            switch (id)
            {
                case DesignUiAsset.Rabbit: return SourceRect(texture, 1312, 1199, 120, 22, 1166, 1187);
                case DesignUiAsset.InspectionBoard: return SourceRect(texture, 1672, 941, 228, 65, 1447, 864);
                case DesignUiAsset.CctvMonitor: return SourceRect(texture, 1536, 1024, 239, 92, 1297, 934);
                case DesignUiAsset.DeskLamp: return SourceRect(texture, 1536, 1024, 482, 42, 1206, 975);
                case DesignUiAsset.Scissors: return SourceRect(texture, 1536, 1024, 31, 107, 1521, 919);
                case DesignUiAsset.Thread: return SourceRect(texture, 1536, 1024, 217, 46, 1438, 994);
                case DesignUiAsset.Cotton: return SourceRect(texture, 1619, 971, 157, 180, 1453, 831);
                case DesignUiAsset.Buttons: return SourceRect(texture, 1774, 887, 141, 115, 1649, 791);
                case DesignUiAsset.DayHud: return SourceRect(texture, 1947, 808, 179, 129, 1822, 668);
                case DesignUiAsset.SanityHud: return SourceRect(texture, 1448, 1086, 85, 397, 1363, 716);
                case DesignUiAsset.MoneyHud: return SourceRect(texture, 2048, 768, 111, 192, 1936, 566);
                case DesignUiAsset.DiamondHud: return SourceRect(texture, 2048, 768, 132, 223, 1916, 543);
                case DesignUiAsset.Gingham: return SourceRect(texture, 2048, 768, 75, 322, 1972, 654);
                case DesignUiAsset.Needle: return SourceRect(texture, 1774, 887, 99, 93, 1712, 837);
                case DesignUiAsset.RotationArrows: return SourceRect(texture, 1983, 793, 340, 136, 1643, 652);
                case DesignUiAsset.FabricScraps: return SourceRect(texture, 1536, 1024, 190, 85, 1362, 956);
                default: return new Rect(0, 0, texture.width, texture.height);
            }
        }

        private static Rect SourceRect(Texture2D texture, int width, int height,
            int left, int top, int right, int bottom)
        {
            return texture.width == width && texture.height == height
                ? new Rect(left, height - bottom, right - left, bottom - top)
                : new Rect(0, 0, texture.width, texture.height);
        }

        public static Image Art(Transform parent, string name, DesignUiAsset id,
            float x, float y, float width, float height, bool fit = true)
        {
            if (Texture(id) == null) return null;
            var rect = ShopUi.Box(name, parent, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            TryApply(image, id, fit);
            return image;
        }

        // Call before constructing a new UI, never while an existing UI uses these sprites.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reload()
        {
            foreach (var sprite in sprites.Values)
            {
                if (sprite == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(sprite);
                else UnityEngine.Object.DestroyImmediate(sprite);
            }
            sprites.Clear();
            textures.Clear();
            loaded = false;
        }
    }
}
