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
        public static string SourcePath => Path.GetFullPath(Path.Combine(Application.dataPath, "../docs/spec/game_spec.md"));
        public static string DecisionsPath => Path.Combine(Path.GetDirectoryName(SourcePath), "decisions.md");
        public static string CurrentHash => Hash(File.ReadAllText(SourcePath) + "\n" + File.ReadAllText(DecisionsPath));
        public const string OutputPath = "Assets/_Project/Resources/GameSpec";
        public const string DatabasePath = OutputPath + "/GameSpecDatabase.asset";
        public static bool Importing { get; private set; }

        public static string Hash(string text)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }

        [MenuItem("Tools/Import Game Spec")]
        public static void ImportMenu() => Import();

        public static bool Import(string sourceOverride = null, string decisionsOverride = null)
        {
            if (Importing) return false;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            { Debug.LogWarning("[Game Spec] Play를 끈 뒤 임포트하세요. 실행 중인 데이터는 다음 실행에 반영됩니다."); return false; }
            if (!File.Exists(SourcePath) || !File.Exists(DecisionsPath)) { Debug.LogWarning("[Game Spec] 원본이 없습니다: " + SourcePath); return false; }
            Importing = true;
            try
            {
                string source = sourceOverride ?? File.ReadAllText(SourcePath, Encoding.UTF8);
                string decisions = decisionsOverride ?? File.ReadAllText(DecisionsPath, Encoding.UTF8);
                using (var plan = GameSpecMarkdown.Parse(source, decisions))
                {
                    // Docs are external files, not Unity assets. Only use an Assets-relative path for log context.
                    var context = AssetDatabase.LoadMainAssetAtPath(DatabasePath);
                    foreach (var diagnostic in plan.diagnostics) Debug.LogFormat(LogType.Warning, LogOption.NoStacktrace, context, "{0}", diagnostic);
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
                            EditorUtility.CopySerialized(item, target); target.name = item.id;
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
                        db.sourceHash = Hash(source + "\n" + decisions); db.campaignSpec = plan.campaignSpec;
                        db.flags = plan.flags.ToArray(); db.choices = plan.choices.ToArray();
                        db.unlocks = plan.unlocks.ToArray(); db.stateFields = plan.stateFields.ToArray();
                        db.stats = loaded.OfType<StatDef>().ToArray(); db.events = loaded.OfType<EventDef>().ToArray();
                        db.rules = loaded.OfType<RuleDef>().ToArray(); db.dolls = loaded.OfType<DollDef>().ToArray();
                        db.days = loaded.OfType<DayData>().OrderBy(d => d.day).ToArray(); db.endings = loaded.OfType<EndingDef>().ToArray();
                        db.overview = plan.overview.ToArray(); db.screens = plan.screens.ToArray(); EditorUtility.SetDirty(db);
                    }
                    finally { AssetDatabase.StopAssetEditing(); }
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[Game Spec] {plan.tables}개 표 → {loaded.Count}개 정의 + 개요/화면 메타데이터. TBD {plan.tbdCount}개. ID 기준 갱신 완료.", context);
                    if (plan.tbdCount > 0) Debug.LogWarning("[Game Spec] TBD는 임시 기본값/빈값으로 보존합니다. EV_RULE 피해/시간 TBD는 0(미확정), 상세는 docs/spec/tbd_list.md를 확인하세요. decisions.md 보정이 우선합니다.", context);
                    return true;
                }
            }
            catch (Exception e) { Debug.LogWarning("[Game Spec] 임포트 실패: " + e); return false; }
            finally { Importing = false; }
        }

        public static string PathFor(SpecDefinition item) => OutputPath + "/" + item.GetType().Name + "/" + item.id + ".asset";
    }
}
