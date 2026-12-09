using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace DollShop.View
{
    // Fixed art direction, reusable layout primitives. Coordinates are normalized within the parent.
    public sealed class ShopUi
    {
        public static readonly Color Paper = new Color(1f,.92f,.79f);
        public static readonly Color Ink = new Color(.34f,.23f,.19f);
        public static readonly Color Rose = new Color(.80f,.49f,.45f);
        public static readonly Color Sage = new Color(.63f,.71f,.49f);
        public static readonly Color Wood = new Color(.55f,.36f,.26f);
        private static Sprite softPanel;
        public static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false); rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero;
            return rect;
        }
        public static RectTransform Box(string name,Transform parent,float x,float y,float w,float h)
            => Rect(name,parent,new Vector2(x,y),new Vector2(x+w,y+h));
        public Image Panel(string name,Transform parent,float x,float y,float w,float h,Color color,bool border=false)
        {
            var rect=Box(name,parent,x,y,w,h); var image=rect.gameObject.AddComponent<Image>(); image.color=color; image.raycastTarget=false;
            if(border) {
                image.sprite=SoftPanel(); image.type=Image.Type.Sliced;
                var edge=rect.gameObject.AddComponent<Outline>(); edge.effectColor=new Color(.36f,.23f,.18f,.85f); edge.effectDistance=new Vector2(2,-2);
            }
            return image;
        }
        private static Sprite SoftPanel()
        {
            if(softPanel!=null) return softPanel;
            const int size=64; var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.name="Soft paper corners"; texture.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float dx=Mathf.Max(13-x,x-50), dy=Mathf.Max(13-y,y-50);
                float distance=new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dy)).magnitude;
                texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(13-distance)));
            }
            texture.Apply(); softPanel=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));
            return softPanel;
        }
        public RawImage Art(string name,Transform parent,string resource,float x,float y,float w,float h,bool fit=false)
        {
            var rect=Box(name,parent,x,y,w,h); var image=rect.gameObject.AddComponent<RawImage>();
            image.texture=(resource=="workshop" ? DesignUiAssets.Texture(DesignUiAsset.Background) : null)
                ?? Resources.Load<Texture2D>("Storybook/"+resource); image.raycastTarget=false;
            if(fit && image.texture!=null) {
                var aspect=rect.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio=(float)image.texture.width/image.texture.height;
            }
            return image;
        }
        public TextMeshProUGUI Label(string name,Transform parent,string value,float x,float y,float w,float h,int size=22,Color? color=null,TextAnchor align=TextAnchor.MiddleLeft, FontRoleKind role=FontRoleKind.Body)
        {
            var rect=Box(name,parent,x,y,w,h); var text=rect.gameObject.AddComponent<TextMeshProUGUI>();
            FontRole.Assign(text, role);
            text.text=value; text.fontSize=size; text.color=color??Ink; text.alignment=Alignment(align); text.raycastTarget=false;
            text.textWrappingMode=TextWrappingModes.Normal; text.overflowMode=TextOverflowModes.Truncate; text.richText=true;
            return text;
        }
        private static TextAlignmentOptions Alignment(TextAnchor anchor) => anchor switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            _ => TextAlignmentOptions.BottomRight
        };

        public Button Button(string name,Transform parent,string label,float x,float y,float w,float h,UnityAction action,Color? color=null)
        {
            var image=Panel(name,parent,x,y,w,h,color??Paper,true); image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            var colors=button.colors; colors.highlightedColor=new Color(1,.91f,.83f); colors.pressedColor=new Color(.75f,.7f,.65f);
            colors.disabledColor=new Color(.6f,.6f,.6f,.6f); button.colors=colors;
            Label("Caption",image.transform,label,.03f,.04f,.94f,.92f,20,null,TextAnchor.MiddleCenter);
            button.onClick.AddListener(()=>AudioService.Instance?.PlaySfx("tap"));
            if(action!=null) button.onClick.AddListener(action);
            return button;
        }
    }
}
