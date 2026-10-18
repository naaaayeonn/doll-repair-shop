using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class ButtonWorkGraphic : WorkbenchGraphic
    {
        private ButtonPlacement task;
        private Vector2 moving;
        private bool dragging;
        private float blinkUntil;
        public Vector2 Tray => At(.84f,.48f);
        public Vector2[] Targets => new[] { At(.33f,.54f), At(.52f,.54f) };
        public void Show(ButtonPlacement value, Vector2 position, bool drag, bool blink=false)
        {
            task=value; moving=position; dragging=drag;
            if(blink) blinkUntil=Time.unscaledTime+.15f;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if(task==null) return;
            var size=rectTransform.rect.size;
            var fur=new Color(.67f,.55f,.42f);
            Oval(vh,At(.24f,.77f),new Vector2(size.x*.077f,size.y*.15f),ShopUi.Ink);
            Oval(vh,At(.59f,.77f),new Vector2(size.x*.077f,size.y*.15f),ShopUi.Ink);
            Oval(vh,At(.415f,.46f),new Vector2(size.x*.28f,size.y*.45f),ShopUi.Ink);
            Oval(vh,At(.415f,.47f),new Vector2(size.x*.269f,size.y*.428f),fur);
            // Sparse stitch marks keep the face readable without imported art.
            for(int i=0;i<9;i++) Line(vh,At(.413f,.14f+i*.065f),At(.425f,.15f+i*.065f),2,ShopUi.Wood);
            Oval(vh,At(.422f,.34f),new Vector2(size.x*.085f,size.y*.10f),ShopUi.Paper);
            Oval(vh,At(.422f,.36f),new Vector2(12,9),ShopUi.Rose);
            var targets=Targets;
            for(int i=0;i<targets.Length;i++)
            {
                var p=targets[i];
                bool placed=i<task.Attached || (i==task.Attached && task.Snapped);
                if(placed)
                {
                    ButtonDisc(vh,p,25,ShopUi.Ink);
                    if(i<task.Attached)
                    {
                        Line(vh,p-new Vector2(7,7),p+new Vector2(7,7),3,ShopUi.Paper);
                        Line(vh,p-new Vector2(7,-7),p+new Vector2(7,-7),3,ShopUi.Paper);
                        if(Time.unscaledTime<blinkUntil) Line(vh,p-Vector2.right*19,p+Vector2.right*19,6,fur);
                    }
                }
                else Ring(vh,p,27,1,i==task.Attached?ShopUi.Rose:ShopUi.Wood,3);
                if(i==task.Attached)
                {
                    Ring(vh,p,35,1,new Color(.9f,.83f,.68f,.25f),4);
                    Ring(vh,p,35,task.HoldProgress,ShopUi.Sage,5);
                }
            }
            Line(vh,At(.72f,.12f),At(.72f,.87f),2,new Color(.8f,.8f,.7f,.2f));
            Ring(vh,Tray,40,1,ShopUi.Sage,2);
            if(!task.Finished && !task.Snapped) ButtonDisc(vh,dragging?moving:Tray,25,ShopUi.Ink);
        }
    }
}
