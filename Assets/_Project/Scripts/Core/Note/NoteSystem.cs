using System;
using System.Collections.Generic;

namespace DollShop.Core
{
    public static class NoteSystem
    {
        public static float Completion { get; private set; }
        public static IReadOnlyList<ClueId> Unlocked => unlocked.AsReadOnly();
        public static IReadOnlyList<ClueTableSO.Entry> Entries => Array.AsReadOnly(table?.entries ?? Array.Empty<ClueTableSO.Entry>());
        public static event Action<ClueId> OnClueAdded;
        public static event Action OnNoteCompleted;
        private static readonly List<ClueId> unlocked = new List<ClueId>();
        private static ClueTableSO table;
        public static void Initialize(ClueTableSO value)
        {
            table = value;
            DollRuleSystem.OnClueEmitted -= OnRuleClue;
            DollRuleSystem.OnClueEmitted += OnRuleClue;
            LoadFrom(new List<string>(GameState.Persistent.UnlockedClues));
        }
        private static void OnRuleClue(ClueInfo clue) => Discover(clue.Doll, clue.Channel);
        public static bool IsUnlocked(string id) => unlocked.Contains(new ClueId(id));
        public static bool Discover(DollId doll, ClueChannel channel)
        {
            foreach (var entry in Entries)
                if (entry.dollId == doll.ToString() && entry.channel == channel.ToString()) return TryAddClue(new ClueId(entry.clueId));
            return false;
        }
        public static void LoadFrom(List<string> saved)
        {
            var copy = saved == null ? new List<string>() : new List<string>(saved);
            unlocked.Clear(); GameState.Persistent.UnlockedClues.Clear();
            foreach (string id in copy) {
                if (string.IsNullOrEmpty(id) || IsUnlocked(id)) continue;
                if (table != null && table.GetEntry(id) == null) continue;
                unlocked.Add(new ClueId(id)); GameState.Persistent.UnlockedClues.Add(id);
            }
            Recalculate();
        }
        public static bool TryAddClue(ClueId id)
        {
            if (id.IsEmpty || table == null || table.GetEntry(id.ToString()) == null || IsUnlocked(id.ToString())) return false;
            bool wasComplete = Completion >= 1;
            unlocked.Add(id); GameState.Persistent.UnlockedClues.Add(id.ToString());
            Recalculate(); OnClueAdded?.Invoke(id);
            if (!wasComplete && Completion >= 1) OnNoteCompleted?.Invoke();
            return true;
        }
        private static void Recalculate() => Completion = Entries.Count == 0 ? 0 : Math.Min(1f, (float)unlocked.Count / Entries.Count);
    }
}
