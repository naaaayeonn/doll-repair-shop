using DollShop.Core;
using DollShop.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DollShop.Editor
{
    public static class W5ProjectTools
    {
        [MenuItem("Doll Shop/W5/Open Title")]
        public static void OpenTitle()
        {
            if(EditorApplication.isPlaying) { Debug.LogWarning("Stop Play Mode before opening Title."); return; }
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
        }
        [MenuItem("Doll Shop/W5/Preview Death (Play Mode)")]
        public static void PreviewDeath() { if(Ready()) LoopSystem.EndRun(DollId.RABBIT); }
        [MenuItem("Doll Shop/W5/Preview Ending (Play Mode)")]
        public static void PreviewEnding() { if(Ready()) GameFlowController.Instance.ShowEnding(); }
        private static bool Ready()
        {
            if(Application.isPlaying && GameFlowController.Instance!=null && GameFlowController.Instance.Shop!=null) return true;
            Debug.LogWarning("Enter Play Mode in Shop_Main first."); return false;
        }
    }
}
