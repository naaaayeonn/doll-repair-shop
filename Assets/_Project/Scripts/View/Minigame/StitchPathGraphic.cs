using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StitchPathGraphic : MaskableGraphic
    {
        public Vector2[] Points { get; private set; }
        private float progress;
        private bool error;
        public void Generate()
        {
            var controls = new[] { new Vector2(.09f,.42f), new Vector2(.2f,.63f), new Vector2(.32f,.7f),
                new Vector2(.44f,.48f), new Vector2(.56f,.3f), new Vector2(.68f,.35f), new Vector2(.8f,.61f), new Vector2(.91f,.56f) };
            Rect rect = rectTransform.rect; Points = new Vector2[113];
            for (int i = 0; i < Points.Length; i++)
            {
                float t = (float)i / (Points.Length - 1) * (controls.Length - 1);
                int k = Mathf.Min(controls.Length - 2, (int)t); float u = t - k;
                Vector2 a = controls[Mathf.Max(0,k-1)], b = controls[k], c = controls[k+1], d = controls[Mathf.Min(controls.Length-1,k+2)];
                Vector2 p = .5f * (2*b + (-a+c)*u + (2*a-5*b+4*c-d)*u*u + (-a+3*b-3*c+d)*u*u*u);
                Points[i] = rect.min + Vector2.Scale(p, rect.size);
            }
            SetVerticesDirty();
        }
        public void Show(float value, bool outside) { progress = value; error = outside; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (Points == null) return;
            int sewn = Mathf.FloorToInt(progress * (Points.Length - 1));
            for (int i = 1; i < Points.Length; i++)
            {
                if (i <= sewn) Segment(vh, Points[i-1], Points[i], 5, error ? new Color(.7f,.2f,.22f) : new Color(.39f,.5f,.4f));
                else if (i % 4 < 2) Segment(vh, Points[i-1], Points[i], 2, new Color(.37f,.28f,.25f,.55f));
            }
            Vector2 start = Points[Mathf.Min(sewn, Points.Length-1)];
            Segment(vh, start-Vector2.right*8, start+Vector2.right*8, 14, new Color(.74f,.35f,.35f));
        }
        private static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 n = new Vector2(-(b-a).y,(b-a).x).normalized * width * .5f;
            int i = vh.currentVertCount;
            vh.AddVert(a-n,tint,Vector2.zero); vh.AddVert(a+n,tint,Vector2.zero);
            vh.AddVert(b+n,tint,Vector2.zero); vh.AddVert(b-n,tint,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2); vh.AddTriangle(i,i+2,i+3);
        }
    }
}
