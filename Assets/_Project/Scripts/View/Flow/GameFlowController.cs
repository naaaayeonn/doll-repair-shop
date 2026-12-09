using System;
using System.Collections;
using DollShop.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace DollShop.View
{
    /// <summary>W5 screen orchestration. Rules stay in Core; this owns presentation and scene loading.</summary>
    public sealed partial class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
        public NightShiftController Shop { get; private set; }
        public bool IsLoading { get; private set; }
        public bool IsBlocking => IsLoading || settingsPanel.activeSelf || deathPanel.activeSelf || endingPanel.activeSelf;
        private bool resumeRequested, deathHandled, endingHandled;
        private string entryNotice;
        private float nextAutosave;
        private DeathCutscenePlayer cutscene;
        public static GameFlowController Ensure()
        {
            if (Instance == null) new GameObject("W5GameFlow").AddComponent<GameFlowController>();
            return Instance;
        }
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            NoteSystem.Initialize(Resources.Load<ClueTableSO>("ClueTableSO"));
            SaveSystem.LoadSettings(); SaveSystem.LoadProfile();
            if (AudioService.Instance == null) gameObject.AddComponent<AudioService>();
            BuildScreens(); ApplySettings();
            cutscene = gameObject.AddComponent<DeathCutscenePlayer>(); cutscene.Initialize(videoSurface);
            SceneFlow.OnTransitionRequested += TransitionRequested;
            DollRuleSystem.OnAttack += OnAttack;
            LoopSystem.OnRunEnded += OnRunEnded;
            EndingSystem.OnEscaped += ShowEnding;
            NoteSystem.OnClueAdded += ClueAdded;
        }
        public void EnterScene(string scene)
        {
            Shop = null;
            int day = CampaignScenes.DayNumber(scene);
            if (day > 0)
            {
                GameState.SelectDay(day);
                SaveSystem.CompletePrologue();
            }
            SceneFlow.NotifyScreenLoaded(day > 0 ? SceneFlow.Screen.Game : scene == "Tutorial" ? SceneFlow.Screen.Tutorial : scene == "Boot" ? SceneFlow.Screen.Boot : SceneFlow.Screen.Title);
            titlePanel.SetActive(scene == "Title"); manualPanel.SetActive(scene == "Tutorial");
            if (scene == "Boot") { LoadScreen(SceneFlow.Screen.Title); return; }
            if (scene == "Title") RefreshTitle();
            if (scene == CampaignScenes.Prologue) SaveCheckpoint();
        }
        public ShiftSession CreateSession(ShiftConfig config, int seed)
        {
            StoryDatabase.Load().Configure(config,DollShop.Core.Spec.GameSpecDatabase.Load());
            deathHandled = false; endingHandled = false;
            if (resumeRequested) {
                resumeRequested = false;
                if (SaveSystem.TryRestoreShift(config, out var restored)) return restored;
                entryNotice = SaveSystem.LastError;
                // Old schemas are rejected by SaveSystem. Changed current-schema templates restart this day.
            } else SaveSystem.BeginShift();
            var session = new ShiftSession(config, seed);
            session.BindCampaign(GameState.Campaign);
            return session;
        }
        public void Attach(NightShiftController shop)
        {
            Shop = shop; titlePanel.SetActive(false); manualPanel.SetActive(false);
            TimeService.SetPaused(false); ApplySettings(); nextAutosave = Time.unscaledTime + 30;
            if (SaveSystem.Screen == SavedScreen.Death) { shop.SuspendPresentation(); OnRunEnded(null); }
            else if (SaveSystem.Screen == SavedScreen.Ending) ShowEnding();
            else if (shop.Session.Report.HasValue) shop.ShowSettlement();
            else if (!string.IsNullOrEmpty(entryNotice)) shop.ShowNotice(entryNotice);
            entryNotice = null;
            SaveCheckpoint();
        }
        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
            if (Shop != null && !IsLoading && !deathHandled && !endingHandled && Time.unscaledTime >= nextAutosave) {
                SaveCheckpoint(); nextAutosave = Time.unscaledTime + 30;
            }
        }
        public void Back()
        {
            if (IsLoading || deathPanel.activeSelf || endingPanel.activeSelf) return;
            if (settingsPanel.activeSelf) { CloseSettings(); return; }
            if (confirmPanel.activeSelf) { confirmPanel.SetActive(false); return; }
            if (Shop != null) { if (!Shop.CloseTopOverlay()) Shop.TogglePause(); }
            else if (manualPanel.activeSelf || SceneManager.GetActiveScene().name == CampaignScenes.Prologue)
                LoadScreen(SceneFlow.Screen.Title);
        }
        public bool SaveCheckpoint()
        {
            if (IsLoading) return true;
            bool ok = SaveSystem.TrySave(Shop?.Session);
            if (!ok) {
                status.text = SaveSystem.LastError;
                if (Shop != null) Shop.ShowNotice(SaveSystem.LastError);
            }
            return ok;
        }
        public void RequestNewGame()
        {
            if (IsLoading) return;
            if (SaveSystem.HasSave) { confirmPanel.SetActive(true); confirmPanel.transform.SetAsLastSibling(); }
            else StartNewGame();
        }
        public void StartNewGame()
        {
            if (IsLoading) return;
            if (!CanLoad(CampaignScenes.Prologue)) return;
            SaveSystem.NewGame(); resumeRequested = false; deathHandled = endingHandled = false;
            if (!SaveCheckpoint()) return;
            confirmPanel.SetActive(false);
            LoadNamedScene(CampaignScenes.Prologue);
        }
        public void ContinueGame()
        {
            if (IsLoading) return;
            if (!SaveSystem.Load()) { RefreshTitle(); status.text = SaveSystem.LastError; return; }
            resumeRequested = SaveSystem.PrologueCompleted;
            ApplySettings();
            LoadNamedScene(SaveSystem.PrologueCompleted
                ? CampaignScenes.DayScene(GameState.CurrentDay) : CampaignScenes.Prologue);
        }
        public void RestartShift()
        {
            if (IsLoading) return;
            if (Shop?.Session.CampaignMode == true)
            {
                if (!CanLoad(CampaignScenes.DayScene(Shop.DayNumber))) return;
                if (!SaveSystem.TryRetryDay()) { Shop.ShowNotice(SaveSystem.LastError); return; }
                resumeRequested = true;
                LoadNamedScene(CampaignScenes.DayScene(Shop.DayNumber)); return;
            }
            if (!CanLoad(CampaignScenes.DayScene(1))) return;
            LoopSystem.RestartRun(); resumeRequested = false;
            if (!SaveSystem.TryStartDay(1)) { status.text = SaveSystem.LastError; return; }
            LoadNamedScene(CampaignScenes.DayScene(1));
        }

        public void StartFirstDay()
        {
            if (IsLoading || !CanLoad(CampaignScenes.DayScene(1))) return;
            if (!SaveSystem.TryStartDay(1)) { status.text = SaveSystem.LastError; return; }
            resumeRequested = false;
            LoadNamedScene(CampaignScenes.DayScene(1));
        }

        public void AdvanceDay()
        {
            if (IsLoading || Shop == null || !Shop.Session.Report.HasValue ||
                Shop.Session.Report.Value.RestartRequired) return;
            if (Shop.Session.CampaignMode)
            {
                if (Shop.Session.Progress.phase != CampaignDayPhase.Complete) return;
                if (Shop.DayNumber == 7 && Convert.ToString(Shop.Session.Spec.State.campaign.Get("ROUTE", "NONE")) == "NONE")
                { Shop.ShowNotice(Shop.RouteRequiredMessage); return; }
                if (Shop.DayNumber == 9 && Convert.ToString(Shop.Session.Spec.State.campaign.Get("PENDING_END", "NONE")) == "NONE")
                { Shop.ShowNotice(Shop.EndingRequiredMessage); return; }
                if (!SaveCheckpoint()) return;
            }
            if (Shop.DayNumber == GameState.LastDay) { ShowEnding(); return; }
            string scene = CampaignScenes.DayScene(Shop.DayNumber + 1);
            if (!CanLoad(scene)) return;
            if (!SaveSystem.TryStartDay(Shop.DayNumber + 1, Shop.Session.Sanity))
            {
                Shop.ShowNotice(SaveSystem.LastError);
                return;
            }
            resumeRequested = false;
            LoadNamedScene(scene);
        }

        public void ReturnToTitle()
        {
            if (IsLoading) return;
            if (Shop != null && !SaveCheckpoint()) return;
            LoadScreen(SceneFlow.Screen.Title);
        }
        private void OnAttack(DollId doll) { if (Shop?.Session.CampaignMode == true) return; if (Shop != null && !deathHandled) { SaveCheckpoint(); LoopSystem.EndRun(doll); } }
        private void OnRunEnded(DollId? doll)
        {
            if (Shop == null || deathHandled || IsLoading || endingHandled) return;
            deathHandled = true; Shop.SuspendPresentation(); Shop.SetPresentationVisible(false); TimeService.SetPaused(true);
            settingsPanel.SetActive(false); deathPanel.SetActive(true); deathPanel.transform.SetAsLastSibling();
            deathResult.SetActive(false); skipButton.gameObject.SetActive(false);
            SaveCheckpoint();
            string id = SaveSystem.DeathCutscene ?? doll?.ToString() ?? "DEFAULT";
            cutscene.Play(id, () => {
                if (this == null) return;
                skipButton.gameObject.SetActive(false); deathResult.SetActive(true);
                deathText.text = $"밤은 아직 끝나지 않았습니다.\n\n남겨 둔 기록은 사라지지 않아요.\n기록 {NoteSystem.Unlocked.Count}개 · 돌아온 밤 {LoopSystem.DeathCount}회";
                SaveCheckpoint();
            });
            skipButton.gameObject.SetActive(cutscene.CanSkip);
        }
        public void ShowEnding()
        {
            if (endingHandled || Shop == null) return;
            endingHandled = true; Shop.SuspendPresentation(); Shop.SetPresentationVisible(false); TimeService.SetPaused(true);
            SceneFlow.NotifyScreenLoaded(SceneFlow.Screen.Ending);
            SaveSystem.MarkEnding(); SaveCheckpoint();
            settingsPanel.SetActive(false); endingPanel.SetActive(true); endingPanel.transform.SetAsLastSibling();
            endingText.text = $"긴 밤을 지나, 문밖의 아침으로.\n\n작은 친구들의 이야기를 잊지 않을게요.\n\n수집한 기록 {NoteSystem.Unlocked.Count}개 · 돌아온 밤 {LoopSystem.DeathCount}회";
            var authoredEnding = Shop.Session.Spec?.Ending;
            if (authoredEnding != null) endingText.text = authoredEnding.displayName;
        }
        private void ClueAdded(ClueId id)
        {
            if (Shop == null) return;
            Shop.ShowNotice("수선 노트에 새로운 단서를 기록했습니다.");
            // Core may still be finishing the action that discovered this clue; defer disk capture to LateUpdate.
            saveAfterAction = true;
        }
        private bool saveAfterAction;
        private void LateUpdate() { if (saveAfterAction) { saveAfterAction = false; SaveCheckpoint(); } }
        private void TransitionRequested(SceneFlow.Screen screen)
        {
            if (screen == SceneFlow.Screen.Ending) ShowEnding();
            else if (screen == SceneFlow.Screen.Settlement) Shop?.ShowSettlement();
            else LoadScreen(screen);
        }
        public void LoadScreen(SceneFlow.Screen screen)
        {
            if (IsLoading) return;
            string scene = screen == SceneFlow.Screen.Game ? CampaignScenes.DayScene(GameState.CurrentDay)
                : screen == SceneFlow.Screen.Tutorial ? "Tutorial" : "Title";
            LoadNamedScene(scene);
        }
        private bool CanLoad(string scene)
        {
            if (Application.CanStreamedLevelBeLoaded(scene)) return true;
            status.text = "화면을 불러올 수 없습니다. 빌드의 씬 목록을 확인해 주세요.";
            return false;
        }
        private void LoadNamedScene(string scene)
        {
            if (IsLoading || !CanLoad(scene)) return;
            StartCoroutine(LoadScene(scene));
        }
        private IEnumerator LoadScene(string scene)
        {
            IsLoading = true; Shop?.SuspendPresentation(); TimeService.SetPaused(true);
            settingsPanel.SetActive(false); confirmPanel.SetActive(false); deathPanel.SetActive(false); endingPanel.SetActive(false);
            loading.Show(); yield return null;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene); }
            catch (Exception e) { status.text = "화면 전환 실패: " + e.Message; }
            if (operation == null) {
                loading.Hide(); IsLoading = false; Shop?.SetPausedFromFlow(true); yield break;
            }
            while (!operation.isDone) { loading.SetProgress(operation.progress / .9f); yield return null; }
            loading.SetProgress(1); yield return null;
            IsLoading = false; loading.Hide();
            // Attach runs from the destination scene's Start. Pending death must wait until loading is done.
            if (Shop != null && SaveSystem.Screen == SavedScreen.Death && !deathHandled) OnRunEnded(null);
            if (Shop != null && !deathHandled && !endingHandled && !Shop.Session.Report.HasValue) Shop.SetPausedFromFlow(false);
            if (Shop == null) TimeService.SetPaused(false);
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveOnFocusLoss(); }
        private void OnApplicationFocus(bool focused) { if (!focused) SaveOnFocusLoss(); }
        private void SaveOnFocusLoss()
        {
            if (Shop == null || IsLoading) return;
            Shop.SetPausedFromFlow(true); SaveCheckpoint();
        }
        private void OnApplicationQuit() { if (Shop != null && !IsLoading) SaveCheckpoint(); }
        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneFlow.OnTransitionRequested -= TransitionRequested; DollRuleSystem.OnAttack -= OnAttack;
            LoopSystem.OnRunEnded -= OnRunEnded; EndingSystem.OnEscaped -= ShowEnding; NoteSystem.OnClueAdded -= ClueAdded;
            TimeService.SetPaused(false); Instance = null;
        }
    }
}
