using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class TitleScreenView : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button manualButton;
        [SerializeField] private TextMeshProUGUI saveStatus;

        public Button ContinueButton => continueButton;
        public TextMeshProUGUI SaveStatus => saveStatus;

        public void Bind(GameFlowController flow)
        {
            var art = Stage2UiArt.Current;
            foreach (var button in new[] { continueButton, newGameButton, settingsButton, manualButton })
            {
                art?.Title.Apply(button);
                button.onClick.AddListener(() => AudioService.Instance?.PlaySfx("tap"));
            }

            continueButton.onClick.AddListener(flow.ContinueGame);
            newGameButton.onClick.AddListener(flow.RequestNewGame);
            settingsButton.onClick.AddListener(flow.OpenSettings);
            manualButton.onClick.AddListener(() => flow.LoadScreen(SceneFlow.Screen.Tutorial));
        }
    }
}
