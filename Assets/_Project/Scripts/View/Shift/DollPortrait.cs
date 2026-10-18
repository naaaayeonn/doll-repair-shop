using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>Model portraits with storybook art and the original mesh as missing-asset fallbacks.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DollPortrait : MaskableGraphic
    {
        public bool Rabbit = true, Blood, Watching, Broken;
        private string variant;
        private float look;
        private Texture2D artwork;
        private StorybookInk detail;
        public override Texture mainTexture => artwork!=null?artwork:base.mainTexture;

        protected override void Awake()
        {
            base.Awake(); raycastTarget=false;
            if(variant==null) variant=Rabbit?"RABBIT":"BEAR";
            LoadArt();
        }
        private void LoadArt()
        {
            artwork=Resources.Load<Texture2D>("DollPortraits/"+variant.ToLowerInvariant())
                ?? (Rabbit ? DesignUiAssets.Texture(DesignUiAsset.Rabbit) : null)
                ?? Resources.Load<Texture2D>("Storybook/"+(Rabbit?"rabbit":"bear"));
            SetMaterialDirty();
        }
        private void Update()
        {
            if(!Watching || artwork!=null) return;
            look=Mathf.Sin(Time.unscaledTime*.8f)*.015f; SetVerticesDirty();
        }
        public void Refresh(bool rabbit,bool blood,bool watching,bool broken=false)
        {
            Refresh(rabbit?"RABBIT":"BEAR",blood,watching,broken);
        }
        public void Refresh(string dollVariant,bool blood,bool watching,bool broken=false)
        {
            string nextVariant=string.IsNullOrWhiteSpace(dollVariant)?"RABBIT":dollVariant.Trim().ToUpperInvariant();
            bool changed=variant!=nextVariant; variant=nextVariant; Rabbit=variant=="RABBIT";
            Blood=blood; Watching=watching; Broken=broken;
            if(changed || artwork==null) LoadArt();
            if(detail==null) {
                detail=ShopUi.Box("FabricDetails",transform,0,0,1,1).gameObject.AddComponent<StorybookInk>();
                detail.Kind=StorybookInk.Drawing.Seam;
            }
            detail.gameObject.SetActive(blood || broken);
            transform.localRotation=Quaternion.Euler(0,0,watching?-4:0);
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(artwork!=null)
            {
                var r=GetPixelAdjustedRect(); float aspect=(float)artwork.width/artwork.height;
                if(r.width/r.height>aspect) { float width=r.height*aspect; r.x+=(r.width-width)*.5f; r.width=width; }
                else { float height=r.width/aspect; r.y+=(r.height-height)*.5f; r.height=height; }
                vh.AddVert(new Vector3(r.xMin,r.yMin),color,new Vector2(0,0));
                vh.AddVert(new Vector3(r.xMin,r.yMax),color,new Vector2(0,1));
                vh.AddVert(new Vector3(r.xMax,r.yMax),color,new Vector2(1,1));
                vh.AddVert(new Vector3(r.xMax,r.yMin),color,new Vector2(1,0));
                vh.AddTriangle(0,1,2); vh.AddTriangle(2,3,0); return;
            }
            Color dark=ShopUi.Ink, skin=Rabbit?new Color(.86f,.78f,.64f):new Color(.66f,.49f,.35f), pink=new Color(.73f,.47f,.45f);
            Ellipse(vh,.5f,.085f,.34f,.045f,new Color(0,0,0,.22f));
            if(Rabbit) { Part(vh,.36f,.83f,.075f,.17f,skin); Part(vh,.65f,.82f,.075f,.16f,skin); Ellipse(vh,.36f,.83f,.045f,.13f,pink); Ellipse(vh,.65f,.82f,.045f,.12f,pink); }
            else { Part(vh,.3f,.78f,.11f,.105f,skin); Part(vh,.7f,.78f,.11f,.105f,skin); }
            Part(vh,.5f,.35f,.21f,.25f,skin);
            Part(vh,.25f,.36f,.08f,.15f,skin); Part(vh,.75f,.36f,.08f,.15f,skin);
            Part(vh,.35f,.14f,.12f,.09f,skin); Part(vh,.65f,.14f,.12f,.09f,skin);
            Ellipse(vh,.35f,.14f,.075f,.05f,pink); Ellipse(vh,.65f,.14f,.075f,.05f,pink);
            Part(vh,.5f,.65f,.225f,.21f,skin);
            Ellipse(vh,.5f,.56f,.085f,.06f,new Color(.92f,.83f,.7f));
            Ellipse(vh,.405f+look,.66f,.027f,.032f,dark); Ellipse(vh,.595f+look,.66f,.027f,.032f,dark);
            Ellipse(vh,.398f+look,.67f,.006f,.008f,Color.white); Ellipse(vh,.588f+look,.67f,.006f,.008f,Color.white);
            Ellipse(vh,.5f,.59f,.023f,.02f,pink); Ellipse(vh,.5f,.55f,.003f,.018f,dark);
            for(int i=0;i<8;i++) Ellipse(vh,.5f+(i%2==0?.009f:-.009f),.23f+i*.033f,.012f,.003f,dark);
            if(Blood) for(int i=0;i<4;i++) Ellipse(vh,.61f,.6f-i*.025f,.009f,.02f,new Color(.5f,.12f,.16f));
            if(Broken) { Ellipse(vh,.75f,.4f,.055f,.06f,ShopUi.Paper); Ellipse(vh,.79f,.46f,.04f,.045f,ShopUi.Paper); }
        }
        private void Part(VertexHelper vh,float x,float y,float rx,float ry,Color color)
        { Ellipse(vh,x,y,rx+.007f,ry+.007f,ShopUi.Ink); Ellipse(vh,x,y,rx,ry,color); }
        private void Ellipse(VertexHelper vh,float x,float y,float rx,float ry,Color color)
        {
            Rect r=rectTransform.rect; int start=vh.currentVertCount;
            vh.AddVert(r.min+Vector2.Scale(new Vector2(x,y),r.size),color,Vector2.zero);
            const int segments=32;
            for(int i=0;i<=segments;i++)
            {
                float angle=i*Mathf.PI*2/segments;
                vh.AddVert(r.min+Vector2.Scale(new Vector2(x+Mathf.Cos(angle)*rx,y+Mathf.Sin(angle)*ry),r.size),color,Vector2.zero);
                if(i>0) vh.AddTriangle(start,start+i,start+i+1);
            }
        }
    }
}
