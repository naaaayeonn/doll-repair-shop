using System.IO;
using UnityEditor;
using DollShop.Core.Spec;

namespace DollShop.Editor
{
    [InitializeOnLoad]
    public sealed class GameSpecPostprocessor : AssetPostprocessor
    {
        private static double nextCheck;
        private static string attemptedHash;
        static GameSpecPostprocessor() { EditorApplication.update += Pump; }
        // Root Docs are outside Assets, so AssetPostprocessor callbacks alone cannot observe edits.
        private static void Pump()
        {
            if (GameSpecImporter.Importing || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(GameSpecImporter.SourcePath) || !File.Exists(GameSpecImporter.DecisionsPath)) return;
            try
            {
                string hash = GameSpecImporter.CurrentHash;
                var db = AssetDatabase.LoadAssetAtPath<GameSpecDatabase>(GameSpecImporter.DatabasePath);
                if (hash == attemptedHash || db != null && db.sourceHash == hash) return;
                attemptedHash = hash;
                GameSpecImporter.Import();
            }
            catch (IOException) { /* Writer may still be replacing the document; retry next poll. */ }
        }
    }
}
