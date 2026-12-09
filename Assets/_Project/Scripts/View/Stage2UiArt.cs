using System;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class Stage2UiArt : ScriptableObject
    {
        [Serializable]
        public sealed class ButtonStates
        {
            [SerializeField] private Sprite normal, hover, pressed;

            public void Apply(Button button)
            {
                if (button == null || button.image == null || normal == null) return;
                var image = button.image;
                image.overrideSprite = null;
                image.sprite = normal;
                image.color = Color.white;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = Mathf.Max(1f, normal.rect.width / 460f);
                if (image.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = hover,
                    selectedSprite = hover,
                    pressedSprite = pressed
                };
                button.transition = Selectable.Transition.SpriteSwap;
            }
        }

        [SerializeField] private Sprite dayCard, dayResult, retryFaint, retryTimeout;
        [SerializeField] private Sprite hudClock, hudDate, hudSanity, hudMoney, dialog;
        [SerializeField] private ButtonStates title, choice;

        public static Stage2UiArt Current => Resources.Load<Stage2UiArt>("UI/Stage2UiArt");
        public Sprite DayCard => dayCard;
        public Sprite DayResult => dayResult;
        public Sprite Retry(bool fainted) => fainted ? retryFaint : retryTimeout;
        public Sprite HudClock => hudClock;
        public Sprite HudDate => hudDate;
        public Sprite HudSanity => hudSanity;
        public Sprite HudMoney => hudMoney;
        public Sprite Dialog => dialog;
        public ButtonStates Title => title;
        public ButtonStates Choice => choice;

        public static void ApplyPanel(Image image, Sprite sprite, bool preserveAspect = false)
        {
            if (sprite == null) return;
            image.overrideSprite = null;
            image.sprite = sprite;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            if (image.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
        }
    }
}
