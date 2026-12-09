using TMPro;
using UnityEngine;

namespace DollShop.View
{
    public enum FontRoleKind { Body, Hand }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class FontRole : MonoBehaviour
    {
        [SerializeField] private FontRoleKind role;

        public FontRoleKind Role => role;

        public static void Assign(TMP_Text label, FontRoleKind role)
        {
            var binding = label.GetComponent<FontRole>() ?? label.gameObject.AddComponent<FontRole>();
            binding.role = role;
            binding.Apply(label);
        }

        private void OnEnable() => Apply(GetComponent<TMP_Text>());

        private void Apply(TMP_Text label)
        {
            var theme = FontTheme.Current;
            if (theme == null || label == null) return;
            var font = theme.Get(role);
            if (font != null && label.font != font)
                label.font = font;
        }
    }
}
