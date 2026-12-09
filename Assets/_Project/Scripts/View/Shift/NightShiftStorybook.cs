using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private GameObject storybook, storyPage, rulesPage, unlistedBox, cluePage;
        private Text storyTitle, storyText, letterText, journalNumber, journalSteps;
        private DollPortrait orderPortrait, journalPortrait;
        private DollPortrait[] deskDolls;
        private DollPortrait[] deskShelfDolls;
        private GameObject spareButton;
        private Button journalAccept;

        private void DecoratePaper(Transform paper)
        {
            var ink=ShopUi.Box("PaperGrain",paper,0,0,1,1).gameObject.AddComponent<StorybookInk>();
            ink.Kind=StorybookInk.Drawing.Paper;
        }
        private void Tape(Transform parent,float x,float y,float angle)
        {
            var tape=ui.Panel("WashiTape",parent,x,y,.18f,.045f,new Color(.70f,.73f,.47f,.68f));
            tape.transform.localRotation=Quaternion.Euler(0,0,angle);
            for(int i=0;i<7;i++) ui.Panel("TapeStripe",tape.transform,i*.15f,0,.015f,1,new Color(1,.98f,.78f,.25f));
        }
        private void BuildStorybook()
        {
            storybook=ui.Panel("StorybookVeil",safe,0,0,1,1,new Color(.25f,.18f,.13f,.40f)).gameObject;
            storybook.GetComponent<Image>().raycastTarget=true;
            var cover=ui.Panel("StorybookCover",storybook.transform,.115f,.105f,.77f,.75f,ShopUi.Wood,true);
            ui.Panel("PageEdges",cover.transform,.01f,.005f,.98f,.98f,new Color(.84f,.70f,.51f),true);
            var left=ui.Panel("LeftPage",cover.transform,.022f,.027f,.477f,.95f,ShopUi.Paper,true);
            var right=ui.Panel("RightPage",cover.transform,.501f,.027f,.477f,.95f,new Color(.99f,.91f,.76f),true);
            DecoratePaper(left.transform); DecoratePaper(right.transform);
            ui.Panel("SpineShadow",cover.transform,.492f,.03f,.015f,.94f,new Color(.48f,.31f,.18f,.20f));
            for(int i=0;i<6;i++) ui.Panel("BindingThread",cover.transform,.477f,.12f+i*.145f,.046f,.006f,ShopUi.Wood,true);
            ui.Label("JournalTitle",left.transform,"작은 친구들의 수선 노트",.075f,.89f,.86f,.065f,24);
            var photo=ui.Panel("PastedPhotograph",left.transform,.16f,.405f,.65f,.43f,new Color(1,.97f,.87f),true);
            photo.transform.localRotation=Quaternion.Euler(0,0,-4);
            ui.Panel("PhotoBacking",photo.transform,.055f,.14f,.89f,.79f,new Color(.88f,.79f,.63f));
            journalPortrait=ShopUi.Box("JournalDoll",photo.transform,.13f,.16f,.74f,.74f).gameObject.AddComponent<DollPortrait>();
            ui.Label("PhotoCaption",photo.transform,"처음 만난 날의 모습",.04f,.015f,.92f,.12f,15,ShopUi.Wood,TextAnchor.MiddleCenter);
            Tape(left.transform,.13f,.80f,24); Tape(left.transform,.66f,.42f,22);
            storyTitle=ui.Label("DollName",left.transform,"",.10f,.305f,.80f,.065f,25);
            storyText=ui.Label("DollStory",left.transform,"",.10f,.065f,.80f,.22f,20,ShopUi.Ink,TextAnchor.UpperLeft);
            storyPage=ShopUi.Box("LetterPage",right.transform,0,0,1,1).gameObject;
            ui.Label("LetterHeading",storyPage.transform,"수선사님께",.095f,.845f,.7f,.09f,32);
            journalNumber=ui.Label("RequestNumber",storyPage.transform,"",.10f,.775f,.80f,.055f,15,ShopUi.Wood);
            letterText=ui.Label("RequestLetter",storyPage.transform,"",.10f,.40f,.80f,.35f,22,ShopUi.Ink,TextAnchor.UpperLeft);
            journalSteps=ui.Label("JournalChecklist",storyPage.transform,"",.10f,.19f,.80f,.20f,18);
            unlistedBox=ui.Panel("UnlistedCheckbox",storyPage.transform,.104f,.171f,.025f,.023f,ShopUi.Paper,true).gameObject;
            journalAccept=ui.Button("JournalAccept",storyPage.transform,"마음을 담아 수선하기",.10f,.055f,.8f,.076f,()=>{CloseStorybook(); Accept();},ShopUi.Sage);
            rulesPage=ShopUi.Box("RulesPage",right.transform,0,0,1,1).gameObject;
            ui.Label("RulesHeading",rulesPage.transform,"수선사의 작은 약속",.1f,.81f,.8f,.12f,29);
            var rulesProse = ui.Label("RulesProse",rulesPage.transform,
                "편지에 붙은 사진을 먼저 살펴보세요. 인형을 한 바퀴 돌려 보고, 처음 만난 모습과 같은지 비교해 주세요.\n\n바늘은 풀린 솔기를 따라 천천히, 단추는 제자리에 놓고 꾹 눌러 주세요. 천을 자를 때에는 손의 속도를 고르게 해 주세요.\n\n자리를 비웠다가 돌아오면 도구와 체크칸을 다시 세어 보세요. 익숙한 방도 작은 화면 속에서는 조금 달라 보일 수 있답니다.\n\n영업시간은 노트를 읽는 동안에도 흐릅니다. 수선한 친구는 진열실의 빈자리에 앉혀 주세요.",
                .1f,.12f,.8f,.65f,21,ShopUi.Ink,TextAnchor.UpperLeft);
            var specRules = DollShop.Core.Spec.GameSpecDatabase.Load()?.RulesText(DayNumber, "책 본문");
            if (!string.IsNullOrEmpty(specRules)) rulesProse.text = specRules;
            rulesPage.SetActive(false);
            cluePage=ShopUi.Box("CluePage",right.transform,0,0,1,1).gameObject;
            cluePage.AddComponent<NotebookPanel>().Initialize(ui); cluePage.SetActive(false);
            ui.Button("JournalCluesTab",storybook.transform,"단서",.884f,.45f,.049f,.085f,()=>{
                storyPage.SetActive(false); rulesPage.SetActive(false); cluePage.SetActive(true);
            },ShopUi.Wood);
            ui.Button("JournalLetterTab",storybook.transform,"편지",.884f,.66f,.049f,.085f,()=>SetJournalPage(false),ShopUi.Rose);
            ui.Button("JournalRulesTab",storybook.transform,"수칙",.884f,.555f,.049f,.085f,()=>SetJournalPage(true),ShopUi.Sage);
            ui.Button("CloseJournal",storybook.transform,"접어 두기 ×",.757f,.873f,.128f,.054f,CloseStorybook);
            ui.Button("PauseJournal",storybook.transform,"Ⅱ",.701f,.873f,.04f,.054f,()=>SetPause(true));
            storybook.SetActive(false);
        }
        private void SetJournalPage(bool rules) { cluePage.SetActive(false); storyPage.SetActive(!rules); rulesPage.SetActive(rules); }
        private void OpenStorybook()
        {
            if(!CanUseShop || Is3DWorkbenchOpen) return;
            CloseInspect(); CloseCctv(); RefreshStorybook(); SetJournalPage(false);
            storybook.SetActive(true); storybook.transform.SetAsLastSibling();
            RefreshInteractionAvailability();
        }
        private void CloseStorybook()
        {
            if(storybook==null || !storybook.activeSelf) return;
            storybook.SetActive(false); Session.Observe(ObservationTarget.Request);
            RefreshInteractionAvailability();
        }
        private void RefreshStorybook()
        {
            var order=Session.Current;
            storyTitle.text=order?.Template.name??"오늘의 이야기는 여기까지";
            storyText.text=order?.Template.story??"작은 친구들이 저마다의 집으로 돌아갈 시간을 기다립니다.";
            letterText.text=order?.Note??"도착한 편지를 모두 읽었습니다. 남은 시간에는 진열실의 친구들을 살펴 주세요.";
            journalNumber.text=order==null?"수선 기록을 덮으며":$"접수 {order.Id:00}  /  수선료 {order.Template.price} ₩  /  첨부 사진 1장";
            journalSteps.text=order==null?"":Checklist(order,true);
            journalPortrait.gameObject.SetActive(order!=null);
            if(order!=null) journalPortrait.Refresh(order.Template.variant,false,false);
            unlistedBox.SetActive(order?.ExtraCheckbox==true);
            journalAccept.interactable=Session.Phase==ShiftPhase.Review && Session.CanAct && Session.Room==RoomId.WORKSHOP;
        }
        private string Checklist(ShiftOrder order,bool full)
        {
            string text="";
            for(int i=0;i<order.Template.steps.Length;i++) {
                bool done=Session.Phase==ShiftPhase.ReadyToPlace || (Session.Phase==ShiftPhase.Repair && i<Session.RepairStep);
                bool current=Session.Phase==ShiftPhase.Repair && i==Session.RepairStep;
                text+=(text.Length==0?"":"\n")+(done?"✓  ":current?"→  ":"□  ")+order.Template.steps[i];
            }
            if(full && order.Template.steps.Length<3) text+="\n□  첨부한 사진과 모습 확인";
            return text;
        }
        private void TurnDoll(int direction)
        {
            OpenInspect();
            if(inspector.IsOpen) inspector.Rotate(new Vector2(direction*450,0));
        }
        private void BuildDeskMonitor(Transform parent)
        {
            var monitor=ui.Panel("DeskMonitor",parent,.720f,.28f,.256f,.342f,new Color(.49f,.46f,.43f),true);
            ui.Panel("MonitorStand",parent,.821f,.234f,.055f,.045f,new Color(.43f,.39f,.35f),true);
            ui.Panel("MonitorFoot",parent,.773f,.216f,.153f,.025f,new Color(.43f,.39f,.35f),true);
            var label=ui.Panel("MonitorSticker",monitor.transform,.075f,.925f,.40f,.16f,ShopUi.Paper,true);
            label.transform.localRotation=Quaternion.Euler(0,0,6);
            ui.Label("MonitorLabel",label.transform,"CCTV",.04f,0,.92f,1,24,ShopUi.Ink,TextAnchor.MiddleCenter);
            ui.Panel("MonitorGlass",monitor.transform,.035f,.11f,.93f,.77f,new Color(.26f,.27f,.25f),true);
            deskDolls=new DollPortrait[4]; deskShelfDolls=new DollPortrait[6];
            string[] names={"01 수선실","02 진열실","03 내 방","04 현관"};
            RoomId[] rooms={RoomId.WORKSHOP,RoomId.SHOWROOM,RoomId.MYROOM,RoomId.FRONT};
            for(int i=0;i<4;i++)
            {
                int channel=i; var room=rooms[i];
                float x=.058f+(i%2)*.456f, y=i<2?.505f:.14f;
                var feed=ui.Button("DeskChannel"+i,monitor.transform,"",x,y,.425f,.34f,()=>{OpenCctv();SwitchCamera(room);},new Color(.55f,.56f,.51f));
                var ink=ShopUi.Box("RoomDrawing",feed.transform,0,0,1,1).gameObject.AddComponent<StorybookInk>(); ink.Kind=StorybookInk.Drawing.Camera; ink.Room=i;
                ui.Label("ChannelName",feed.transform,names[i],.04f,.02f,.92f,.18f,11,ShopUi.Paper);
                deskDolls[i]=ShopUi.Box("CameraDoll",feed.transform,.31f,.22f,.4f,.6f).gameObject.AddComponent<DollPortrait>();
                deskDolls[i].color=new Color(.69f,.70f,.64f);
                if(i==1) for(int j=0;j<6;j++) {
                    deskShelfDolls[j]=ShopUi.Box("ShelfFeedDoll"+j,feed.transform,.17f+(j%3)*.24f,j<3?.57f:.28f,.20f,.28f).gameObject.AddComponent<DollPortrait>();
                    deskShelfDolls[j].color=new Color(.69f,.70f,.64f);
                }
            }
            ui.Panel("PowerLight",monitor.transform,.049f,.045f,.024f,.032f,ShopUi.Sage,true);
            cctvButton=ui.Button("OpenCctv",monitor.transform,"화면 살펴보기",.33f,.017f,.60f,.067f,OpenCctv,ShopUi.Paper);
            cctvButton.GetComponentInChildren<Text>().fontSize=12;
            for(int i=0;i<3;i++) {
                var loose=ui.Panel("LooseButton"+i,parent,.667f+i*.027f,.19f,.018f,.028f,i==1?ShopUi.Sage:ShopUi.Rose,true);
                ui.Label("ButtonHoles",loose.transform,"∷",0,0,1,1,14,ShopUi.Ink,TextAnchor.MiddleCenter);
            }
            spareButton=ui.Panel("FourthLooseButton",parent,.748f,.19f,.018f,.028f,ShopUi.Rose,true).gameObject;
            ui.Label("ButtonHoles",spareButton.transform,"∷",0,0,1,1,14,ShopUi.Ink,TextAnchor.MiddleCenter);
        }
        private void RefreshDeskMonitor()
        {
            var current=Session.Current;
            deskDolls[0].gameObject.SetActive(current!=null && !current.CameraMismatch);
            if(current!=null) deskDolls[0].Refresh(current.Template.variant,false,false);
            deskDolls[1].gameObject.SetActive(false);
            deskDolls[2].gameObject.SetActive(current?.CameraMismatch==true);
            if(current?.CameraMismatch==true) deskDolls[2].Refresh(current.Template.variant,false,false);
            bool atDoor=false;
            for(int i=0;i<6;i++) {
                var doll=i<Session.Slots.Count?Session.Slots[i]:null;
                bool wandered=doll?.IncidentActive==true && doll.Order.Oddity==Oddity.Wander;
                deskShelfDolls[i].gameObject.SetActive(doll!=null && !wandered);
                if(doll!=null) deskShelfDolls[i].Refresh(doll.Order.Template.variant,false,false,doll.Damaged);
                if(wandered && doll.ApproachStage>=2) {
                    if(!atDoor) deskDolls[3].Refresh(doll.Order.Template.variant,false,false,doll.Damaged);
                    atDoor=true;
                }
            }
            deskDolls[3].gameObject.SetActive(atDoor);
            spareButton.SetActive(current?.ExtraButton==true);
        }
    }
}
