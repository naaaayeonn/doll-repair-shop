using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using DollShop.Core.Spec;
using UnityEditor;
using UnityEngine;

namespace DollShop.Editor
{
    public static class GameSpecImporter
    {
        public const string SourcePath = "Assets/_Project/Spec/game_spec.md";
        public const string OutputPath = "Assets/_Project/Resources/GameSpec";
        public const string DatabasePath = OutputPath + "/GameSpecDatabase.asset";
        public static bool Importing { get; private set; }

        public static string Hash(string text)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }

        [MenuItem("Tools/Import Game Spec")]
        public static void ImportMenu() => Import();

        public static bool Import()
        {
            if (Importing) return false;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("[Game Spec] Play를 끈 뒤 임포트하세요. 실행 중인 데이터는 다음 실행에 반영됩니다."); return false; }
            if (!File.Exists(SourcePath)) { Debug.LogWarning("[Game Spec] 원본이 없습니다: " + SourcePath); return false; }
            Importing = true;
            try
            {
                string source = File.ReadAllText(SourcePath, Encoding.UTF8);
                using (var plan = GameSpecMarkdown.Parse(source))
                {
                    var context = AssetDatabase.LoadMainAssetAtPath(SourcePath);
                    foreach (var diagnostic in plan.diagnostics) Debug.LogWarning(diagnostic.ToString(), context);
                    if (plan.HasErrors)
                    { Debug.LogWarning("[Game Spec] 형식/참조 오류로 임포트를 취소했습니다. 기존 에셋과 참조를 유지합니다.", context); return false; }
                    Directory.CreateDirectory(OutputPath);
                    foreach (var item in plan.definitions) Directory.CreateDirectory(Path.GetDirectoryName(PathFor(item)));
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    // Validate paths before making any changes, including assets owned by another importer.
                    foreach (var item in plan.definitions)
                    {
                        string path = PathFor(item);
                        var existing = AssetDatabase.LoadMainAssetAtPath(path);
                        if (existing != null && existing.GetType() != item.GetType())
                        { Debug.LogWarning("[Game Spec] 다른 타입의 에셋이 경로를 사용합니다: " + path); return false; }
                    }
                    var dbExisting = AssetDatabase.LoadMainAssetAtPath(DatabasePath);
                    if (dbExisting != null && !(dbExisting is GameSpecDatabase))
                    { Debug.LogWarning("[Game Spec] 데이터베이스 경로가 다른 에셋에 사용 중입니다."); return false; }
                    var loaded = new System.Collections.Generic.List<SpecDefinition>();
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (var item in plan.definitions)
                        {
                            string path = PathFor(item);
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            var target = AssetDatabase.LoadAssetAtPath<SpecDefinition>(path);
                            if (target == null) { target = ScriptableObject.CreateInstance(item.GetType()) as SpecDefinition; AssetDatabase.CreateAsset(target, path); }
                            EditorUtility.CopySerialized(item, target); target.name = item.id; target.active = true;
                            EditorUtility.SetDirty(target); loaded.Add(target);
                        }
                        // Removed IDs are retired, never deleted. Reintroducing an ID reuses its original GUID.
                        foreach (string guid in AssetDatabase.FindAssets("t:SpecDefinition", new[] { OutputPath }))
                        {
                            var retired = AssetDatabase.LoadAssetAtPath<SpecDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                            if (retired != null && !loaded.Contains(retired)) { retired.active = false; EditorUtility.SetDirty(retired); }
                        }
                        var db = dbExisting as GameSpecDatabase;
                        if (db == null) { db = ScriptableObject.CreateInstance<GameSpecDatabase>(); AssetDatabase.CreateAsset(db, DatabasePath); }
                        db.sourceHash = Hash(source);
                        db.stats = loaded.OfType<StatDef>().ToArray(); db.events = loaded.OfType<EventDef>().ToArray();
                        db.rules = loaded.OfType<RuleDef>().ToArray(); db.dolls = loaded.OfType<DollDef>().ToArray();
                        db.days = loaded.OfType<DayData>().OrderBy(d => d.day).ToArray(); db.endings = loaded.OfType<EndingDef>().ToArray();
                        db.overview = plan.overview.ToArray(); db.screens = plan.screens.ToArray(); EditorUtility.SetDirty(db);
                    }
                    finally { AssetDatabase.StopAssetEditing(); }
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Game Spec] {plan.tables}개 표 → {loaded.Count}개 정의 + 개요/화면 메타데이터. TBD {plan.tbdCount}개. ID 기준 갱신 완료.", context);
                    if (plan.tbdCount > 0) Debug.LogWarning("[Game Spec] TBD 기본값: 시간 540~1080분, 시간 배율 1.8 (STAT_TIME/STAT_TIME_SPEED 우선), 정신력 100, 이상 확률 25%, 자연 감소 약 1.1667점/게임 1시간. 인형 수선은 기존 작업 유지, 미정 이벤트·수칙·엔딩 조건은 false, 미정 클리어 조건은 전체 수선 완료, 문구/참조는 빈값입니다. (예시) 행은 원문 그대로 임시 데이터로 사용합니다.", context);
                    return true;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Game Spec] 임포트 실패: " + e); return false; }
            finally { Importing = false; }
        }

        public static string PathFor(SpecDefinition item) => OutputPath + "/" + item.GetType().Name + "/" + item.id + ".asset";
    }
}
