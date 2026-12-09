using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public enum RepairTool
    {
        None,
        Needle,
        Button,
        Scissors
    }

    /// <summary>
    /// Tool selection for the repair workbench. The owner reserves a sidebar for this
    /// component; all drawer artwork and hit areas stay inside that sidebar.
    /// Selecting a tool does not apply a repair or change Core state.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class RepairToolboxUI : MonoBehaviour
    {
        private const float AnimationSeconds = .24f;
        private static readonly Color SelectedColor = new Color(.80f, .87f, .67f);
        private readonly Button[] toolButtons = new Button[3];
        private readonly TextMeshProUGUI[] selectionMarks = new TextMeshProUGUI[3];
        private Button toggleButton;
        private TextMeshProUGUI toggleCaption;
        private TextMeshProUGUI selectionCaption;
        private RectTransform drawer;
        private RectTransform lid;
        private CanvasGroup drawerGroup;
        private bool initialized;
        private bool inputEnabled = true;
        private bool repairDragActive;
        private float openAmount;

        public bool IsOpen { get; private set; }
        public RepairTool SelectedTool { get; private set; } = RepairTool.None;
        public event Action<RepairTool> OnToolSelected;

        private bool CanUseInput => initialized && isActiveAndEnabled && inputEnabled && !repairDragActive;

        public void Initialize(ShopUi ui)
        {
            if (initialized) return;
            if (ui == null) throw new ArgumentNullException(nameof(ui));

            // This region is supplied by the landscape 1600 x 900 workbench layout.
            // Clip the sliding drawer so it never passes over the 3D work area.
            var viewport = ShopUi.Box("ToolboxDrawerViewport", transform, .04f, .02f, .92f, .76f);
            viewport.gameObject.AddComponent<RectMask2D>();
            drawer = ShopUi.Rect("ToolboxDrawer", viewport, Vector2.zero, Vector2.one);
            drawerGroup = drawer.gameObject.AddComponent<CanvasGroup>();
            ui.Panel("ToolboxInterior", drawer, .015f, .015f, .97f, .97f, ShopUi.Wood, true);

            toolButtons[0] = MakeTool(ui, "ToolboxNeedle", "바늘 · 실", .665f, SelectNeedle);
            toolButtons[1] = MakeTool(ui, "ToolboxButton", "단추", .352f, SelectButton);
            toolButtons[2] = MakeTool(ui, "ToolboxScissors", "가위", .04f, SelectScissors);
            AddArtOrText(ui, toolButtons[0].transform, "NeedleIcon", DesignUiAsset.Needle,
                "바늘", .06f, .28f, .24f, .55f);
            AddArtOrText(ui, toolButtons[0].transform, "ThreadIcon", DesignUiAsset.Thread,
                "실", .24f, .25f, .19f, .46f);
            AddArtOrText(ui, toolButtons[1].transform, "ButtonIcon", DesignUiAsset.Buttons,
                "단추", .06f, .22f, .34f, .62f);
            AddArtOrText(ui, toolButtons[2].transform, "ScissorsIcon", DesignUiAsset.Scissors,
                "가위", .06f, .22f, .34f, .62f);

            for (int i = 0; i < toolButtons.Length; i++)
                selectionMarks[i] = ui.Label("SelectedMark", toolButtons[i].transform, "",
                    .43f, .035f, .52f, .22f, 15, ShopUi.Ink, TextAnchor.MiddleCenter);

            selectionCaption = ui.Label("ToolboxSelection", transform, "선택 없음",
                .04f, .795f, .92f, .065f, 18, ShopUi.Paper, TextAnchor.MiddleCenter);
            toggleButton = ui.Button("ToolboxToggle", transform, "도구상자 열기",
                .08f, .875f, .84f, .105f, ToggleFromButton, ShopUi.Paper);
            toggleCaption = toggleButton.GetComponentInChildren<TextMeshProUGUI>();
            var captionRect = toggleCaption.rectTransform;
            captionRect.anchorMin = new Vector2(.28f, .04f);
            captionRect.anchorMax = new Vector2(.96f, .96f);
            toggleCaption.fontSize = 18;

            // A compact box icon has a hinged 2D lid. It rotates within the handle,
            // independently from the sliding drawer and the doll's 3D pivot.
            ui.Panel("ToolboxHandleIcon", toggleButton.transform,
                .065f, .24f, .18f, .37f, ShopUi.Wood, true);
            lid = ui.Panel("ToolboxLid", toggleButton.transform,
                .065f, .60f, .18f, .09f, ShopUi.Rose, true).rectTransform;
            lid.pivot = Vector2.zero;

            initialized = true;
            ResetState();
        }

        private Button MakeTool(ShopUi ui, string name, string caption, float y,
            UnityEngine.Events.UnityAction onClick)
        {
            var button = ui.Button(name, drawer, caption, .065f, y, .87f, .285f, onClick);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.rectTransform.anchorMin = new Vector2(.43f, .27f);
            label.rectTransform.anchorMax = new Vector2(.95f, .88f);
            label.fontSize = 20;
            return button;
        }

        private static void AddArtOrText(ShopUi ui, Transform parent, string name,
            DesignUiAsset asset, string fallback, float x, float y, float width, float height)
        {
            if (DesignUiAssets.Art(parent, name, asset, x, y, width, height) == null)
                ui.Label(name, parent, fallback, x, y, width, height,
                    17, ShopUi.Ink, TextAnchor.MiddleCenter);
        }

        public void Toggle()
        {
            if (!CanUseInput) return;
            IsOpen = !IsOpen;
            toggleCaption.text = IsOpen ? "도구상자 닫기" : "도구상자 열기";
            RefreshInteractable();
        }

        public void SelectTool(RepairTool tool)
        {
            if (!CanUseInput || tool < RepairTool.None || tool > RepairTool.Scissors || SelectedTool == tool)
                return;
            SelectedTool = tool;
            RefreshSelection();
            OnToolSelected?.Invoke(tool);
        }

        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            RefreshInteractable();
        }

        public void SetRepairDragActive(bool value)
        {
            repairDragActive = value;
            RefreshInteractable();
        }

        /// <summary>Resets a session silently. The owner's input lock is preserved.</summary>
        public void ResetState()
        {
            IsOpen = false;
            SelectedTool = RepairTool.None;
            repairDragActive = false;
            openAmount = 0;
            if (!initialized) return;
            toggleCaption.text = "도구상자 열기";
            RefreshSelection();
            ApplyAnimation();
            RefreshInteractable();
        }

        private void Update()
        {
            if (!initialized) return;
            float target = IsOpen ? 1 : 0;
            if (openAmount == target) return;
            openAmount = Mathf.MoveTowards(openAmount, target, Time.unscaledDeltaTime / AnimationSeconds);
            ApplyAnimation();
            if (openAmount == target) RefreshInteractable();
        }

        private void ApplyAnimation()
        {
            float eased = Mathf.SmoothStep(0, 1, openAmount);
            float slide = (1 - eased) * 1.05f;
            drawer.anchorMin = new Vector2(slide, 0);
            drawer.anchorMax = new Vector2(1 + slide, 1);
            drawer.offsetMin = drawer.offsetMax = Vector2.zero;
            drawerGroup.alpha = eased;
            lid.localRotation = Quaternion.Euler(0, 0, 32 * eased);
        }

        private void RefreshInteractable()
        {
            if (!initialized) return;
            bool enabled = CanUseInput;
            toggleButton.interactable = enabled;
            bool canSelect = enabled && IsOpen && openAmount == 1;
            drawerGroup.interactable = canSelect;
            drawerGroup.blocksRaycasts = canSelect;
            for (int i = 0; i < toolButtons.Length; i++)
                toolButtons[i].interactable = canSelect;
        }

        private void RefreshSelection()
        {
            for (int i = 0; i < toolButtons.Length; i++)
            {
                bool selected = SelectedTool == (RepairTool)(i + 1);
                toolButtons[i].targetGraphic.color = selected ? SelectedColor : ShopUi.Paper;
                selectionMarks[i].text = selected ? "선택됨" : "";
            }
            switch (SelectedTool)
            {
                case RepairTool.Needle: selectionCaption.text = "선택: 바늘 · 실"; break;
                case RepairTool.Button: selectionCaption.text = "선택: 단추"; break;
                case RepairTool.Scissors: selectionCaption.text = "선택: 가위"; break;
                default: selectionCaption.text = "선택 없음"; break;
            }
        }

        private void ToggleFromButton()
        {
            if (!CanUseInput) return;
            Toggle();
            Haptics.Light();
        }

        private void SelectNeedle() => SelectFromButton(RepairTool.Needle);
        private void SelectButton() => SelectFromButton(RepairTool.Button);
        private void SelectScissors() => SelectFromButton(RepairTool.Scissors);

        private void SelectFromButton(RepairTool tool)
        {
            if (!CanUseInput || !IsOpen || openAmount != 1) return;
            SelectTool(tool);
            Haptics.Light();
        }

        private void OnEnable() => RefreshInteractable();

        private void OnDisable()
        {
            // A hidden panel cannot retain a gesture lock or a half-open animation.
            repairDragActive = false;
            if (!initialized) return;
            openAmount = IsOpen ? 1 : 0;
            ApplyAnimation();
            RefreshInteractable();
        }
    }
}
