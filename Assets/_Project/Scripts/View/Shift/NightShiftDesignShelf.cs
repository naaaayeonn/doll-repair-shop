using TMPro;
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
            if(ReferenceSprite("Showroom")==null) return false;
            designShelf=true;
            var parent=showroom.transform;
            ReferenceArt(parent, "Showroom", 0, 0, 1920, 1080);
            ui.Label("RoomName",parent,"진열실",.30f,.93f,.40f,.025f,25,ShopUi.Paper,TextAnchor.MiddleCenter);

            var stage = ShopUi.Box("DesignShelfStage", parent, 0, 0, 1, 1);

            shelfButtons=new Button[6]; responseButtons=new Button[6];
            shelfText=new TextMeshProUGUI[6]; shelfPortrait=new DollPortrait[6];
            for(int i=0;i<6;i++)
            {
                int index=i;
                // Figma's 1920x1080 frame has three 1540x225 row areas at
                // (190,120), (190,385), (190,650). Split each row into two slots.
                float x=(195+(i%2)*765)/1920f;
                float y=1-(134+(i/2)*264+210)/1080f;
                var cell=ShopUi.Box("ShelfCell_"+i,stage,x,y,738f/1920f,210f/1080f);
                shelfButtons[i]=ui.Button("ShelfSlot_"+i,cell,"",0,0,1,1,
                    ()=>Shelf(index),DesignShelfSlotColor(false));
                shelfButtons[i].GetComponent<Outline>().enabled=false;
                var doll=ShopUi.Box("Doll",shelfButtons[i].transform,.20f,.02f,.43f,.96f);
                shelfPortrait[i]=doll.gameObject.AddComponent<DollPortrait>();
                var number=ui.Panel("SlotNumber",cell,.025f,.72f,.11f,.25f,
                    new Color(.18f,.10f,.07f,.85f),true);
                ui.Label("Number",number.transform,(i+1).ToString(),0,0,1,1,15,ShopUi.Paper,TextAnchor.MiddleCenter);
                ui.Panel("StateBacking",cell,.005f,.01f,.99f,.15f,new Color(.18f,.10f,.07f,.88f));
                shelfText[i]=ui.Label("State",cell,"빈 자리",.015f,.01f,.97f,.15f,
                    14,ShopUi.Paper,TextAnchor.MiddleCenter);
                responseButtons[i]=ui.Button("Respond_"+i,cell,"대응",.72f,.22f,.26f,.34f,
                    ()=>Respond(index),ShopUi.Rose);
                responseButtons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize=16;
            }

            toolButtons=new Button[3];
            toolButtons[0]=ui.Button("ToolThread",parent,"실 · 접근 묶기",.24f,.080f,.16f,.045f,()=>SelectTool(ResponseTool.Thread));
            toolButtons[1]=ui.Button("ToolScissors",parent,"가위 · 감긴 실 끊기",.42f,.080f,.16f,.045f,()=>SelectTool(ResponseTool.Scissors));
            toolButtons[2]=ui.Button("ToolBlanket",parent,"방염포 · 불 덮기",.60f,.080f,.16f,.045f,()=>SelectTool(ResponseTool.Blanket));
            return true;
        }

        private Color DesignShelfSlotColor(bool incident)
        {
            if(designShelf) return incident?new Color(.8f,.26f,.20f,.38f):new Color(.86f,.77f,.62f,.10f);
            return incident?new Color(.80f,.58f,.48f):new Color(.86f,.77f,.62f);
        }
    }
}
