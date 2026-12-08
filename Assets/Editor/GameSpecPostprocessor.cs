using System.IO;
using System.Linq;
using DollShop.Core.Spec;
using UnityEditor;

namespace DollShop.Editor
{
    [InitializeOnLoad]
    public sealed class GameSpecPostprocessor : AssetPostprocessor
    {
        private static bool queued, forceQueued;
        static GameSpecPostprocessor() { Queue(); }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (GameSpecImporter.Importing) return;
            if (deleted.Contains(GameSpecImporter.SourcePath) || movedFrom.Contains(GameSpecImporter.SourcePath))
                UnityEngine.Debug.LogWarning("[Game Spec] 원본 명세서가 삭제되거나 이동되었습니다. 기존 에셋은 유지합니다. 원본 위치: " + GameSpecImporter.SourcePath);
            if (imported.Contains(GameSpecImporter.SourcePath) || moved.Contains(GameSpecImporter.SourcePath)) Queue(true);
        }
        private static void Queue(bool force = false)
        {
            forceQueued |= force;
            if (queued) return;
            queued = true;
            EditorApplication.update += Pump;
        }
        private static void Pump()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Pump; queued = false;
            bool force = forceQueued; forceQueued = false;
            if (!File.Exists(GameSpecImporter.SourcePath)) return;
            var database = AssetDatabase.LoadAssetAtPath<GameSpecDatabase>(GameSpecImporter.DatabasePath);
            if (force || database == null || database.sourceHash != GameSpecImporter.Hash(File.ReadAllText(GameSpecImporter.SourcePath))) GameSpecImporter.Import();
        }
    }
}
