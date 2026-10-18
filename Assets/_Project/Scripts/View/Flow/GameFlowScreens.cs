using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DollShop.View
{
    public sealed partial class GameFlowController
    {
        private ShopUi ui;
        private Transform canvasRoot;
        private RectTransform safe;
        private GameObject titlePanel, manualPanel, settingsPanel, confirmPanel, deathPanel, deathResult, endingPanel;
        private Text status, deathText, endingText, hapticText, bgmText, sfxText, settingsStatus;
        private Button continueButton, skipButton;
        private Slider bgmSlider, sfxSlider;
        private RawImage videoSurface;
        private LoadingScreen loading;
        private bool draftHaptic;
        private void BuildScreens()
        {
            ui = new ShopUi();
            var canvas = new GameObject("W5Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasRoot = canvas.transform; canvasRoot.SetParent(transform,false);
            var screen = canvas.GetComponent<Canvas>(); screen.renderMode = RenderMode.ScreenSpaceOverlay; screen.sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600,900); scaler.matchWidthOrHeight = .5f;
            safe = ShopUi.Box("SafeArea",canvasRoot,0,0,1,1); safe.gameObject.AddComponent<SafeAreaRoot>();
            if (FindFirstObjectByType<EventSystem>() == null) {
                var events = new GameObject("FlowEventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false); events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            if (Camera.main == null) {
                var cameraObject = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
                cameraObject.transform.SetParent(transform,false); cameraObject.tag = "MainCamera";
                var camera = cameraObject.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ShopUi.Ink; camera.cullingMask = ~((1<<30)|(1<<29));
            }
            BuildTitle(); BuildManual(); BuildSettings(); BuildConfirmation(); BuildDeath(); BuildEnding();
            var loadingObject = Blocker("LoadingScreen", new Color(.10f,.08f,.07f));
            loading = loadingObject.AddComponent<LoadingScreen>(); loading.Initialize(ui);
        }
        private GameObject Blocker(string name, Color? color = null)
        {
            var panel = ui.Panel(name,canvasRoot,0,0,1,1,color ?? new Color(.12f,.09f,.07f,.96f));
            panel.raycastTarget = true;
            panel.gameObject.SetActive(false); return panel.gameObject;
        }
        private Transform Paper(GameObject parent, string name)
        {
            var paper = ui.Panel(name,parent.transform,.25f,.12f,.5f,.76f,ShopUi.Paper,true);
            var grain = ShopUi.Box("PaperGrain",paper.transform,0,0,1,1).gameObject.AddComponent<StorybookInk>();
            grain.Kind = StorybookInk.Drawing.Paper; return paper.transform;
        }
        private void BuildTitle()
        {
            titlePanel = Blocker("TitleScreen",ShopUi.Ink);
            ui.Art("TitleWorkshop",titlePanel.transform,"workshop",0,0,1,1);
            ui.Panel("TitleShade",titlePanel.transform,0,0,1,1,new Color(.14f,.10f,.08f,.4f));
            var page = Paper(titlePanel,"TitleLetter");
            ui.Label("TitleEyebrow",page,"22:00 — 06:00   ·   야간 근무",.10f,.84f,.8f,.06f,18,ShopUi.Wood,TextAnchor.MiddleCenter);
            ui.Label("GameTitle",page,"인형수선소",.07f,.67f,.86f,.17f,58,ShopUi.Ink,TextAnchor.MiddleCenter);
            ui.Label("TitleSubtitle",page,"작은 솔기에도 사연이 있습니다.",.07f,.60f,.86f,.065f,22,ShopUi.Ink,TextAnchor.MiddleCenter);
            continueButton = ui.Button("ContinueGame",page,"이어서 일하기",.18f,.43f,.64f,.09f,ContinueGame,ShopUi.Sage);
            ui.Button("NewGame",page,"새로운 밤 시작",.18f,.31f,.64f,.09f,RequestNewGame);
            ui.Button("TitleSettings",page,"설정",.18f,.19f,.30f,.08f,OpenSettings);
            ui.Button("ReadManual",page,"근무 수칙",.52f,.19f,.30f,.08f,()=>LoadScreen(SceneFlow.Screen.Tutorial));
            status = ui.Label("SaveStatus",page,"",.07f,.035f,.86f,.12f,16,ShopUi.Wood,TextAnchor.MiddleCenter);
        }
        private void RefreshTitle()
        {
            continueButton.interactable = SaveSystem.HasSave;
            status.text = continueButton.interactable ? "남겨 둔 밤의 기록이 있습니다." : "아직 남겨 둔 기록이 없습니다.";
        }
        private void BuildManual()
        {
            manualPanel = Blocker("ManualScreen"); var page = Paper(manualPanel,"ManualLetter");
            ui.Label("ManualTitle",page,"야간 근무 수칙",.1f,.77f,.8f,.15f,36,null,TextAnchor.MiddleCenter);
            ui.Label("ManualText",page,"편지와 사진을 읽고 인형을 살펴보세요.\n바늘·단추·가위로 수선하고 빈 진열칸에 놓으세요.\nCCTV에서 이상 징후를 찾고 직접 이동해 대응하세요.\n발견한 단서는 수선 노트의 ‘단서’에 남습니다.\n\n노트를 읽는 동안에도 시간은 흐릅니다.\nⅡ 또는 Esc로 쉬어 갈 수 있어요.\n저장 후 이어하기는 현재 수선 단계부터 재개됩니다.",.1f,.28f,.8f,.47f,23,null,TextAnchor.MiddleCenter);
            ui.Button("ManualBack",page,"타이틀로",.12f,.10f,.34f,.10f,()=>LoadScreen(SceneFlow.Screen.Title));
            ui.Button("StartShift",page,"영업 시작",.54f,.10f,.34f,.10f,RequestNewGame,ShopUi.Sage);
        }
        private void BuildConfirmation()
        {
            confirmPanel = Blocker("NewGameConfirmation",new Color(.12f,.09f,.07f,.78f)); var page = Paper(confirmPanel,"ConfirmLetter");
            ui.Label("ConfirmTitle",page,"새로운 밤을 시작할까요?",.1f,.64f,.8f,.18f,32,null,TextAnchor.MiddleCenter);
            ui.Label("ConfirmBody",page,"지금의 영업과 수집한 단서 기록이 초기화됩니다.\n소리와 진동 설정은 유지됩니다.",.1f,.39f,.8f,.21f,24,null,TextAnchor.MiddleCenter);
            ui.Button("CancelNewGame",page,"돌아가기",.12f,.16f,.34f,.12f,()=>confirmPanel.SetActive(false));
            ui.Button("ConfirmNewGame",page,"새로 시작",.54f,.16f,.34f,.12f,StartNewGame,ShopUi.Rose);
        }
        private void BuildSettings()
        {
            settingsPanel = Blocker("SettingsScreen",new Color(.12f,.09f,.07f,.87f)); var page = Paper(settingsPanel,"SettingsLetter");
            ui.Label("SettingsTitle",page,"편안한 밤을 위해",.1f,.77f,.8f,.15f,36,null,TextAnchor.MiddleCenter);
            bgmText = ui.Label("BgmValue",page,"배경 음악",.1f,.64f,.8f,.07f,23);
            bgmSlider = VolumeSlider("BgmSlider",page,.54f);
            sfxText = ui.Label("SfxValue",page,"효과음",.1f,.42f,.8f,.07f,23);
            sfxSlider = VolumeSlider("SfxSlider",page,.32f);
            var haptic = ui.Button("HapticToggle",page,"",.1f,.18f,.8f,.09f,()=>{draftHaptic=!draftHaptic; PreviewSettings(); if(draftHaptic) Haptics.Medium();});
            hapticText = haptic.GetComponentInChildren<Text>();
            ui.Button("CloseSettings",page,"설정 저장 · 돌아가기",.22f,.055f,.56f,.08f,CloseSettings,ShopUi.Sage);
            settingsStatus=ui.Label("SettingsStatus",settingsPanel.transform,"",.2f,.025f,.6f,.06f,18,ShopUi.Paper,TextAnchor.MiddleCenter);
            bgmSlider.onValueChanged.AddListener(_=>PreviewSettings());
            sfxSlider.onValueChanged.AddListener(_=>{ PreviewSettings(); AudioService.Instance?.PlaySfx("tap"); });
        }
        private Slider VolumeSlider(string name, Transform parent, float y)
        {
            var root = ShopUi.Box(name,parent,.12f,y,.76f,.075f);
            var background = ui.Panel("Track",root,0,.38f,1,.24f,ShopUi.Wood,true);
            background.raycastTarget = true;
            var area = ShopUi.Box("FillArea",root,.025f,.38f,.95f,.24f);
            var fill = ui.Panel("Fill",area,0,0,1,1,ShopUi.Sage);
            var handles = ShopUi.Box("HandleArea",root,.025f,0,.95f,1);
            var handle = ui.Panel("Handle",handles,0,0,0,1,ShopUi.Rose,true);
            handle.raycastTarget = true; ((RectTransform)handle.transform).sizeDelta = new Vector2(28,0);
            var slider = root.gameObject.AddComponent<Slider>(); slider.minValue=0; slider.maxValue=1;
            slider.fillRect=(RectTransform)fill.transform; slider.handleRect=(RectTransform)handle.transform;
            slider.targetGraphic=handle; slider.direction=Slider.Direction.LeftToRight; return slider;
        }
        public void OpenSettings()
        {
            if (IsLoading || deathPanel.activeSelf || endingPanel.activeSelf) return;
            Shop?.SetPausedFromFlow(true);
            var saved=SaveSystem.Settings; draftHaptic=saved.haptic;
            bgmSlider.SetValueWithoutNotify(saved.bgm); sfxSlider.SetValueWithoutNotify(saved.sfx);
            settingsStatus.text=""; settingsPanel.SetActive(true); settingsPanel.transform.SetAsLastSibling(); PreviewSettings();
        }
        public void CloseSettings()
        {
            if (!SaveSystem.UpdateSettings(bgmSlider.value,sfxSlider.value,draftHaptic)) { settingsStatus.text=SaveSystem.LastError; return; }
            ApplySettings(); settingsPanel.SetActive(false);
        }
        private void PreviewSettings()
        {
            bgmText.text=$"배경 음악   {bgmSlider.value:P0}"; sfxText.text=$"효과음   {sfxSlider.value:P0}";
            hapticText.text=draftHaptic?"진동  ·  켜짐":"진동  ·  꺼짐";
            AudioService.Instance?.ApplySettings(bgmSlider.value,sfxSlider.value); Haptics.Enabled=draftHaptic;
        }
        private void ApplySettings()
        {
            var value=SaveSystem.Settings; AudioService.Instance?.ApplySettings(value.bgm,value.sfx); Haptics.Enabled=value.haptic;
        }
        private void BuildDeath()
        {
            deathPanel=Blocker("DeathScreen",Color.black);
            videoSurface=ShopUi.Box("CutsceneVideo",deathPanel.transform,0,0,1,1).gameObject.AddComponent<RawImage>();
            videoSurface.raycastTarget=false; videoSurface.gameObject.SetActive(false);
            skipButton=ui.Button("SkipCutscene",deathPanel.transform,"건너뛰기",.79f,.045f,.16f,.065f,()=>cutscene.Skip());
            deathResult=ShopUi.Box("DeathResult",deathPanel.transform,0,0,1,1).gameObject;
            ui.Label("DeathTitle",deathResult.transform,"다시, 같은 밤",.15f,.69f,.7f,.12f,46,ShopUi.Paper,TextAnchor.MiddleCenter);
            deathText=ui.Label("DeathText",deathResult.transform,"",.15f,.36f,.7f,.26f,26,ShopUi.Paper,TextAnchor.MiddleCenter);
            ui.Button("RestartAfterDeath",deathResult.transform,"첫날로 돌아가기",.23f,.19f,.25f,.09f,RestartShift,ShopUi.Sage);
            ui.Button("DeathToTitle",deathResult.transform,"타이틀로",.52f,.19f,.25f,.09f,ReturnToTitle);
        }
        private void BuildEnding()
        {
            endingPanel=Blocker("EndingScreen",ShopUi.Paper);
            ui.Label("EndingTitle",endingPanel.transform,"수선이 끝난 아침",.15f,.69f,.7f,.14f,48,null,TextAnchor.MiddleCenter);
            endingText=ui.Label("EndingText",endingPanel.transform,"",.15f,.33f,.7f,.31f,27,null,TextAnchor.MiddleCenter);
            ui.Button("EndingToTitle",endingPanel.transform,"타이틀로 돌아가기",.34f,.16f,.32f,.09f,ReturnToTitle,ShopUi.Sage);
        }
    }
}
