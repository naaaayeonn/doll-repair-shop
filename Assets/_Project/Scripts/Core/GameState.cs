using System.Collections.Generic;
using UnityEngine;

namespace DollShop.Core
{
    /// <summary>
    /// 게임의 단일 진실 공급원(Single Source of Truth).
    /// 현재 Day·골드·정신력·RunId를 한 곳에서 조회한다.
    /// 직접 수정은 각 System을 통해서만 한다.
    /// </summary>
    public static class GameState
    {
        public const int LastDay = 10;

        public static void SelectDay(int day)
        {
            if (day < 1 || day > LastDay) throw new System.ArgumentOutOfRangeException(nameof(day));
            CurrentDay = day;
            Persistent.MaxDayReached = System.Math.Max(Persistent.MaxDayReached, day);
        }

        // ── Run-Scoped (루프 시 초기화) ─────────────────────
        public static CampaignState Campaign { get; internal set; } = new CampaignState();
        public static bool RunCompleted { get; internal set; }
        public static int   CurrentDay   { get; internal set; } = 1;
        public static int   Gold         { get; internal set; } = 0;
        public static float Sanity       { get; internal set; } = 100f;
        public static int   FaintCount   { get; internal set; } = 0;
        public static int   OrdersDone   { get; internal set; } = 0;
        public static int   CurrentTick  { get; internal set; } = 0;

        // ── Loop-Persistent (루프 후에도 유지) ──────────────
        public static LoopPersistentData Persistent { get; private set; } = new LoopPersistentData();

        // ── 식별자 ──────────────────────────────────────────
        public static System.Guid RunId { get; private set; } = System.Guid.NewGuid();

        internal static void StartNewRun()
        {
            if (RunCompleted) Persistent.RunIndex++;
            RunCompleted = false; Campaign = new CampaignState();
            Campaign.Set("META_CLEAR_COUNT", Persistent.ClearCount); Campaign.Set("RUN_INDEX", Persistent.RunIndex);
            CurrentDay  = 1;
            Gold        = 0;
            Sanity      = 100f;
            FaintCount  = 0;
            OrdersDone  = 0;
            CurrentTick = 0;
            RunId       = System.Guid.NewGuid();
        }

        internal static void SetPersistent(LoopPersistentData data)
        {
            Persistent = data;
        }
    }

    /// <summary>루프를 넘어 유지되는 데이터. 플레이어의 "지식"이다.</summary>
    [System.Serializable]
    public class LoopPersistentData
    {
        public List<string> UnlockedClues    = new List<string>();
        public List<string> SeenCutscenes    = new List<string>();
        public int ClearCount;
        public int RunIndex = 1;
        public List<string> SeenEndings = new List<string>();
        public List<string> StoryEvidenceGallery = new List<string>();
        public int          DeathCount       = 0;
        public int          MaxDayReached    = 0;
        // 인형별 대응법 해금 (UI 힌트용)
        public List<string> UnlockedCounters = new List<string>();
    }
}
