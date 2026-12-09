using TMPro;
using System;
using System.Collections.Generic;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>Owns the 3D repair view; the shop submits results to the existing Core session.</summary>
    public sealed class RepairWorkbenchPanel : MonoBehaviour
    {
        private DollInspector3D viewer;
        private RepairToolboxUI toolbox;
        private CanvasGroup controls;
        private CanvasGroup zoomControls;
        private Button closeButton, pauseButton;
        private TextMeshProUGUI clockLabel, feedbackLabel;
        private TextMeshProUGUI taskLabel, instructionLabel, progressLabel;
        private Image progressFill;
        private SurfaceRepairInteraction surface;
        private SurfaceRepairInteraction.State suspendedState;
        private int repairOrder = -1, repairStep = -1;
        private RepairAction repairAction;
        private bool resultSent;
        private bool restoreVisualHistory;
        private readonly SortedDictionary<int, string> completedSurfaces = new SortedDictionary<int, string>();
        private Action onClosed;
        private bool inputEnabled = true, repairDragActive;

        public bool IsOpen => gameObject.activeInHierarchy && viewer != null && viewer.IsOpen;
        public RepairTool SelectedTool => toolbox != null ? toolbox.SelectedTool : RepairTool.None;
        public RepairToolboxUI Toolbox => toolbox;
        public DollInspector3D Viewer => viewer;
        public SurfaceRepairInteraction Surface => surface;
        public bool InputEnabled => inputEnabled && IsOpen;
        public event Action OnPauseRequested;
        public event Action<int, int, RepairInput> OnRepairCompleted;
        public bool CanBeginRepairDrag => IsOpen && inputEnabled && !repairDragActive && !viewer.Rotation.IsRotating;

        public static RepairWorkbenchPanel Create(Transform parent, Action closed)
        {
            var rect = ShopUi.Box("RepairWorkbench3D", parent, 0, 0, 1, 1);
            var panel = rect.gameObject.AddComponent<RepairWorkbenchPanel>();
            panel.Initialize(closed);
            return panel;
        }

        public void Initialize(Action closed)
        {
            if (viewer != null) return;
            onClosed = closed;
            var ui = new ShopUi();
            var backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color(.24f, .19f, .16f, 1);
            backdrop.raycastTarget = true;
            taskLabel = ui.Label("WorkbenchHeading", transform, "인형 수선 작업대", .035f, .90f, .23f, .07f, 29, ShopUi.Paper);
            clockLabel = ui.Label("WorkbenchClock", transform, "", .28f, .90f, .13f, .07f, 20, ShopUi.Paper);
            feedbackLabel = ui.Label("WorkbenchFeedback", transform, "", .43f, .885f, .28f, .10f, 18, ShopUi.Paper);
            feedbackLabel.enableAutoSizing = true;
            feedbackLabel.fontSizeMin = 14;
            feedbackLabel.fontSizeMax = 18;
            instructionLabel = ui.Label("WorkbenchSubtitle", transform, "의뢰를 접수하고 준비하면 인형 표면을 직접 수선할 수 있습니다.", .035f, .85f, .94f, .045f, 18, ShopUi.Paper);
            closeButton = ui.Button("Close3DWorkbench", transform, "수선실로  ×", .81f, .9f, .16f, .07f, () => {
                if (inputEnabled && !repairDragActive) Close();
            });
            pauseButton = ui.Button("Pause3DWorkbench", transform, "Ⅱ", .73f, .90f, .05f, .07f, () => {
                if (inputEnabled && IsOpen) OnPauseRequested?.Invoke();
            });

            var frame = ui.Panel("WorkbenchFrame", transform, .03f, .255f, .745f, .58f, ShopUi.Wood, true);
            var render = ShopUi.Box("WorkbenchDollRender", frame.transform, .012f, .016f, .976f, .968f);
            var raw = render.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = true;
            viewer = render.gameObject.AddComponent<DollInspector3D>();
            viewer.Configure(raw);
            surface = render.gameObject.AddComponent<SurfaceRepairInteraction>();
            surface.Initialize(viewer, this);
            surface.OnCompleted += CompleteRepair;
            surface.OnProgress += ShowProgress;
            surface.OnFeedback += ShowInstruction;

            var sidebar = ShopUi.Box("WorkbenchToolbox", transform, .80f, .26f, .17f, .59f);
            toolbox = sidebar.gameObject.AddComponent<RepairToolboxUI>();
            toolbox.Initialize(ui);

            var navigation = ShopUi.Box("WorkbenchNavigation", transform, .03f, .08f, .745f, .15f);
            controls = navigation.gameObject.AddComponent<CanvasGroup>();
            ui.Label("RotationHint", navigation, "인형 표면을 누르고 끌어 수선하세요\n방향 버튼으로 돌려 확인할 수 있어요", 0, .45f, .39f, .53f, 18, ShopUi.Paper);
            ui.Button("WorkbenchDetail", navigation, "수선 부위 확대 / 전체보기", .0f, .015f, .37f, .37f, ToggleDetail);
            // Screen-relative axes: left/right yaw, up/down pitch. Camera and desk stay fixed.
            ui.Button("WorkbenchLeft", navigation, "◀", .43f, .13f, .075f, .47f, () => Rotate(Vector2Int.left));
            ui.Button("WorkbenchRight", navigation, "▶", .60f, .13f, .075f, .47f, () => Rotate(Vector2Int.right));
            ui.Button("WorkbenchUp", navigation, "▲", .515f, .52f, .075f, .47f, () => Rotate(Vector2Int.up));
            ui.Button("WorkbenchDown", navigation, "▼", .515f, .01f, .075f, .47f, () => Rotate(Vector2Int.down));
            ui.Button("WorkbenchFront", navigation, "정면 복귀", .73f, .20f, .24f, .60f, ResetPose);
            var zoom = ShopUi.Box("WorkbenchZoom", transform, .80f, .09f, .17f, .15f);
            zoomControls = zoom.gameObject.AddComponent<CanvasGroup>();
            ui.Label("ZoomHint", zoom, "인형 크기", 0, .65f, 1, .30f, 18, ShopUi.Paper, TextAnchor.MiddleCenter);
            ui.Button("WorkbenchZoomOut", zoom, "−", .05f, .05f, .40f, .48f, () => Zoom(.9f));
            ui.Button("WorkbenchZoomIn", zoom, "+", .55f, .05f, .40f, .48f, () => Zoom(1f / .9f));
            var progressTrack = ui.Panel("SurfaceProgressTrack", transform, .04f, .237f, .725f, .009f, ShopUi.Ink);
            progressFill = ui.Panel("SurfaceProgressFill", progressTrack.transform, 0, 0, 0, 1, ShopUi.Sage);
            progressLabel = ui.Label("WorkbenchAvailability", transform,
                "바늘 · 실 → 바느질     /     단추 → 눌러 고정     /     가위 → 실밥 자르기",
                .035f, .015f, .93f, .044f, 18, ShopUi.Paper, TextAnchor.MiddleCenter);
            gameObject.SetActive(false);
        }

        public bool Open(string variant, AssetRegistry registry = null)
        {
            if (viewer == null) Initialize(null);
            if (IsOpen) return true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            if (!viewer.OpenWorkbenchVariant(variant, registry))
            {
                gameObject.SetActive(false);
                return false;
            }
            inputEnabled = true;
            repairDragActive = false;
            toolbox.ResetState();
            ApplyInputState();
            restoreVisualHistory = true;
            if (repairOrder >= 0) StartSurface();
            surface.SetInputEnabled(inputEnabled);
            return true;
        }

        public void BeginRepair(int orderId, int stepIndex, RepairAction action)
        {
            if (repairOrder == orderId && repairStep == stepIndex && repairAction == action) return;
            if (repairOrder != orderId)
            {
                surface?.Cancel();
                completedSurfaces.Clear();
            }
            repairOrder = orderId;
            repairStep = stepIndex;
            repairAction = action;
            suspendedState = null;
            resultSent = false;
            if (IsOpen) StartSurface();
        }

        public void RetryRepair()
        {
            completedSurfaces.Remove(repairStep);
            surface?.Cancel();
            restoreVisualHistory = true;
            suspendedState = null;
            resultSent = false;
            if (IsOpen && repairOrder >= 0) StartSurface();
        }

        public void EndRepair()
        {
            surface?.Cancel();
            suspendedState = null;
            completedSurfaces.Clear();
            repairOrder = repairStep = -1;
            resultSent = false;
            if (taskLabel != null) taskLabel.text = "인형 수선 작업대";
            ShowInstruction("의뢰를 접수하고 준비하면 인형 표면을 직접 수선할 수 있습니다.");
            ShowProgress(0, 100);
        }

        private void StartSurface()
        {
            string actionName = repairAction == RepairAction.Seam ? "바느질" :
                repairAction == RepairAction.Button ? "단추 고정" : "실밥 정리";
            taskLabel.text = "수선 · " + actionName;
            if (restoreVisualHistory)
            {
                foreach (string finishedStep in completedSurfaces.Values) surface.ShowCompletedStep(finishedStep);
                restoreVisualHistory = false;
            }
            if (!surface.Begin(repairAction.ToString().ToUpperInvariant()))
            {
                ShowInstruction("인형의 수선 표면을 준비하지 못했습니다. 작업대를 다시 열어 주세요.");
                return;
            }
            if (suspendedState != null) surface.RestoreState(suspendedState);
            surface.SetInputEnabled(inputEnabled);
            if (viewer.IsWorkbenchDetail) FocusCurrentTarget();
            ShowInstruction(surface.Instruction);
            ShowProgress(surface.Progress, surface.Accuracy);
            if (!toolbox.IsOpen) toolbox.Toggle();
        }

        private void CompleteRepair(RepairInput input)
        {
            if (resultSent || repairOrder < 0 || input.Aborted) return;
            resultSent = true;
            completedSurfaces[repairStep] = repairAction.ToString().ToUpperInvariant();
            // Core emits OnChanged synchronously. Capture the key before it starts the next step.
            int order = repairOrder, step = repairStep;
            OnRepairCompleted?.Invoke(order, step, input);
        }

        private void ShowInstruction(string message)
        {
            if (instructionLabel != null) instructionLabel.text = message;
        }

        private void ShowProgress(float value, float accuracy)
        {
            if (progressFill != null) progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
            if (progressLabel == null) return;
            progressLabel.text = repairOrder < 0 ? "바늘 · 실 → 바느질     /     단추 → 눌러 고정     /     가위 → 실밥 자르기" :
                $"수선 진행  {value:P0}     ·     정확도  {accuracy:0}%     ·     도구를 고르고 빛나는 수선 지점부터 시작하세요";
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            SuspendSurface();
            repairDragActive = false;
            viewer?.Close();
            gameObject.SetActive(false);
            onClosed?.Invoke();
        }

        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            if (!value) repairDragActive = false;
            surface?.SetInputEnabled(value);
            ApplyInputState();
        }

        public void SetFeedback(string clock, string message)
        {
            if (clockLabel != null && clockLabel.text != clock) clockLabel.text = clock;
            if (feedbackLabel != null && feedbackLabel.text != message) feedbackLabel.text = message;
        }

        // A surface gesture owns tool selection and rotation until the pointer is released.
        public void SetRepairDragActive(bool value)
        {
            if (value && !CanBeginRepairDrag) return;
            repairDragActive = value;
            ApplyInputState();
        }

        private void ApplyInputState()
        {
            bool usable = inputEnabled && !repairDragActive;
            if (controls != null) controls.interactable = usable;
            if (zoomControls != null) zoomControls.interactable = usable;
            if (closeButton != null) closeButton.interactable = usable;
            if (pauseButton != null) pauseButton.interactable = inputEnabled;
            viewer?.SetInputEnabled(inputEnabled);
            if (viewer != null && viewer.Rotation != null) viewer.Rotation.SetLocked(!usable);
            if (toolbox != null)
            {
                toolbox.SetInputEnabled(inputEnabled);
                toolbox.SetRepairDragActive(repairDragActive);
            }
        }

        private void Rotate(Vector2Int direction)
        {
            if (!inputEnabled || repairDragActive || !IsOpen) return;
            if (viewer.TryRotateStep(direction)) Haptics.Light();
        }

        private void ResetPose()
        {
            if (!inputEnabled || repairDragActive || !IsOpen) return;
            viewer.ResetWorkbenchPose();
            Haptics.Light();
        }

        private void Zoom(float ratio)
        {
            if (!inputEnabled || repairDragActive || !IsOpen) return;
            viewer.Zoom(ratio);
        }

        private void ToggleDetail()
        {
            if (!CanBeginRepairDrag) return;
            if (viewer.IsWorkbenchDetail) viewer.SetWorkbenchDetail(false, Vector3.zero);
            else FocusCurrentTarget();
        }

        private void FocusCurrentTarget()
        {
            if (surface == null || !surface.HasActiveTask || surface.TargetCount == 0) return;
            viewer.SetWorkbenchDetail(true, surface.GetTargetWorldPoint(Mathf.Min(surface.CompletedTargets, surface.TargetCount - 1)));
        }

        private void OnDisable()
        {
            SuspendSurface();
            repairDragActive = false;
            viewer?.Close();
        }

        private void SuspendSurface()
        {
            if (surface == null || !surface.HasActiveTask) return;
            suspendedState = surface.CaptureState();
            surface.Cancel();
        }
    }
}
