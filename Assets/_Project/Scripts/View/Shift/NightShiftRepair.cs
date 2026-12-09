using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private ButtonMinigame buttonRepair;
        private CutMinigame cutRepair;
        private TextMeshProUGUI repairHeader, repairInstruction, repairReadout;
        private Image repairFill;
        private Button[] repairTools;
        private RepairAction selectedRepairTool;
        private int repairStep=-1;
        private float repairProgress, repairAccuracy=100;

        private void BuildRepairBench(Transform parent)
        {
            seamPanel=ui.Panel("RepairBench",parent,.318f,.167f,.374f,.59f,new Color(.75f,.71f,.52f),true).gameObject;
            var rim=ui.Panel("RepairInnerRim",seamPanel.transform,.015f,.022f,.97f,.954f,ShopUi.Ink,true);
            var head=ui.Panel("RepairPlate",rim.transform,.014f,.876f,.972f,.108f,ShopUi.Paper,true);
            repairHeader=ui.Label("RepairTitle",head.transform,"",.035f,0,.93f,1,23);
            var surface=ui.Panel("RepairSurface",rim.transform,.025f,.24f,.95f,.615f,new Color(.52f,.56f,.43f),true);
            var seamRect=ShopUi.Box("SeamInput",surface.transform,.025f,.04f,.95f,.92f);
            seam=seamRect.gameObject.AddComponent<SeamMinigame>();
            var buttonRect=ShopUi.Box("ButtonInput",surface.transform,.025f,.025f,.95f,.95f);
            buttonRepair=buttonRect.gameObject.AddComponent<ButtonMinigame>();
            var cutRect=ShopUi.Box("CutInput",surface.transform,.025f,.025f,.95f,.95f);
            cutRepair=cutRect.gameObject.AddComponent<CutMinigame>();
            repairInstruction=ui.Label("RepairInstructions",surface.transform,"",.03f,.02f,.94f,.13f,16,ShopUi.Paper,TextAnchor.LowerCenter);
            var track=ui.Panel("RepairProgressTrack",rim.transform,.028f,.171f,.944f,.038f,new Color(.055f,.075f,.06f),true);
            repairFill=ui.Panel("RepairProgressFill",track.transform,.006f,.15f,0,.7f,ShopUi.Sage);
            progress=ui.Label("RepairProgress",rim.transform,"",.032f,.105f,.93f,.06f,17,ShopUi.Paper);
            repairReadout=ui.Label("RepairReadout",surface.transform,"",.04f,.86f,.9f,.11f,16,ShopUi.Paper);
            repairTools=new Button[3];
            string[] labels={"바늘 / SEAM","단추 / BUTTON","가위 / CUT"};
            for(int i=0;i<3;i++)
            {
                var action=(RepairAction)(i+1);
                repairTools[i]=ui.Button("RepairTool"+action,rim.transform,labels[i],.025f+i*.324f,.023f,.303f,.067f,()=>SelectRepairTool(action));
                repairTools[i].GetComponentInChildren<TextMeshProUGUI>().fontSize=16;
            }
            // Retain these inactive controls for the existing art bindings only.
            // Shop_Main repair results are submitted exclusively by the 3D surface.
            seam.gameObject.SetActive(false); buttonRepair.gameObject.SetActive(false); cutRepair.gameObject.SetActive(false);
            seamPanel.SetActive(false);
        }
        private MinigameBase RepairGame(RepairAction action)
            => action==RepairAction.Button ? buttonRepair : action==RepairAction.Cut ? cutRepair : seam;
        private void SelectRepairTool(RepairAction action)
        {
            if(!CanUseRoom) return;
            selectedRepairTool=action; Haptics.Light(); RefreshRepair();
        }
        private void RefreshRepair()
        {
            var order=Session.Current;
            bool working=order!=null && Session.Phase==ShiftPhase.Repair;
            bool interactive=working && Session.CurrentRepairAction!=RepairAction.Prepare;
            prepare.gameObject.SetActive(working && !interactive);
            if(working && !interactive) prepare.GetComponentInChildren<TextMeshProUGUI>().text=order.Template.steps[Session.RepairStep]+"  →";
            seamPanel.SetActive(false);
            if(!interactive)
            {
                bool finishedTask=repairOrder>=0;
                StopRepairGames(); repairOrder=-1; repairStep=-1;
                workbenchNeedsAutomaticOpen=false;
                workbench?.EndRepair();
                if(finishedTask) CloseWorkbench();
                return;
            }
            var action=Session.CurrentRepairAction;
            if(repairOrder!=order.Id || repairStep!=Session.RepairStep)
            {
                StopRepairGames(); repairOrder=order.Id; repairStep=Session.RepairStep;
                selectedRepairTool=action; repairProgress=0; repairAccuracy=100;
                workbenchNeedsAutomaticOpen=true;
            }
            if(Is3DWorkbenchOpen)
            {
                ConfigureWorkbenchRepair();
                workbenchNeedsAutomaticOpen=false;
            }
            else if(workbenchNeedsAutomaticOpen && CanUseRoom && Session.Room==RoomId.WORKSHOP)
                OpenWorkbench();
        }
        private void RefreshInteractionAvailability()
        {
            if(Session==null) return;
            RefreshWorkbench();
            if(seam!=null) seam.enabled=false;
            if(buttonRepair!=null) buttonRepair.enabled=false;
            if(cutRepair!=null) cutRepair.enabled=false;
            if(inspector!=null) inspector.SetInputEnabled(CanUseShop && inspect.activeSelf && !storybook.activeSelf && !cctv.activeSelf);
            if(roomFade!=null) roomFade.interactable=CanUseRoom;
        }
        private void ShowRepairProgress(float value,float accuracy)
        { repairProgress=value; repairAccuracy=accuracy; UpdateRepairReadout(); }
        private void UpdateRepairReadout()
        {
            if(repairFill==null || Session.Current==null || Session.Phase!=ShiftPhase.Repair) return;
            ((RectTransform)repairFill.transform).anchorMax=new Vector2(.006f+.988f*Mathf.Clamp01(repairProgress),.85f);
            progress.text=$"작업 진행  {repairProgress:P0}                        정확도  {repairAccuracy:0}%";
            var action=Session.CurrentRepairAction;
            bool correct=selectedRepairTool==action;
            repairInstruction.text=!correct ? "이번 작업에 맞는 도구를 선택하세요" :
                action==RepairAction.Button ? buttonRepair.Instruction : action==RepairAction.Cut ? cutRepair.Instruction : "빨간 시작점부터 점선을 따라 꿰매세요";
            repairReadout.text=action==RepairAction.Button ? $"고정된 눈   {buttonRepair.Attached} / 2     ·     HOLD 1.2s" :
                action==RepairAction.Cut ? $"가위 속도   {cutRepair.Speed:0}     /     적정 400–900" : "새 실로 벌어진 솔기를 닫아 주세요";
            repairFill.color=repairAccuracy>=60?ShopUi.Sage:ShopUi.Rose;
        }
        private void StopRepairGames()
        { seam?.Abort(); buttonRepair?.Abort(); cutRepair?.Abort(); }
        private void UnbindRepairGames()
        {
            StopRepairGames();
        }
    }
}
