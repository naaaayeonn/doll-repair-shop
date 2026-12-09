using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DollShop.Core
{
    /// <summary>Versioned JSON saves. Title settings never replace the saved run.</summary>
    public static class SaveSystem
    {
        private const int CurrentVersion = 5;
        private static string directory;
        private static ShiftCheckpoint checkpoint;
        private static DayStartCheckpoint dayStart, daySevenStart, lastChoice;
        private static string choiceCheckpointId;
        public static bool HasDayStart => dayStart != null && dayStart.day == GameState.CurrentDay;
        private static SettingsSave settings = new SettingsSave();
        public static SettingsSave Settings => CopySettings(settings);
        public static bool PrologueCompleted { get; private set; } = true;
        public static SavedScreen Screen { get; private set; }
        public static string DeathCutscene { get; private set; }
        public static string LastError { get; private set; }
        public static string DirectoryPath => directory ?? Application.persistentDataPath;
        public static bool HasSave => ReadSave() != null;

        // Tests never access a player's files.
        internal static void UseDirectory(string path)
        {
            directory = path; checkpoint = null; dayStart = daySevenStart = lastChoice = null; choiceCheckpointId = null;
            GameState.SetPersistent(new LoopPersistentData()); GameState.RunCompleted = false; GameState.Campaign = new CampaignState(); settings = new SettingsSave(); PrologueCompleted = true;
            Screen = SavedScreen.Playing; DeathCutscene = null; LastError = null;
        }
        public static void LoadProfile()
        {
            var data = ReadSave();
            if (data == null) return;
            GameState.SetPersistent(new LoopPersistentData { ClearCount = data.loop.clearCount, RunIndex = data.loop.runIndex,
                SeenEndings = data.loop.seenEndings, StoryEvidenceGallery = data.loop.storyEvidenceGallery ?? new List<string>(), UnlockedClues = data.loop.unlockedClues, SeenCutscenes = data.loop.seenCutscenes,
                UnlockedCounters = data.loop.unlockedCounters, DeathCount = data.loop.deathCount, MaxDayReached = data.loop.maxDayReached });
            GameState.RunCompleted = data.run.runCompleted; NoteSystem.LoadFrom(data.loop.unlockedClues);
        }
        public static void LoadSettings()
        {
            settings = ReadSettings(PathFor("settings.json")) ?? ReadSettings(PathFor("settings.bak")) ?? ReadEmbeddedSettings(PathFor("save.json")) ?? ReadEmbeddedSettings(PathFor("save.bak")) ?? new SettingsSave();
            settings = CopySettings(settings);
        }
        public static bool UpdateSettings(float bgm, float sfx, bool haptic)
        {
            settings = CopySettings(new SettingsSave { bgm = bgm, sfx = sfx, haptic = haptic });
            return WriteAtomic("settings", JsonUtility.ToJson(settings));
        }
        public static void Save() => TrySave();
        public static bool TrySave(ShiftSession session = null)
        {
            if (session != null)
            {
                checkpoint = session.Capture();
                if (session.CampaignMode && session.Spec != null) GameState.Campaign = Clone(session.Spec.State.campaign);
                PrologueCompleted = true;
            }
            return WriteAtomic("save", JsonUtility.ToJson(BuildSaveData()));
        }
        public static bool Load()
        {
            var data = ReadSave();
            if (data == null) { LastError = "사용할 수 있는 저장 파일이 없습니다."; return false; }
            ApplySaveData(data); LastError = null; return true;
        }
        public static bool TryRestoreShift(ShiftConfig config, out ShiftSession session)
        {
            session = null;
            if (checkpoint == null) { LastError = "이어갈 업무 스냅샷이 없습니다."; return false; }
            try { session = ShiftSession.Restore(config, checkpoint); return true; }
            catch (ArgumentException e) { LastError = e.Message; return false; }
        }
        public static void NewGame()
        {
            PrologueCompleted = false;
            GameState.StartNewRun();
            NoteSystem.LoadFrom(GameState.Persistent.UnlockedClues); dayStart = daySevenStart = lastChoice = null; choiceCheckpointId = null;
            BeginShift(); EndingSystem.Reset();
        }
        public static void CompletePrologue() { PrologueCompleted = true; }

        public static bool TryStartDay(int day, float? carriedSanity = null)
        {
            var previousCheckpoint = checkpoint;
            var previousDayStart = dayStart; var previousCampaign = Clone(GameState.Campaign);
            var previousScreen = Screen;
            string previousCutscene = DeathCutscene;
            int previousDay = GameState.CurrentDay, previousMaxDay = GameState.Persistent.MaxDayReached;
            bool previousPrologue = PrologueCompleted;
            float previousSanity = GameState.Sanity;
            GameState.SelectDay(day);
            // Q-04: a new day never carries the previous day's depleted sanity.
            GameState.Sanity = DollShop.Core.Spec.GameSpecDatabase.Load()?.Day(day)?.initialSanity ?? 100;
            GameState.Campaign.Set("DAY", day); GameState.Campaign.Set("FLAG_DAY_WORK_CLEARED", false);
            GameState.Campaign.Set("FLAG_STORY_LOCK", false); dayStart = null;
            PrologueCompleted = true;
            BeginShift();
            if (TrySave()) return true;
            checkpoint = previousCheckpoint; dayStart = previousDayStart; GameState.Campaign = previousCampaign;
            Screen = previousScreen;
            DeathCutscene = previousCutscene;
            PrologueCompleted = previousPrologue;
            GameState.SelectDay(previousDay);
            GameState.Persistent.MaxDayReached = previousMaxDay;
            GameState.Sanity = previousSanity;
            return false;
        }

        public static void BeginShift()
        {
            checkpoint = null; Screen = SavedScreen.Playing; DeathCutscene = null;
        }
        public static void MarkDeath(string cutsceneId) { Screen = SavedScreen.Death; DeathCutscene = cutsceneId; }
        public static void MarkEnding() { Screen = SavedScreen.Ending; }
        public static bool HasSeenCutscene(string id) => GameState.Persistent.SeenCutscenes.Contains(id);
        public static void MarkCutsceneSeen(string id)
        {
            if (!string.IsNullOrEmpty(id) && !HasSeenCutscene(id)) GameState.Persistent.SeenCutscenes.Add(id);
        }
        private static T Clone<T>(T value) where T : class => value == null ? null : JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        public static bool CaptureDayStart(ShiftSession session)
        {
            if (session == null || !session.CampaignMode || session.Progress.phase != CampaignDayPhase.Working || session.Elapsed != 0) return false;
            dayStart = new DayStartCheckpoint { day = session.Spec.Day, gold = GameState.Gold, shift = session.Capture() };
            if (dayStart.day == 7) daySevenStart = Clone(dayStart);
            return TrySave(session);
        }
        public static bool CaptureChoiceCheckpoint(string id, ShiftSession session)
        {
            if (string.IsNullOrEmpty(id) || session?.Spec == null) return false;
            lastChoice = new DayStartCheckpoint { day = session.Spec.Day, gold = GameState.Gold, shift = session.Capture() };
            choiceCheckpointId = id; return TrySave(session);
        }
        public static bool TryRetryDay()
        {
            if (!HasDayStart) { LastError = "당일 업무 시작 기록이 없습니다."; return false; }
            var previous = checkpoint; var previousState = Clone(GameState.Campaign);
            var previousScreen = Screen; string previousDeath = DeathCutscene;
            int previousGold = GameState.Gold; float previousSanity = GameState.Sanity;
            checkpoint = Clone(dayStart.shift); GameState.Gold = dayStart.gold; GameState.Sanity = checkpoint.sanity;
            GameState.Campaign = Clone(checkpoint.specState.campaign);
            Screen = SavedScreen.Playing; DeathCutscene = null;
            if (TrySave()) { EndingSystem.Reset(); return true; }
            checkpoint = previous; GameState.Campaign = previousState; Screen = previousScreen; DeathCutscene = previousDeath;
            GameState.Gold = previousGold; GameState.Sanity = previousSanity; return false;
        }
        // Legacy game progress is rejected; its audio/preferences may still seed a new game (Q-13).
        private static SettingsSave ReadEmbeddedSettings(string path)
        {
            try {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (!json.Contains("\"settings\"") || !json.Contains("\"schemaVersion\"")) return null;
                return CopySettings(JsonUtility.FromJson<SaveData>(json)?.settings ?? new SettingsSave());
            } catch { return null; }
        }
        private static string PathFor(string name) => Path.Combine(DirectoryPath, name);
        private static SaveData ReadSave() => ReadSaveFile(PathFor("save.json")) ?? ReadSaveFile(PathFor("save.bak"));
        private static SaveData ReadSaveFile(string path)
        {
            try {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (!json.Contains("\"schemaVersion\"") || !json.Contains("\"run\"") || !json.Contains("\"loop\"")) return null;
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.schemaVersion != CurrentVersion || data.run == null || data.loop == null ||
                    data.run.day < 1 || data.run.day > GameState.LastDay || !Enum.IsDefined(typeof(SavedScreen), data.screen) ||
                    float.IsNaN(data.run.sanity) || float.IsInfinity(data.run.sanity)) return null;
                data.loop.unlockedClues ??= new List<string>(); data.loop.seenCutscenes ??= new List<string>();
                data.loop.unlockedCounters ??= new List<string>(); data.settings = CopySettings(data.settings ?? new SettingsSave());
                data.loop.seenEndings ??= new List<string>(); data.loop.storyEvidenceGallery ??= new List<string>();
                if (data.loop.clearCount < 0 || data.loop.runIndex < 1 || data.run.campaign == null) return null;
                // JsonUtility materializes null classes as empty objects. Presence flags distinguish absent checkpoints.
                if (!data.hasDayStart) data.dayStart = null;
                if (!data.hasDaySevenStart) data.daySevenStart = null;
                if (!data.hasLastChoice) data.lastChoice = null;
                if (data.hasDayStart && data.dayStart == null || data.hasDaySevenStart && data.daySevenStart == null || data.hasLastChoice && data.lastChoice == null) return null;
                foreach (var start in new[] { data.dayStart, data.daySevenStart, data.lastChoice }) {
                    if (start == null) continue;
                    if (start.day < 1 || start.day > GameState.LastDay || start.gold < 0 || start.shift == null) return null;
                    ShiftSession.Restore(JsonUtility.FromJson<ShiftConfig>(start.shift.config), start.shift);
                }
                if (!data.hasShift) data.shift = null;
                if (data.hasShift && data.shift == null) return null;
                if (data.shift != null) ShiftSession.Restore(JsonUtility.FromJson<ShiftConfig>(data.shift.config), data.shift);
                return data;
            } catch { return null; }
        }
        private static SettingsSave ReadSettings(string path)
        {
            try {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (!json.Contains("\"bgm\"") || !json.Contains("\"sfx\"") || !json.Contains("\"haptic\"")) return null;
                return CopySettings(JsonUtility.FromJson<SettingsSave>(json));
            } catch { return null; }
        }
        private static SettingsSave CopySettings(SettingsSave source) => new SettingsSave {
            bgm = FiniteVolume(source.bgm), sfx = FiniteVolume(source.sfx), haptic = source.haptic
        };
        private static float FiniteVolume(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Mathf.Clamp01(value);
        private static bool WriteAtomic(string name, string json)
        {
            string target = PathFor(name + ".json"), backup = PathFor(name + ".bak"), temp = PathFor(name + ".tmp");
            try {
                Directory.CreateDirectory(DirectoryPath);
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                if (File.Exists(target)) {
                    bool valid = name == "save" ? ReadSaveFile(target) != null : ReadSettings(target) != null;
                    File.Replace(temp, target, valid ? backup : null);
                } else { File.Move(temp, target); File.Copy(target, backup, true); }
                LastError = null; return true;
            } catch (Exception e) { LastError = "저장하지 못했습니다: " + e.Message; return false; }
        }
        private static SaveData BuildSaveData()
        {
            var p = GameState.Persistent;
            var data = new SaveData { schemaVersion = CurrentVersion, settings = CopySettings(settings),
                shift = checkpoint, hasShift = checkpoint != null, screen = Screen, deathCutscene = DeathCutscene,
                dayStart = dayStart, daySevenStart = daySevenStart, lastChoice = lastChoice, choiceCheckpointId = choiceCheckpointId,
                hasDayStart = dayStart != null, hasDaySevenStart = daySevenStart != null, hasLastChoice = lastChoice != null };
            data.loop.unlockedClues = new List<string>(p.UnlockedClues);
            data.loop.seenCutscenes = new List<string>(p.SeenCutscenes);
            data.loop.unlockedCounters = new List<string>(p.UnlockedCounters);
            data.loop.storyEvidenceGallery = new List<string>(p.StoryEvidenceGallery);
            data.loop.clearCount = p.ClearCount; data.loop.runIndex = p.RunIndex; data.loop.seenEndings = new List<string>(p.SeenEndings);
            data.run.campaign = Clone(GameState.Campaign); data.run.runCompleted = GameState.RunCompleted;
            data.loop.deathCount = p.DeathCount; data.loop.maxDayReached = p.MaxDayReached;
            data.run.prologueCompleted = PrologueCompleted;
            data.run.day = GameState.CurrentDay; data.run.gold = GameState.Gold;
            data.run.sanity = checkpoint?.sanity ?? GameState.Sanity; data.run.faintCount = checkpoint?.faints ?? GameState.FaintCount;
            data.run.tick = GameState.CurrentTick; data.run.ordersDone = checkpoint?.completed ?? GameState.OrdersDone;
            return data;
        }
        private static void ApplySaveData(SaveData data)
        {
            GameState.SetPersistent(new LoopPersistentData { UnlockedClues = data.loop.unlockedClues,
                ClearCount = data.loop.clearCount, RunIndex = data.loop.runIndex, SeenEndings = data.loop.seenEndings, StoryEvidenceGallery = data.loop.storyEvidenceGallery ?? new List<string>(),
                DeathCount = data.loop.deathCount, SeenCutscenes = data.loop.seenCutscenes,
                MaxDayReached = data.loop.maxDayReached, UnlockedCounters = data.loop.unlockedCounters });
            PrologueCompleted = data.run.prologueCompleted;
            GameState.Campaign = Clone(data.run.campaign); GameState.RunCompleted = data.run.runCompleted;
            dayStart = Clone(data.dayStart); daySevenStart = Clone(data.daySevenStart); lastChoice = Clone(data.lastChoice); choiceCheckpointId = data.choiceCheckpointId;
            GameState.CurrentDay = data.run.day; GameState.Gold = data.run.gold; GameState.Sanity = data.run.sanity;
            GameState.FaintCount = data.run.faintCount; GameState.CurrentTick = data.run.tick; GameState.OrdersDone = data.run.ordersDone;
            NoteSystem.LoadFrom(data.loop.unlockedClues); checkpoint = data.shift; Screen = data.screen; DeathCutscene = data.deathCutscene;
            settings = ReadSettings(PathFor("settings.json")) ?? ReadSettings(PathFor("settings.bak")) ?? data.settings;
            EndingSystem.Reset();
        }
    }
}
