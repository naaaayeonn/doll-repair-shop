using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private CctvRoomFeed surveillance;
        private Text cameraStamp, cameraRoomLabel;
        private Button showroomChannel, frontChannel, workshopChannel, bedroomChannel;
        private GameObject illustratedFeed;
        private RawImage illustratedBackdrop;
        private DollPortrait illustratedDoll;

        private void BuildMonitor()
        {
            cctv=Modal("CctvModal");
            var shell=ui.Panel("MonitorHousing",cctv.transform,.045f,.055f,.91f,.89f,new Color(.43f,.47f,.41f),true);
            ui.Panel("TopBevel",shell.transform,.007f,.95f,.986f,.042f,new Color(.7f,.7f,.58f));
            ui.Panel("BottomBevel",shell.transform,.007f,.008f,.986f,.047f,new Color(.24f,.28f,.24f));
            ui.Label("ModelNumber",shell.transform,"NIGHT WATCH   /   CAM-02",.035f,.892f,.72f,.069f,20,ShopUi.Paper);
            ui.Button("CloseCctv",shell.transform,"닫기 ×",.865f,.895f,.10f,.062f,CloseCctv);
            var bezel=ui.Panel("ScreenBezel",shell.transform,.032f,.158f,.748f,.725f,new Color(.06f,.075f,.065f),true);
            var image=ShopUi.Box("LiveCameraFeed",bezel.transform,.018f,.025f,.964f,.95f).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;
            surveillance=image.gameObject.AddComponent<CctvRoomFeed>(); surveillance.Bind(image,Session);
            illustratedFeed=ui.Panel("IllustratedCamera",image.transform,0,0,1,1,new Color(.56f,.57f,.51f)).gameObject;
            illustratedBackdrop=ui.Art("CameraBackdrop",illustratedFeed.transform,"workshop",0,0,1,1);
            illustratedBackdrop.color=new Color(.65f,.69f,.64f);
            var ink=ShopUi.Box("CameraLines",illustratedFeed.transform,0,0,1,1).gameObject.AddComponent<StorybookInk>(); ink.Kind=StorybookInk.Drawing.Camera;
            illustratedDoll=ShopUi.Box("CameraFriend",illustratedFeed.transform,.37f,.13f,.26f,.48f).gameObject.AddComponent<DollPortrait>();
            illustratedDoll.color=new Color(.64f,.67f,.61f);
            cameraNoise=ShopUi.Box("SignalNoise",image.transform,0,0,1,1).gameObject.AddComponent<CctvNoiseFeedback>();
            // Glass highlights and dark edges give the flat feed a recessed CRT face.
            ui.Panel("GlassTop",image.transform,0,.976f,1,.024f,new Color(.76f,.86f,.7f,.15f));
            ui.Panel("GlassBottom",image.transform,0,0,1,.035f,new Color(0,0,0,.45f));
            ui.Panel("GlassLeft",image.transform,0,0,.025f,1,new Color(0,0,0,.35f));
            ui.Panel("GlassRight",image.transform,.975f,0,.025f,1,new Color(0,0,0,.35f));
            cameraStamp=ui.Label("CameraTimestamp",image.transform,"",.045f,.84f,.91f,.12f,19,ShopUi.Paper);
            cameraRoomLabel=ui.Label("CameraRoom",image.transform,"",.045f,.035f,.91f,.10f,20,ShopUi.Paper);
            ui.Label("ChannelLabel",shell.transform,"CHANNEL",.80f,.775f,.17f,.09f,17,ShopUi.Paper,TextAnchor.MiddleCenter);
            workshopChannel=ui.Button("CameraWorkshop",shell.transform,"01  수선실",.80f,.68f,.17f,.085f,()=>SwitchCamera(RoomId.WORKSHOP));
            showroomChannel=ui.Button("CameraShowroom",shell.transform,"02  진열실",.80f,.575f,.17f,.085f,()=>SwitchCamera(RoomId.SHOWROOM));
            bedroomChannel=ui.Button("CameraBedroom",shell.transform,"03  내 방",.80f,.47f,.17f,.085f,()=>SwitchCamera(RoomId.MYROOM));
            frontChannel=ui.Button("CameraFront",shell.transform,"04  현관",.80f,.365f,.17f,.085f,()=>SwitchCamera(RoomId.FRONT));
            for(int i=0;i<7;i++) ui.Panel("SpeakerSlit",shell.transform,.815f,.205f+i*.022f,.14f,.006f,new Color(.2f,.24f,.2f));
            var led=ui.Panel("PowerLED",shell.transform,.818f,.119f,.013f,.022f,ShopUi.Sage);
            ui.Label("Power",shell.transform,"POWER",.843f,.092f,.115f,.06f,13,ShopUi.Paper);
            cctvStatus=ui.Label("FeedStatus",shell.transform,"",.035f,.057f,.735f,.093f,16,ShopUi.Paper);
            cameraView=cctv.AddComponent<CctvView>(); cameraView.Bind(Session,RefreshCctv);
            cctv.SetActive(false);
        }
        private void RefreshMonitor()
        {
            if(!cctv.activeSelf) return;
            cameraNoise.Strength=.09f+(1-Session.Sanity/Session.MaxSanity)*.3f;
            int totalSeconds=22*3600+Mathf.FloorToInt(Session.Elapsed/Session.Duration*8*3600);
            cameraStamp.text=$"● REC     DAY 01        {totalSeconds/3600%24:00}:{totalSeconds/60%60:00}:{totalSeconds%60:00}";
            bool drawn=cameraRoom==RoomId.WORKSHOP || cameraRoom==RoomId.MYROOM;
            illustratedFeed.SetActive(drawn);
            illustratedBackdrop.gameObject.SetActive(cameraRoom==RoomId.WORKSHOP);
            var order=Session.Current;
            illustratedDoll.gameObject.SetActive(cameraRoom==RoomId.WORKSHOP?order!=null && !order.CameraMismatch:order?.CameraMismatch==true);
            if(order!=null) illustratedDoll.Refresh(order.Template.variant,false,false);
            cameraRoomLabel.text=cameraRoom==RoomId.SHOWROOM?"CAM 02 / 진열실":cameraRoom==RoomId.FRONT?"CAM 04 / 현관":cameraRoom==RoomId.WORKSHOP?"CAM 01 / 수선실":"CAM 03 / 내 방";
            workshopChannel.image.color=cameraRoom==RoomId.WORKSHOP?ShopUi.Sage:ShopUi.Paper;
            bedroomChannel.image.color=cameraRoom==RoomId.MYROOM?ShopUi.Sage:ShopUi.Paper;
            cctvStatus.text=Session.ActiveIncidents>0?$"감지된 이상 징후 {Session.ActiveIncidents}건  ·  현장에서 직접 대응하세요":"감시 중  ·  시간과 정신력은 계속 소모됩니다";
            showroomChannel.image.color=cameraRoom==RoomId.SHOWROOM?ShopUi.Sage:ShopUi.Paper;
            frontChannel.image.color=cameraRoom==RoomId.FRONT?ShopUi.Sage:ShopUi.Paper;
            surveillance.Refresh(cameraRoom==RoomId.FRONT?RoomId.FRONT:RoomId.SHOWROOM);
        }
    }
}
