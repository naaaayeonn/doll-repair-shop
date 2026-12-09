using System;
using UnityEngine;
using UnityEngine.Video;

namespace DollShop.View
{
    [CreateAssetMenu(menuName="DollShop/Presentation/Death Cutscenes")]
    public sealed class DeathCutsceneCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string id = "DEFAULT";
            [Tooltip("Optional additive scene in Build Settings. Include a DeathCutsceneSource in its roots.")]
            public string sceneName;
            public VideoClip video;
            public bool allowSkip = true;
            [Min(1)] public float timeoutSeconds = 120;
        }
        public Entry[] entries = Array.Empty<Entry>();
        public Entry Find(string id)
        {
            Entry fallback=null;
            foreach(var entry in entries) {
                if(entry==null) continue;
                if(entry.id==id) return entry;
                if(entry.id=="DEFAULT") fallback=entry;
            }
            return fallback;
        }
    }
}
