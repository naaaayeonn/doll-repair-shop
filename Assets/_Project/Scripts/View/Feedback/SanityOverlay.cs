using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    // Canvas-space vignette also affects overlay UI, unlike camera post-processing.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SanityOverlay : MaskableGraphic
    {
        private float intensity;
        protected override void Awake() { base.Awake(); raycastTarget=false; }
        public void SetSanity(float ratio)
        {
            float next=Mathf.Clamp01(1-ratio)*.65f;
            if(Mathf.Abs(next-intensity)<.005f) return;
            intensity=next; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r=rectTransform.rect;
            var outer=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMin,r.yMax),new Vector2(r.xMax,r.yMax),new Vector2(r.xMax,r.yMin)};
            for(int i=0;i<4;i++) vh.AddVert(outer[i],new Color(.15f,.035f,.07f,intensity),Vector2.zero);
            for(int i=0;i<4;i++) vh.AddVert(Vector2.Lerp(outer[i],r.center,.32f),new Color(0,0,0,0),Vector2.zero);
            for(int i=0;i<4;i++) { int next=(i+1)%4; vh.AddTriangle(i,next,next+4); vh.AddTriangle(i,next+4,i+4); }
        }
    }
}
