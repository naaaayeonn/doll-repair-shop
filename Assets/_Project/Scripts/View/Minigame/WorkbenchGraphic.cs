using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>Small, texture-free drawing primitives shared by the repair surfaces.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public abstract class WorkbenchGraphic : MaskableGraphic
    {
        protected Vector2 At(float x, float y) => rectTransform.rect.min + Vector2.Scale(new Vector2(x, y), rectTransform.rect.size);
        protected static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 n = new Vector2(-(b-a).y, (b-a).x).normalized * width * .5f;
            int i = vh.currentVertCount;
            vh.AddVert(a-n, tint, Vector2.zero); vh.AddVert(a+n, tint, Vector2.zero);
            vh.AddVert(b+n, tint, Vector2.zero); vh.AddVert(b-n, tint, Vector2.zero);
            vh.AddTriangle(i, i+1, i+2); vh.AddTriangle(i, i+2, i+3);
        }
        protected static void Oval(VertexHelper vh, Vector2 p, Vector2 size, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(p, tint, Vector2.zero);
            const int segments = 48;
            for (int j = 0; j <= segments; j++)
            {
                float a = j * Mathf.PI * 2 / segments;
                vh.AddVert(p + Vector2.Scale(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), size), tint, Vector2.zero);
                if (j > 0) vh.AddTriangle(start, start+j, start+j+1);
            }
        }
        protected static void Ring(VertexHelper vh, Vector2 p, float radius, float progress, Color tint, float width=3)
        {
            int count = Mathf.CeilToInt(64 * progress);
            for (int j=0; j<count; j++)
            {
                float a = Mathf.PI*.5f - j*Mathf.PI*2/64, b = Mathf.PI*.5f - Mathf.Min(j+1,64*progress)*Mathf.PI*2/64;
                Line(vh, p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,
                    p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius, width, tint);
            }
        }
        protected static void ButtonDisc(VertexHelper vh, Vector2 p, float radius, Color tint)
        {
            Oval(vh, p+new Vector2(2,-3), Vector2.one*(radius+2), new Color(0,0,0,.35f));
            Oval(vh, p, Vector2.one*radius, tint);
            Ring(vh, p, radius*.78f, 1, new Color(.85f,.78f,.6f,.6f), 2);
            for(int x=-1; x<=1; x+=2) for(int y=-1; y<=1; y+=2)
                Oval(vh, p+new Vector2(x,y)*radius*.26f, Vector2.one*radius*.1f, ShopUi.Ink);
        }
    }
}
