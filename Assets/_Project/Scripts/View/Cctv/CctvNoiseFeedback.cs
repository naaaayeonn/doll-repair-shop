using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    [RequireComponent(typeof(RawImage))]
    public sealed class CctvNoiseFeedback : MonoBehaviour
    {
        private Material noise;
        private float pulseUntil;
        public float Strength { get; set; } = .15f;
        private void Awake()
        {
            var image=GetComponent<RawImage>();
            image.texture=Texture2D.whiteTexture; image.raycastTarget=false;
            var shader=Resources.Load<Shader>("CctvNoise");
            if(shader==null) { image.enabled=false; return; }
            noise=new Material(shader); image.material=noise;
        }
        public void Pulse() => pulseUntil=Time.unscaledTime+.15f;
        private void Update()
        { if(noise!=null) noise.SetFloat("_Strength",Time.unscaledTime < pulseUntil ? .95f : Strength); }
        private void OnDestroy() { if(noise!=null) Destroy(noise); }
    }
}
