using TMPro;
using UnityEngine;

namespace DollShop.View
{
    [CreateAssetMenu(menuName = "Doll Shop/Font Theme")]
    public sealed class FontTheme : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset body;
        [SerializeField] private TMP_FontAsset hand;

        public static FontTheme Current => Resources.Load<FontTheme>("Fonts/FontTheme");
        public TMP_FontAsset Body => body;
        public TMP_FontAsset Hand => hand;
        public TMP_FontAsset Get(FontRoleKind role) => role == FontRoleKind.Hand ? hand : body;
    }
}
