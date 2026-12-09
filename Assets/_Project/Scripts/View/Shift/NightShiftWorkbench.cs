using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private RepairWorkbenchPanel workbench;
        private Button workbenchButton;
        private AssetRegistry workbenchRegistry;
        private bool workbenchNeedsAutomaticOpen, submittingWorkbenchRepair;
        public RepairWorkbenchPanel Workbench => workbench;
        private bool Is3DWorkbenchOpen => workbench != null && workbench.IsOpen;

        private void BuildWorkbench()
        {
            workbenchRegistry = Resources.Load<AssetRegistry>("AssetRegistry");
            workbench = RepairWorkbenchPanel.Create(safe, RefreshInteractionAvailability);
            workbench.OnPauseRequested += TogglePause;
            workbench.OnRepairCompleted += CompleteWorkbenchRepair;
            workbenchButton = ui.Button("Open3DWorkbench", workshop.transform, "3D 작업대", .40f, .762f, .20f, .043f, OpenWorkbench);
        }

        private void OpenWorkbench()
        {
            if (!CanUseRoom || Session.Room != RoomId.WORKSHOP || Session.Current == null) return;
            workbenchNeedsAutomaticOpen = false;
            if (!workbench.Open(Session.Current.Template.variant, workbenchRegistry))
            {
                Notice("이 인형의 3D 모델을 불러올 수 없습니다. 모델 등록을 확인해 주세요.");
                return;
            }
            ConfigureWorkbenchRepair();
            if (Session.Phase == ShiftPhase.Repair && Session.CurrentRepairAction != RepairAction.Prepare)
                Notice("도구를 고르고 밝은 수선 지점부터 시작하세요. 작은 부위는 확대할 수 있습니다.");
            if (sanityOverlay != null) sanityOverlay.transform.SetAsLastSibling();
            RefreshInteractionAvailability();
            RefreshWorkbenchFeedback();
        }

        private void RefreshWorkbench()
        {
            if (workbench == null) return;
            bool available = Session.Current != null && Session.Room == RoomId.WORKSHOP && Session.Phase != ShiftPhase.Ended;
            if (!available) workbench.Close();
            workbenchButton.gameObject.SetActive(available);
            workbenchButton.interactable = available && CanUseRoom;
            workbenchButton.GetComponentInChildren<TextMeshProUGUI>().text =
                Session.Phase == ShiftPhase.Repair && Session.CurrentRepairAction != RepairAction.Prepare
                    ? "3D 수선 이어하기" : "3D 작업대";
            workbench.SetInputEnabled(CanUseShop && Is3DWorkbenchOpen);
        }

        private void ConfigureWorkbenchRepair()
        {
            if (workbench == null || Session.Current == null) return;
            if (Session.Phase == ShiftPhase.Repair && Session.CurrentRepairAction != RepairAction.Prepare)
                workbench.BeginRepair(Session.Current.Id, Session.RepairStep, Session.CurrentRepairAction);
            else workbench.EndRepair();
        }

        private void CompleteWorkbenchRepair(int orderId, int stepIndex, RepairInput input)
        {
            // The surface callback carries the task that produced it. Never let a late
            // pointer release or duplicate callback submit the next task's result.
            if (submittingWorkbenchRepair || input.Aborted || !CanUseShop || !Is3DWorkbenchOpen ||
                Session.Room != RoomId.WORKSHOP || Session.Phase != ShiftPhase.Repair ||
                Session.Current?.Id != orderId || Session.RepairStep != stepIndex ||
                Session.CurrentRepairAction == RepairAction.Prepare) return;

            submittingWorkbenchRepair = true;
            try
            {
                if (Session.CompleteRepairStep(orderId, stepIndex, input.Accuracy))
                {
                    AudioService.Instance?.PlaySfx("success");
                    Haptics.Medium();
                }
                else
                {
                    workbench.RetryRepair();
                    AudioService.Instance?.PlaySfx("error");
                }
            }
            finally { submittingWorkbenchRepair = false; }
        }

        private void UnbindWorkbench()
        {
            if (workbench == null) return;
            workbench.OnPauseRequested -= TogglePause;
            workbench.OnRepairCompleted -= CompleteWorkbenchRepair;
        }

        private void CloseWorkbench() => workbench?.Close();

        private void RefreshWorkbenchFeedback()
        {
            if (Is3DWorkbenchOpen)
                workbench.SetFeedback(clock.text, string.IsNullOrEmpty(warningText.text) ? toast.text : warningText.text);
        }
    }
}
