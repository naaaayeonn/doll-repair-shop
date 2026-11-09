using UnityEngine;
using UnityEngine.Playables;

namespace DollShop.View
{
    /// <summary>Place in the future 3D scene. Timeline Signal can call Complete for explicit completion.</summary>
    public sealed class DeathCutsceneSource : MonoBehaviour
    {
        [SerializeField] private PlayableDirector director;
        public PlayableDirector Director => director;
        public bool Completed { get; private set; }
        public void Complete() => Completed=true;
        public bool Play()
        {
            Completed=false;
            if(director==null || director.playableAsset==null) return false;
            director.timeUpdateMode=DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode=DirectorWrapMode.None; director.time=0; director.Play(); return true;
        }
        public void Stop() { if(director!=null) director.Stop(); }
    }
}
