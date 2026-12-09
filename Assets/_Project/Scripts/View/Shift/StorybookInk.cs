using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    // Small ink marks stay crisp at every canvas scale; illustrations remain raster assets.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StorybookInk : MaskableGraphic
    {
        public enum Drawing { Paper, Seam, Camera }
        public Drawing Kind;
        public int Room;
        protected override void Awake() { base.Awake(); raycastTarget=false; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(Kind==Drawing.Paper)
            {
                for(int i=0;i<18;i++) Line(vh,new Vector2(.05f,.07f+i*.049f),new Vector2(.95f,.07f+i*.049f),.001f,new Color(.55f,.38f,.23f,.15f));
                for(int i=0;i<130;i++) {
                    float x=Mathf.Repeat(i*.618034f,1), y=Mathf.Repeat(i*.414214f,1);
                    Line(vh,new Vector2(x,y),new Vector2(x+.003f,y+.001f),.001f,new Color(.5f,.32f,.2f,.09f));
                }
                Line(vh,new Vector2(.04f,.025f),new Vector2(.96f,.025f),.002f,new Color(.55f,.38f,.23f,.25f));
            }
            else if(Kind==Drawing.Seam)
            {
                for(int i=0;i<7;i++) {
                    float x=.40f+i*.029f, y=.39f-i*.016f;
                    Line(vh,new Vector2(x,y),new Vector2(x+.024f,y-.032f),.0035f,ShopUi.Wood);
                }
            }
            else
            {
                var ink=new Color(.27f,.29f,.28f,.6f);
                Line(vh,new Vector2(.05f,.25f),new Vector2(.93f,.25f),.015f,ink);
                Line(vh,new Vector2(.12f,.28f),new Vector2(.12f,.9f),.012f,ink);
                Line(vh,new Vector2(.12f,.28f),new Vector2(.03f,.03f),.01f,ink);
                Line(vh,new Vector2(.12f,.28f),new Vector2(.98f,.28f),.01f,ink);
                if(Room==0) {
                    Box(vh,.26f,.53f,.44f,.31f,ink);
                    Line(vh,new Vector2(.48f,.53f),new Vector2(.48f,.84f),.012f,ink);
                    Line(vh,new Vector2(.26f,.68f),new Vector2(.70f,.68f),.012f,ink);
                    Box(vh,.20f,.22f,.65f,.11f,ink);
                    Line(vh,new Vector2(.25f,.22f),new Vector2(.22f,.05f),.022f,ink);
                    Line(vh,new Vector2(.78f,.22f),new Vector2(.83f,.05f),.022f,ink);
                } else if(Room==2) {
                    Box(vh,.20f,.55f,.24f,.3f,ink);
                    Box(vh,.25f,.27f,.6f,.24f,ink);
                    Box(vh,.31f,.38f,.16f,.10f,ink);
                    Line(vh,new Vector2(.27f,.27f),new Vector2(.27f,.16f),.02f,ink);
                    Line(vh,new Vector2(.82f,.27f),new Vector2(.82f,.16f),.02f,ink);
                } else if(Room==3) {
                    Line(vh,new Vector2(.38f,.28f),new Vector2(.38f,.88f),.014f,ink);
                    Line(vh,new Vector2(.38f,.88f),new Vector2(.76f,.88f),.014f,ink);
                    Line(vh,new Vector2(.76f,.88f),new Vector2(.76f,.28f),.014f,ink);
                } else {
                    for(int j=0;j<3;j++) Line(vh,new Vector2(.17f,.4f+j*.19f),new Vector2(.92f,.4f+j*.19f),.025f,ink);
                    for(int j=0;j<4;j++) Line(vh,new Vector2(.21f+j*.22f,.4f),new Vector2(.21f+j*.22f,.89f),.012f,ink);
                }
                for(int i=0;i<22;i++) Line(vh,new Vector2(0,i/22f),new Vector2(1,i/22f),.002f,new Color(.92f,.95f,.86f,.09f));
            }
        }
        private void Box(VertexHelper vh,float x,float y,float w,float h,Color ink)
        {
            Line(vh,new Vector2(x,y),new Vector2(x+w,y),.012f,ink);
            Line(vh,new Vector2(x,y+h),new Vector2(x+w,y+h),.012f,ink);
            Line(vh,new Vector2(x,y),new Vector2(x,y+h),.012f,ink);
            Line(vh,new Vector2(x+w,y),new Vector2(x+w,y+h),.012f,ink);
        }
        private void Line(VertexHelper vh,Vector2 from,Vector2 to,float width,Color shade)
        {
            Rect r=rectTransform.rect; Vector2 a=r.min+Vector2.Scale(from,r.size), b=r.min+Vector2.Scale(to,r.size);
            Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*(width*r.height*.5f);
            int start=vh.currentVertCount;
            vh.AddVert(a-n,shade,Vector2.zero); vh.AddVert(a+n,shade,Vector2.zero);
            vh.AddVert(b+n,shade,Vector2.zero); vh.AddVert(b-n,shade,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start+2,start+3,start);
        }
    }
}
