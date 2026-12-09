using TMPro;
using System;
using System.Collections;
using DollShop.Core;
using DollShop.Core.Spec;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController : MonoBehaviour
    {
        [SerializeField] private int seed = 230923;
        private TextAsset dayConfig;
        public int DayNumber => CampaignScenes.DayNumber(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        public void Configure(TextAsset config) { dayConfig = config; }
        public ShiftSession Session { get; private set; }
        private ShopUi ui;
        private Transform canvasRoot;
        private RectTransform safe, roomRoot;
        private CanvasGroup roomFade;
        private GameObject workshop, showroom, front, bedroom, cctv, inspect, pause, result, seamPanel;
        private TextMeshProUGUI money, clock, dateLabel, sanity, orders, noteTitle, noteBody, steps, hint, progress, toast, warningText, reportText, cctvStatus;
        private TextMeshProUGUI[] shelfText;
        private Button accept, reject, prepare, inspectButton, cctvButton;
        private Button[] shelfButtons, responseButtons, toolButtons;
        private DollPortrait portrait;
        private DollPortrait[] shelfPortrait;
        private Image sanityFill, warningEdge;
        private SeamMinigame seam;
        private DollInspector3D inspector;
        private CctvView cameraView;
        private CctvNoiseFeedback cameraNoise;
        private SanityOverlay sanityOverlay;
        private ResponseTool tool;
        private int repairOrder = -1;
        private float warningUntil, toastUntil;
        private bool transition, pausedForFocus, presentationSuspended;
        private int blackouts;
        private Coroutine inspectEntrance;
        private bool CanUseShop => Session != null && Session.CanAct && !transition && !presentationSuspended && blackouts == 0;
        private bool HasInspectionOverlay => OpeningStoryOpen || StoryRecordsOpen || RulebookOpen || CampaignPresentationOpen || RequestPresentationOpen || storybook?.activeSelf == true || inspect?.activeSelf == true || cctv?.activeSelf == true || Is3DWorkbenchOpen;
        private bool CanUseRoom => CanUseShop && !HasInspectionOverlay;
        private RoomId cameraRoom = RoomId.SHOWROOM;

        private void Start()
        {
            Application.targetFrameRate=60;
            var data=dayConfig != null ? dayConfig : Resources.Load<TextAsset>("W3ShiftConfig");
            if(data==null) { Debug.LogError("W3ShiftConfig.json is missing.",this); return; }
            var config = GameSpecAdapter.Apply(JsonUtility.FromJson<ShiftConfig>(data.text), GameSpecDatabase.Load(), DayNumber, GameState.Sanity);
            Session=GameFlowController.Ensure().CreateSession(config,seed);
            if(AudioService.Instance==null) gameObject.AddComponent<AudioService>();
            gameObject.AddComponent<TouchInput>();
            Build(); BuildCampaignProgress(); BuildRulebook(); BuildOpeningStory();
            Session.OnChanged+=Refresh;
            Session.OnNotice+=Notice;
            Session.OnClueEmitted+=Clue;
            Session.OnFaint+=Faint;
            Session.OnEnded+=End;
            Session.OnSpecEvent+=PresentSpecEvent;
            Refresh(); Notice("쪽지를 읽고 인형을 살펴본 뒤 의뢰를 결정하세요.");
            GameFlowController.Instance.Attach(this);
            Session.Spec?.Tick();
        }
        private void Update()
        {
            if(Session==null) return;
            RefreshOpeningStory(); Session.Advance(Time.deltaTime);
            if(warningEdge!=null) warningEdge.color=new Color(.57f,.17f,.22f,Time.unscaledTime<warningUntil ? .35f+.2f*Mathf.Sin(Time.unscaledTime*9) : (1-Session.Sanity/Session.MaxSanity)*.28f);
            if (toast != null && toast.transform.parent.gameObject.activeSelf && Time.unscaledTime > toastUntil)
                toast.transform.parent.gameObject.SetActive(false);
            RefreshWorkbenchFeedback();
        }
        private void OnDestroy()
        {
            if(Session!=null)
            {
                Session.OnChanged-=Refresh; Session.OnNotice-=Notice; Session.OnClueEmitted-=Clue;
                Session.OnFaint-=Faint; Session.OnEnded-=End;
                Session.OnSpecEvent-=PresentSpecEvent;
            }
            if(openingPlayer!=null)openingPlayer.Hide(); recordsClock?.Dispose(); recordsClock=null;
            CloseRulebook(); ReleaseReadingLocks();
            UnbindRepairGames();
            UnbindWorkbench();
            if(canvasRoot!=null) Destroy(canvasRoot.gameObject);
        }
        private void OnApplicationFocus(bool focus)
        {
            if(Session==null || Session.Phase==ShiftPhase.Ended) return;
            if(!focus && !Session.Paused) { pausedForFocus=true; SetPause(true); }
            else if(focus && pausedForFocus) { pausedForFocus=false; Notice("계속하려면 ‘영업으로 돌아가기’를 누르세요."); }
        }
        private void OnApplicationPause(bool paused) { if(paused) OnApplicationFocus(false); }
        private void Notice(string message)
        {
            toast.text = message;
            toast.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message));
            toastUntil = Time.unscaledTime + 7;
        }
        private void Clue(ShiftClue clue)
        {
            warningUntil=Time.unscaledTime+6; warningText.text=clue.Message;
            Notice(clue.Message); AudioService.Instance?.PlaySfx("warning"); Haptics.Medium();
        }
        private void Faint(int count) { StartCoroutine(Blackout(count)); }
        private IEnumerator Blackout(int count)
        {
            blackouts++; RefreshInteractionAvailability();
            var image=ui.Panel("Blackout",safe,0,0,1,1,new Color(.025f,.02f,.03f,.97f)); image.raycastTarget=true;
            ui.Label("Message",image.transform,$"정신을 잃었습니다 · {count}/{Session.FaintLimit}\n시간 손실: {Session.FaintTimeLoss:0}초",.15f,.35f,.7f,.3f,32,ShopUi.Paper,TextAnchor.MiddleCenter);
            AudioService.Instance?.PlaySfx("error");
            yield return new WaitForSecondsRealtime(1.5f);
            Destroy(image.gameObject);
            blackouts--; RefreshInteractionAvailability();
        }
        private void End(ShiftReport report)
        {
            if (Session.CampaignMode && !report.RestartRequired && Session.Progress.phase != CampaignDayPhase.Complete) { RefreshCampaignProgress(); return; }
            Session.SettleCampaignMoney();
            CloseWorkbench(); CloseRequestPresentation(); CloseStorybook(); CloseInspect(); CloseCctv(); StopRepairGames();
            result.SetActive(true); result.transform.SetAsLastSibling();
            string endingName = Session.Spec?.Ending?.displayName;
            bool fainted = Session.SpecEndingId == "END_INSANE" ||
                (Session.SpecEndingId != "END_TIMEOUT" && (Session.Sanity <= 0 || report.Faints >= Session.FaintLimit));
            ShowResultArt(report.RestartRequired, fainted);
            resultTitle.text = !string.IsNullOrEmpty(endingName) ? endingName : report.RestartRequired
                ? "영업을 다시 시작합니다" : $"{(int)Session.SpecMinute/60%24:00}:{(int)Session.SpecMinute%60:00} · {DayNumber}일차 영업 종료";
            reportText.text = $"수선 완료  {report.Completed}건     거절  {report.Rejected}건\n수선 수입     +{report.Earned:N0} ₩\n파손 공제     −{report.Penalty:N0} ₩";
            resultTotals.text = $"무사고 보너스     +{report.Bonus:N0} ₩\n오늘의 정산     {report.Total:N0} ₩";
            AudioService.Instance?.PlaySfx(report.RestartRequired?"error":"success");
            var next = result.transform.Find("NextDay");
            if (next != null)
            {
                next.gameObject.SetActive(!report.RestartRequired);
                next.GetComponentInChildren<TextMeshProUGUI>().text = DayNumber < GameState.LastDay ? "다음 날로" : "10일차 완료";
            }
            GameFlowController.Instance?.SaveCheckpoint();
            if (Session.Spec?.Ending?.kind == "엔딩") GameFlowController.Instance?.ShowEnding();
        }
        // UnityEvent hooks for authored interactions whose ACTION names are defined in the md.
        public void ReportSpecAction(string action) { if (CanUseShop) Session.ReportSpecAction(action); }
        public void ObeySpecRule(string ruleId) { if (CanUseShop) Session.ResolveSpecRule(ruleId, false); }
        public void ViolateSpecRule(string ruleId) { if (CanUseShop) Session.ResolveSpecRule(ruleId, true); }
        private void PresentSpecEvent(string id, string presentation)
        {
            if (presentation.Contains("깜빡임")) warningUntil = Time.unscaledTime + 2;
            if (presentation.Contains("효과음")) AudioService.Instance?.PlaySfx("success");
        }
        private void Accept() { if(CanUseRoom) Session.Accept(); }
        private void Reject() { if(!CanUseRoom) return; StopRepairGames(); repairOrder=-1; Session.Reject(); }
        private void Prepare()
        {
            if(!CanUseRoom || Session.Current==null) return;
            AudioService.Instance?.PlaySfx("stitch");
            Session.PrepareStep(Session.Current.Id,Session.RepairStep);
        }
        public void Navigate(RoomId room)
        { if(CanUseShop && !OpeningStoryOpen && !StoryRecordsOpen && !RulebookOpen && !CampaignPresentationOpen && !RequestPresentationOpen && !Is3DWorkbenchOpen && Session.Room!=room) StartCoroutine(ChangeRoom(room)); }
        private IEnumerator ChangeRoom(RoomId room)
        {
            transition=true; roomFade.blocksRaycasts=false; CloseRequestPresentation(); CloseStorybook(); CloseInspect(); CloseCctv();
            RefreshInteractionAvailability();
            yield return FadeRoom(1,0);
            Session.Move(room); AudioService.Instance?.PlaySfx("room");
            yield return FadeRoom(0,1);
            roomFade.blocksRaycasts=true; transition=false;
            RefreshInteractionAvailability();
        }
        private IEnumerator FadeRoom(float a,float b)
        {
            for(float t=0;t<.12f;t+=Time.unscaledDeltaTime) { roomFade.alpha=Mathf.Lerp(a,b,Mathf.SmoothStep(0,1,t/.12f)); yield return null; }
            roomFade.alpha=b;
        }
        private void OpenInspect()
        {
            if(!CanUseShop || Is3DWorkbenchOpen || Session.Room!=RoomId.WORKSHOP || Session.Current==null) return;
            CloseStorybook(); CloseCctv();
            inspect.SetActive(true);
            inspector.OpenVariant(Session.Current.Template.variant, Session.Phase == ShiftPhase.ReadyToPlace);
            if (inspectEntrance != null) StopCoroutine(inspectEntrance);
            inspectEntrance = StartCoroutine(EnlargeInspection());
            RefreshInteractionAvailability();
        }
        private IEnumerator EnlargeInspection()
        {
            var model = inspector.transform;
            const float duration = .24f;
            for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
            {
                model.localScale = Vector3.one * Mathf.SmoothStep(.65f, 1f, time / duration);
                yield return null;
            }
            model.localScale = Vector3.one;
            inspectEntrance = null;
        }

        private void CloseInspect()
        {
            if (inspectEntrance != null)
            {
                StopCoroutine(inspectEntrance);
                inspectEntrance = null;
            }
            if (inspector != null) inspector.Close();
            if (inspect != null) inspect.SetActive(false);
            RefreshInteractionAvailability();
        }
        private void OpenCctv()
        { if(!CanUseShop || Is3DWorkbenchOpen) return; CloseStorybook(); CloseInspect(); Session.Observe(ObservationTarget.Monitor); cameraRoom=cameraView.CurrentRoom; cameraView.Open(); RefreshInteractionAvailability(); }
        private void CloseCctv() { if(cameraView!=null) cameraView.Close(); RefreshInteractionAvailability(); }
        private void SwitchCamera(RoomId room) { if(!CanUseShop || !cameraView.IsOpen) return; cameraRoom=room; cameraView.SwitchTab(room); cameraNoise.Pulse(); AudioService.Instance?.PlaySfx("room"); }
        public bool CloseTopOverlay()
        {
            if(StoryRecordsOpen) { CloseStoryRecords(); return true; }
            if(OpeningStoryOpen)return false;
            if(RulebookOpen) { rulebook.Dismiss(); return true; }
            if(CampaignPresentationOpen) return false; // Escape opens pause without dismissing a required progression step.
            if(!CanUseShop) return false;
            if(Is3DWorkbenchOpen) { CloseWorkbench(); return true; }
            if(RequestPresentationOpen) { CloseRequestPresentation(); return true; }
            if(storybook.activeSelf) { CloseStorybook(); return true; }
            if(inspect.activeSelf) { CloseInspect(); return true; }
            if(cctv.activeSelf) { CloseCctv(); return true; }
            return false;
        }
        public void SetPausedFromFlow(bool value) => SetPause(value);
        public void TogglePause() { if(Session!=null && Session.Phase!=ShiftPhase.Ended) SetPause(!Session.Paused); }
        public void ShowNotice(string message) => Notice(message);
        public void ShowSettlement() { if(Session.Report.HasValue) End(Session.Report.Value); }
        public void SetPresentationVisible(bool value) { if(canvasRoot!=null) canvasRoot.GetComponent<Canvas>().enabled=value; }
        public void SuspendPresentation()
        {
            if(openingPlayer!=null)openingPlayer.Hide(); recordsClock?.Dispose(); recordsClock=null; if(storyRecords!=null)storyRecords.SetActive(false);
            CloseRulebook(); ReleaseReadingLocks();
            presentationSuspended=true;
            Session.SetPaused(true); TimeService.SetPaused(true);
            CloseWorkbench(); CloseStorybook(); CloseInspect(); CloseCctv();
            pause.SetActive(false); result.SetActive(false);
        }
        private void SetPause(bool value)
        {
            if(Session.Phase==ShiftPhase.Ended) return;
            if(!value) presentationSuspended=false;
            Session.SetPaused(value); TimeService.SetPaused(value);
            pause.SetActive(value); if(value) { pause.transform.SetAsLastSibling(); GameFlowController.Instance?.SaveCheckpoint(); }
        }
        private void SelectTool(ResponseTool value) { if(!CanUseRoom) return; tool=value; Refresh(); }
        private void Shelf(int index)
        {
            if(!CanUseRoom) return;
            if(Session.Slots[index]==null) Session.Place(index);
            else Session.Collect(index);
        }
        private void Respond(int index) { if(CanUseRoom && Session.Respond(index,tool)) AudioService.Instance?.PlaySfx("success"); }
        private void Retry()
        {
            GameFlowController.Instance.RestartShift();
        }
    }
}
