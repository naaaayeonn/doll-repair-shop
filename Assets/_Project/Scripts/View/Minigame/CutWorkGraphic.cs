using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class CutWorkGraphic : WorkbenchGraphic
    {
        public Vector2[] Points { get; private set; }
        private float progress, jaw;
        private Vector2 scissors, tangent=Vector2.right;
        private bool error;
        public void Generate()
        {
            Points=new Vector2[97];
            for(int i=0;i<Points.Length;i++)
            {
                float t=(float)i/(Points.Length-1);
                Points[i]=At(.10f+.80f*t,.46f+Mathf.Sin(t*Mathf.PI*2)*.18f);
            }
            scissors=Points[0]; progress=0; SetVerticesDirty();
        }
        public void Show(float value,Vector2 position,bool invalid,float distance)
        {
            if((position-scissors).sqrMagnitude>1) tangent=(position-scissors).normalized;
            scissors=position; progress=value; error=invalid; jaw=distance*.12f; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if(Points==null) return;
            for(int row=0;row<18;row++) Line(vh,At(.025f,row/18f),At(.975f,row/18f),1,new Color(.8f,.69f,.52f,.1f));
            for(int col=0;col<30;col++) Line(vh,At(col/30f,.025f),At(col/30f,.975f),1,new Color(.8f,.69f,.52f,.06f));
            int cut=Mathf.FloorToInt(progress*(Points.Length-1));
            for(int i=1;i<Points.Length;i++)
            {
                // Separation exposes the dark backing; finished edges remain visible.
                if(i<=cut)
                {
                    Line(vh,Points[i-1],Points[i],10,new Color(.06f,.08f,.07f));
                    Line(vh,Points[i-1]+Vector2.up*6,Points[i]+Vector2.up*6,2,ShopUi.Paper);
                }
                else if(i%4<2) Line(vh,Points[i-1],Points[i],3,ShopUi.Paper);
            }
            Ring(vh,Points[0],14,1,ShopUi.Rose);
            Ring(vh,Points[Points.Length-1],12,1,ShopUi.Sage);
            Vector2 n=new Vector2(-tangent.y,tangent.x);
            float gap=8+Mathf.Abs(Mathf.Sin(jaw))*13;
            Color metal=error?ShopUi.Rose:new Color(.73f,.78f,.75f);
            Line(vh,scissors-tangent*18-n*8,scissors+tangent*29+n*gap,7,metal);
            Line(vh,scissors-tangent*18+n*8,scissors+tangent*29-n*gap,7,metal);
            Ring(vh,scissors-tangent*30-n*14,12,1,ShopUi.Rose,6);
            Ring(vh,scissors-tangent*30+n*14,12,1,ShopUi.Rose,6);
            Oval(vh,scissors,Vector2.one*4,ShopUi.Ink);
            for(int i=0;i<Mathf.Min(cut,8);i++)
            {
                float t=Mathf.Repeat(jaw*.07f+i*.127f,1);
                Vector2 p=scissors-new Vector2(18+i*9,t*45+12);
                Line(vh,p,p+new Vector2(5,-3),2,new Color(.8f,.73f,.6f,1-t));
            }
        }
    }
}
