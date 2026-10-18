using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private bool designShelf;

        private bool BuildDesignShowroom()
        {
            if(DesignUiAssets.Texture(DesignUiAsset.DisplayShelf)==null) return false;
            designShelf=true;
            var parent=showroom.transform;
            ui.Panel("Wall",parent,0,0,1,1,new Color(.21f,.15f,.12f,.92f));
            ui.Label("RoomName",parent,"02   진열실",.025f,.9f,.25f,.08f,25,ShopUi.Paper);
            ui.Label("ShelfInstructions",parent,"빈 칸을 눌러 배치  ·  인수 대기 후 클릭해 반환",
                .30f,.9f,.67f,.08f,19,ShopUi.Paper,TextAnchor.MiddleRight);

            var bounds=ShopUi.Box("DesignShelfBounds",parent,.01f,.085f,.98f,.81f);
            var stage=ShopUi.Box("DesignShelfStage",bounds,0,0,1,1);
            var aspect=stage.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio=1920f/1080f;
            DesignUiAssets.Art(stage,"DesignDisplayShelf",DesignUiAsset.DisplayShelf,0,0,1,1);

            shelfButtons=new Button[6]; responseButtons=new Button[6];
            shelfText=new Text[6]; shelfPortrait=new DollPortrait[6];
            for(int i=0;i<6;i++)
            {
                int index=i;
                // Figma's 1920x1080 frame has three 1540x225 row areas at
                // (190,120), (190,385), (190,650). Split each row into two slots.
                float x=(190+(i%2)*780)/1920f;
                float y=1-(120+(i/2)*265+225)/1080f;
                var cell=ShopUi.Box("ShelfCell_"+i,stage,x,y,760f/1920f,225f/1080f);
                shelfButtons[i]=ui.Button("ShelfSlot_"+i,cell,"",0,0,1,1,
                    ()=>Shelf(index),DesignShelfSlotColor(false));
                shelfButtons[i].GetComponent<Outline>().enabled=false;
                var doll=ShopUi.Box("Doll",shelfButtons[i].transform,.20f,.02f,.43f,.96f);
                shelfPortrait[i]=doll.gameObject.AddComponent<DollPortrait>();
                var number=ui.Panel("SlotNumber",cell,.025f,.72f,.11f,.25f,
                    new Color(.18f,.10f,.07f,.85f),true);
                ui.Label("Number",number.transform,(i+1).ToString(),0,0,1,1,15,ShopUi.Paper,TextAnchor.MiddleCenter);
                ui.Panel("StateBacking",cell,.005f,-.17f,.99f,.20f,new Color(.18f,.10f,.07f,.88f));
                shelfText[i]=ui.Label("State",cell,"빈 자리",.015f,-.17f,.97f,.20f,
                    14,ShopUi.Paper,TextAnchor.MiddleCenter);
                responseButtons[i]=ui.Button("Respond_"+i,cell,"대응",.72f,.22f,.26f,.34f,
                    ()=>Respond(index),ShopUi.Rose);
                responseButtons[i].GetComponentInChildren<Text>().fontSize=16;
            }

            toolButtons=new Button[3];
            toolButtons[0]=ui.Button("ToolThread",parent,"실 · 접근 묶기",.035f,.012f,.29f,.07f,()=>SelectTool(ResponseTool.Thread));
            toolButtons[1]=ui.Button("ToolScissors",parent,"가위 · 감긴 실 끊기",.355f,.012f,.29f,.07f,()=>SelectTool(ResponseTool.Scissors));
            toolButtons[2]=ui.Button("ToolBlanket",parent,"방염포 · 불 덮기",.675f,.012f,.29f,.07f,()=>SelectTool(ResponseTool.Blanket));
            return true;
        }

        private Color DesignShelfSlotColor(bool incident)
        {
            if(designShelf) return incident?new Color(.8f,.26f,.20f,.38f):new Color(.86f,.77f,.62f,.10f);
            return incident?new Color(.80f,.58f,.48f):new Color(.86f,.77f,.62f);
        }
    }
}
