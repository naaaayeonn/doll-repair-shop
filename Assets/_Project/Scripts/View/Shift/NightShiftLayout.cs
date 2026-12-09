using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private void Build()
        {
            ui=new ShopUi();
            if(FindFirstObjectByType<Camera>()==null)
            {
                var go=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)); go.transform.SetParent(transform,false);
                var camera=go.GetComponent<Camera>(); camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=ShopUi.Ink;
                camera.cullingMask=~((1<<30)|(1<<29)); go.tag="MainCamera";
            }
            if(FindFirstObjectByType<EventSystem>()==null)
            {
                var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var root=new GameObject("NightShiftCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasRoot=root.transform; var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            ui.Panel("Backdrop",canvasRoot,0,0,1,1,ShopUi.Ink);
            safe=ShopUi.Box("SafeArea",canvasRoot,0,0,1,1); safe.gameObject.AddComponent<SafeAreaRoot>();
            var background = ui.Art("CottageBackdrop",safe,"workshop",0,0,1,1);
            var referenceBackground = ReferenceArt(safe, "Workshop", 0, 0, 1920, 1080);
            background.enabled = referenceBackground.sprite == null;
            roomRoot=ShopUi.Box("Rooms",safe,0,0,1,1);
            roomFade=roomRoot.gameObject.AddComponent<CanvasGroup>();
            workshop=ShopUi.Box("Workshop",roomRoot,0,0,1,1).gameObject;
            showroom=ShopUi.Box("Showroom",roomRoot,0,0,1,1).gameObject;
            front=ShopUi.Box("Front",roomRoot,.025f,.135f,.95f,.73f).gameObject;
            bedroom=ShopUi.Box("MyRoom",roomRoot,.025f,.135f,.95f,.73f).gameObject;
            BuildWorkshop(); BuildShowroom(); BuildFront(); BuildBedroom(); BuildHud(); BuildNavigation();
            var ribbon=ui.Panel("MessageRibbon",safe,.28f,.885f,.44f,.039f,new Color(1,.94f,.83f,.93f),true);
            toast=ui.Label("Toast",ribbon.transform,"",.025f,0,.95f,1,15,ShopUi.Ink,TextAnchor.MiddleCenter);
            warningText=ui.Label("Warning",safe,"",.28f,.125f,.44f,.03f,16,ShopUi.Ink,TextAnchor.MiddleCenter);
            warningEdge=ui.Panel("WarningEdge",safe,.014f,.166f,.008f,.69f,new Color(.6f,.15f,.2f,0));
            BuildCctv(); BuildInspector(); BuildStorybook(); BuildWorkbench(); BuildPause(); BuildResult();
            ApplyDesignUi();
            BuildRequestPresentation();
            sanityOverlay=ShopUi.Box("SanityVignette",safe,0,0,1,1).gameObject.AddComponent<SanityOverlay>();
        }
        private Image clockArt;
        private Image resultArt, retryArt;
        private TextMeshProUGUI resultTitle, resultTotals;

        private void BuildHud()
        {
            var day=ui.Panel("DayCard",safe,.028f,.889f,.155f,.09f,ShopUi.Paper,true);
            dateLabel=ui.Label("HudDate",day.transform,"",.08f,.05f,.84f,.9f,24,ShopUi.Ink,TextAnchor.MiddleCenter);
            clockArt = ui.Panel("HudClockArt",safe,.15f,.88f,.063f,.112f,Color.clear);
            Stage2UiArt.ApplyPanel(clockArt, Stage2UiArt.Current?.HudClock, true);
            var readout = ui.Panel("ClockReadout",clockArt.transform,.17f,.17f,.66f,.66f,new Color(.90f,.84f,.76f));
            readout.sprite = ClockReadoutDisc();
            readout.enabled = clockArt.sprite != null;
            clock = ui.Label("Clock",clockArt.transform,"",.15f,.26f,.70f,.48f,21,ShopUi.Ink,TextAnchor.MiddleCenter);
            var calm=ui.Panel("CalmCard",safe,.203f,.889f,.25f,.09f,ShopUi.Paper,true);
            sanity=ui.Label("Sanity",calm.transform,"",.055f,.53f,.89f,.4f,16,ShopUi.Ink);
            ui.Panel("SanityTrack",calm.transform,.06f,.21f,.88f,.22f,ShopUi.Wood,true);
            sanityFill=ui.Panel("SanityValue",calm.transform,.07f,.245f,.86f,.15f,ShopUi.Sage,true);
            var wallet=ui.Panel("WalletCard",safe,.474f,.889f,.17f,.09f,ShopUi.Paper,true);
            money=ui.Label("Money",wallet.transform,"",.07f,.02f,.86f,.96f,23,ShopUi.Ink,TextAnchor.MiddleCenter);
            var ledger=ui.Panel("LedgerCard",safe,.665f,.889f,.16f,.09f,ShopUi.Paper,true);
            orders=ui.Label("Orders",ledger.transform,"",.05f,.05f,.9f,.9f,19,ShopUi.Ink,TextAnchor.MiddleCenter);
            ui.Button("OpenJournal",safe,"수선 노트",.847f,.889f,.071f,.09f,OpenStorybook);
            ui.Button("Pause",safe,"Ⅱ",.932f,.889f,.04f,.09f,()=>SetPause(true));
        }
        private static Sprite clockReadoutDisc;

        private static Sprite ClockReadoutDisc()
        {
            if (clockReadoutDisc != null) return clockReadoutDisc;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Clock readout backing",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(size / 2f - radius)));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return clockReadoutDisc = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
        }

        private void BuildWorkshop()
        {
            var parent=workshop.transform;
            var title=ui.Panel("ShopTitle",parent,.40f,.809f,.2f,.045f,new Color(1,.94f,.83f,.9f),true);
            ui.Label("RoomCaption",title.transform,"작은 마음을 꿰매는 곳",.02f,0,.96f,1,18,ShopUi.Ink,TextAnchor.MiddleCenter);
            var dollRect=ShopUi.Box("CustomerDoll",parent,.342f,.164f,.316f,.51f);
            portrait=dollRect.gameObject.AddComponent<DollPortrait>();
            ui.Button("TurnLeft",parent,"↶",.326f,.24f,.042f,.063f,()=>TurnDoll(-1));
            ui.Button("TurnRight",parent,"↷",.634f,.24f,.042f,.063f,()=>TurnDoll(1));
            inspectButton=ui.Button("Inspect",parent,"인형 살펴보기",.417f,.168f,.166f,.048f,OpenInspect);
            var board=ui.Panel("Clipboard",parent,.037f,.245f,.259f,.49f,ShopUi.Wood,true);
            board.transform.localRotation=Quaternion.Euler(0,0,3);
            var paper=ui.Panel("OrderNote",board.transform,.035f,.027f,.93f,.946f,ShopUi.Paper,true);
            DecoratePaper(paper.transform);
            ui.Panel("Clip",board.transform,.42f,.945f,.16f,.1f,new Color(.54f,.48f,.40f),true);
            ui.Label("NoteHeader",paper.transform,"오늘 도착한 작은 손님",.085f,.86f,.83f,.10f,20);
            var photo=ui.Panel("OrderPhoto",paper.transform,.08f,.46f,.40f,.37f,new Color(.91f,.80f,.65f),true);
            orderPortrait=ShopUi.Box("ReferenceDoll",photo.transform,.03f,.01f,.94f,.98f).gameObject.AddComponent<DollPortrait>();
            noteTitle=ui.Label("OrderTitle",paper.transform,"",.53f,.63f,.40f,.18f,20);
            ui.Label("StoryLabel",paper.transform,"소중한 친구를\n부탁드려요.",.53f,.46f,.40f,.17f,17,ShopUi.Wood);
            noteBody=ui.Label("OrderBody",paper.transform,"",.08f,.27f,.84f,.16f,17);
            steps=ui.Label("RepairSteps",paper.transform,"",.08f,.14f,.84f,.12f,16,ShopUi.Wood);
            ui.Button("ReadRequest",paper.transform,"편지 펼쳐 읽기  →",.08f,.025f,.84f,.085f,OpenStorybook,new Color(.91f,.79f,.63f));
            accept=ui.Button("Accept",parent,"수선해 줄게요",.045f,.174f,.119f,.053f,Accept,ShopUi.Sage);
            reject=ui.Button("Reject",parent,"돌려보내기",.177f,.174f,.119f,.053f,Reject,new Color(.89f,.69f,.58f));
            hint=ui.Label("WorkHint",parent,"",.32f,.69f,.36f,.045f,18,ShopUi.Ink,TextAnchor.MiddleCenter);
            prepare=ui.Button("Prepare",parent,"",.385f,.168f,.23f,.06f,Prepare);
            BuildDeskMonitor(parent);
            BuildRepairBench(parent);
        }
        private void BuildShowroom()
        {
            if(BuildDesignShowroom()) return;
            var parent=showroom.transform;
            ui.Panel("Wall",parent,0,0,1,1,new Color(.75f,.63f,.46f));
            ui.Label("RoomName",parent,"02   진열실",.025f,.88f,.35f,.09f,25,ShopUi.Ink);
            ui.Label("ShelfInstructions",parent,"빈 칸을 눌러 배치  ·  인수 대기 후 클릭해 반환",.34f,.88f,.62f,.09f,19,ShopUi.Ink,TextAnchor.MiddleRight);
            shelfButtons=new Button[6]; responseButtons=new Button[6]; shelfText=new TextMeshProUGUI[6]; shelfPortrait=new DollPortrait[6];
            for(int i=0;i<6;i++)
            {
                int index=i; float x=.035f+(i%3)*.314f, y=i<3?.495f:.14f;
                var cell=ui.Panel("ShelfCell_"+i,parent,x,y,.3f,.326f,new Color(.66f,.49f,.34f),true);
                ui.Panel("ShelfShadow",cell.transform,.025f,.12f,.95f,.85f,new Color(.52f,.38f,.27f));
                shelfButtons[i]=ui.Button("ShelfSlot_"+i,cell.transform,"",.025f,.13f,.95f,.84f,()=>Shelf(index),new Color(.86f,.77f,.62f));
                var d=ShopUi.Box("Doll",shelfButtons[i].transform,.36f,.06f,.28f,.88f); shelfPortrait[i]=d.gameObject.AddComponent<DollPortrait>();
                shelfText[i]=ui.Label("State",cell.transform,"빈 자리",.05f,.015f,.9f,.17f,16,ShopUi.Paper,TextAnchor.MiddleCenter);
                responseButtons[i]=ui.Button("Respond_"+i,cell.transform,"대응",.69f,.21f,.26f,.2f,()=>Respond(index),ShopUi.Rose);
            }
            toolButtons=new Button[3];
            toolButtons[0]=ui.Button("ToolThread",parent,"실 · 접근 묶기",.035f,.018f,.29f,.086f,()=>SelectTool(ResponseTool.Thread));
            toolButtons[1]=ui.Button("ToolScissors",parent,"가위 · 감긴 실 끊기",.355f,.018f,.29f,.086f,()=>SelectTool(ResponseTool.Scissors));
            toolButtons[2]=ui.Button("ToolBlanket",parent,"방염포 · 불 덮기",.675f,.018f,.29f,.086f,()=>SelectTool(ResponseTool.Blanket));
        }
        private void BuildFront()
        {
            var parent=front.transform;
            ui.Panel("NightWall",parent,0,0,1,1,new Color(.72f,.65f,.52f));
            ui.Panel("Door",parent,.36f,.035f,.28f,.71f,ShopUi.Wood,true);
            ui.Panel("Glass",parent,.39f,.33f,.22f,.36f,new Color(.12f,.15f,.19f),true);
            ui.Panel("DoorHandle",parent,.60f,.27f,.012f,.085f,ShopUi.Paper);
            var sign=ui.Panel("ShopSign",parent,.26f,.76f,.48f,.16f,ShopUi.Paper,true);
            ui.Label("Name",sign.transform,"인형수선소",.05f,.04f,.9f,.92f,36,null,TextAnchor.MiddleCenter);
            ui.Label("Note",parent,"현관\n문 근처에서 바늘 소리가 들리면\n실로 인형을 묶어 주세요.",.04f,.43f,.27f,.32f,23,ShopUi.Paper);
            ui.Button("FrontCounter",parent,"실로 접근 막기",.68f,.12f,.28f,.12f,RespondAtDoor,ShopUi.Rose);
            ui.Button("FrontCctv",parent,"CCTV 확인",.68f,.28f,.28f,.1f,OpenCctv);
        }
        private void RespondAtDoor()
        { if(CanUseRoom && Session.RespondAtDoor()) { AudioService.Instance?.PlaySfx("success"); Haptics.Medium(); } }
        private void BuildBedroom()
        {
            ui.Panel("Wall",bedroom.transform,0,0,1,1,new Color(.68f,.70f,.55f));
            var paper=ui.Panel("Manual",bedroom.transform,.13f,.08f,.74f,.84f,ShopUi.Paper,true);
            ui.Label("Title",paper.transform,"야간 근무 수칙",.07f,.78f,.86f,.14f,33);
            ui.Label("ManualText",paper.transform,
                "1. 쪽지와 인형을 살핀 뒤 의뢰를 결정하세요.\n2. 준비를 마치면 3D 작업대가 열립니다. 도구를 골라 인형 표면을 직접 수선하세요.\n3. 수선된 인형은 진열실의 빈 칸을 누르면 배치됩니다.\n4. 경고가 들리면 수선실로 돌아와 CCTV를 확인하고 직접 대응하세요.\n5. 수선과 살펴보기 중에도 시간은 흐릅니다.\n6. 06:00에 정산합니다. 세 번 기절하면 오늘을 다시 시작합니다.",
                .07f,.12f,.86f,.64f,24);
        }
        private void BuildNavigation()
        {
            string[] labels={"수선실","진열실","현관","내 방 · 수칙"};
            RoomId[] rooms={RoomId.WORKSHOP,RoomId.SHOWROOM,RoomId.FRONT,RoomId.MYROOM};
            for(int i=0;i<4;i++) { var room=rooms[i]; ui.Button("Navigate"+room,safe,labels[i],.285f+i*.111f,.021f,.104f,.049f,()=>Navigate(room)); }
        }
        private GameObject Modal(string name)
        {
            var veil=ui.Panel(name,safe,.025f,.13f,.95f,.73f,new Color(.39f,.29f,.24f,.97f),true);
            veil.raycastTarget=true; return veil.gameObject;
        }
        private void BuildInspector()
        {
            inspect = ui.Panel("InspectModal", safe, 0, 0, 1, 1, ShopUi.Paper).gameObject;
            inspect.GetComponent<Image>().raycastTarget = true;
            inspect.transform.SetSiblingIndex(safe.Find("CalmCard").GetSiblingIndex());
            var parent = inspect.transform;
            ReferenceArt(parent, "InspectWorkshop", 0, 0, 1920, 1080);
            ReferenceArt(parent, "InspectCotton", 143, 550, 335, 277);
            ReferenceArt(parent, "InspectPincushion", 288, 852, 307, 189);
            ReferenceArt(parent, "InspectThread", 1453, 569, 264, 247);
            ReferenceArt(parent, "InspectScissors", 1311, 840, 455, 192);
            var rect = ShopUi.Box("DollRender", parent, 0, 0, 1, 1);
            SetReferenceRect(rect, 555, 250, 810, 730);
            var raw = rect.gameObject.AddComponent<RawImage>();
            inspector = rect.gameObject.AddComponent<DollInspector3D>();
            inspector.Configure(raw, transparentBackground: true);
            inspector.OnFullTurn += () => Session.Observe(ObservationTarget.DollTurn);
            ui.Label("Header", parent, "인형 살펴보기", .32f, .842f, .36f, .07f, 36,
                ShopUi.Ink, TextAnchor.MiddleCenter);
            ui.Label("Instructions", parent, "드래그하여 회전  ·  휠 또는 두 손가락으로 확대",
                .30f, .788f, .40f, .045f, 21, ShopUi.Ink, TextAnchor.MiddleCenter);
            ui.Button("CloseInspect", parent, "작업대로 ×", .86f, .81f, .11f, .055f, CloseInspect);
            ui.Button("InspectRotateLeft", parent, "↶  90°", .26f, .18f, .07f, .05f, () => inspector.Rotate(new Vector2(-450, 0)));
            ui.Button("InspectRotateRight", parent, "90°  ↷", .68f, .18f, .07f, .05f, () => inspector.Rotate(new Vector2(450, 0)));
            inspect.SetActive(false);
        }
        private void BuildCctv() => BuildMonitor();
        private void BuildPause()
        {
            pause=Modal("PauseModal");
            ui.Label("Title",pause.transform,"잠시 쉬어 갑니다",.1f,.74f,.8f,.16f,34,ShopUi.Paper,TextAnchor.MiddleCenter);
            ui.Label("PauseHint",pause.transform,"시간과 작업이 멈춰 있습니다.",.1f,.65f,.8f,.07f,20,ShopUi.Paper,TextAnchor.MiddleCenter);
            ui.Button("Resume",pause.transform,"영업으로 돌아가기",.25f,.47f,.5f,.12f,()=>SetPause(false),ShopUi.Sage);
            ui.Button("PauseSettings",pause.transform,"설정",.25f,.30f,.5f,.12f,()=>GameFlowController.Instance.OpenSettings());
            ui.Button("SaveToTitle",pause.transform,"저장 후 타이틀로",.25f,.13f,.5f,.12f,()=>GameFlowController.Instance.ReturnToTitle());
            pause.SetActive(false);
        }
        private void BuildResult()
        {
            result = ui.Panel("Settlement", safe, 0, 0, 1, 1, new Color(.13f,.10f,.08f,.89f)).gameObject;
            result.GetComponent<Image>().raycastTarget = true;

            var art = Stage2UiArt.Current;
            var slot = ShopUi.Box("DayResultSlot", result.transform, .34f,.16f,.32f,.78f);
            resultArt = ui.Panel("DayResultArt",slot,0,0,1,1,Color.clear);
            Stage2UiArt.ApplyPanel(resultArt,art?.DayResult);
            var fit = resultArt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = resultArt.sprite != null ? resultArt.sprite.rect.width / resultArt.sprite.rect.height : .58f;

            retryArt = ui.Panel("RetryArt",result.transform,.21f,.45f,.58f,.29f,Color.clear);
            resultTitle = ui.Label("ResultTitle",result.transform,"",.37f,.8f,.26f,.12f,27,ShopUi.Ink,TextAnchor.MiddleCenter);
            reportText = ui.Label("Report",result.transform,"",.38f,.56f,.24f,.17f,23,ShopUi.Ink,TextAnchor.MiddleCenter);
            resultTotals = ui.Label("ResultTotals",result.transform,"",.38f,.35f,.24f,.17f,23,ShopUi.Ink,TextAnchor.MiddleCenter);

            ui.Button("Retry",result.transform,"첫날부터 다시",.14f,.055f,.22f,.085f,Retry,ShopUi.Sage);
            ui.Button("NextDay",result.transform,"다음 날로",.39f,.055f,.22f,.085f,
                () => GameFlowController.Instance.AdvanceDay(),ShopUi.Sage);
            ui.Button("SettlementToTitle",result.transform,"저장 후 타이틀로",.64f,.055f,.22f,.085f,()=>GameFlowController.Instance.ReturnToTitle());
            result.SetActive(false);
        }

        private void ShowResultArt(bool retry, bool fainted)
        {
            Stage2UiArt.ApplyPanel(retryArt, Stage2UiArt.Current?.Retry(fainted), true);
            resultArt.gameObject.SetActive(!retry);
            retryArt.gameObject.SetActive(retry);
            reportText.gameObject.SetActive(!retry);
            resultTotals.gameObject.SetActive(!retry);
            SetDesignRect(resultTitle.rectTransform,retry ? .28f : .40f,retry ? .52f : .786f,
                retry ? .41f : .20f,retry ? .14f : .068f);
        }
    }
}
