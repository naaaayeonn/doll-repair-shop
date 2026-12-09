using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private CctvRoomFeed surveillance;
        private TextMeshProUGUI cameraStamp, cameraRoomLabel;
        private Button showroomChannel, frontChannel, workshopChannel, bedroomChannel;
        private GameObject illustratedFeed;
        private RawImage illustratedBackdrop;
        private DollPortrait illustratedDoll;
        private RectTransform cameraBezel;

        private void BuildMonitor()
        {
            var veil = ui.Panel("CctvModal", safe, 0, 0, 1, 1, new Color(.15f, .10f, .07f, .33f));
            veil.raycastTarget = true;
            cctv = veil.gameObject;
            ReferenceArt(veil.transform, "CameraGrid", 130, 0, 1705, 1080);
            var bezel = ui.Panel("ScreenBezel", veil.transform, 0, 0, 1, 1, new Color(.06f, .075f, .065f));
            cameraBezel = (RectTransform)bezel.transform;
            PlaceCameraTile(cameraBezel, 0);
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
            cameraStamp=ui.Label("CameraTimestamp",image.transform,"",.57f,.84f,.40f,.12f,21,ShopUi.Paper,TextAnchor.MiddleRight);
            cameraRoomLabel=ui.Label("CameraRoom",image.transform,"",.045f,.035f,.91f,.10f,20,ShopUi.Paper);
            workshopChannel = CameraTile("CameraWorkshop", "01  수선실", RoomId.WORKSHOP, 0);
            showroomChannel = CameraTile("CameraShowroom", "02  진열실", RoomId.SHOWROOM, 1);
            bedroomChannel = CameraTile("CameraBedroom", "03  내 방", RoomId.MYROOM, 2);
            frontChannel = CameraTile("CameraFront", "04  현관", RoomId.FRONT, 3);
            var close = ui.Button("CloseCctv", veil.transform, "", 0, 0, 1, 1, CloseCctv);
            SetReferenceRect(close.transform, 1747, 36, 81, 66);
            MakeHitArea(close);
            var statusBacking = ui.Panel("FeedStatusBacking", veil.transform, .24f, .020f, .52f, .05f,
                new Color(.10f, .17f, .22f, .97f), true);
            cctvStatus = ui.Label("FeedStatus", statusBacking.transform, "", .02f, 0, .96f, 1, 22,
                Color.white, TextAnchor.MiddleCenter);
            cameraView=cctv.AddComponent<CctvView>(); cameraView.Bind(Session,RefreshCctv);
            cctv.SetActive(false);
        }
        private Button CameraTile(string name, string label, RoomId room, int index)
        {
            var button = ui.Button(name, cctv.transform, "", 0, 0, 1, 1, () => SwitchCamera(room));
            PlaceCameraTile(button.transform, index);
            MakeHitArea(button);
            ui.Label("ChannelName", button.transform, label, .03f, .82f, .58f, .15f, 25, Color.white);
            return button;
        }

        private static void PlaceCameraTile(Transform tile, int index)
        {
            SetReferenceRect(tile, index % 2 == 0 ? 151 : 999, index < 2 ? 101 : 550, 809, 429);
        }

        private void RefreshMonitor()
        {
            if(!cctv.activeSelf) return;
            int tile = cameraRoom == RoomId.WORKSHOP ? 0 : cameraRoom == RoomId.SHOWROOM ? 1 : cameraRoom == RoomId.MYROOM ? 2 : 3;
            PlaceCameraTile(cameraBezel, tile);
            cameraNoise.Strength=.09f+(1-Session.Sanity/Session.MaxSanity)*.3f;
            int totalSeconds=22*3600+Mathf.FloorToInt(Session.Elapsed/Session.Duration*8*3600);
            cameraStamp.text=$"● REC  {totalSeconds/3600%24:00}:{totalSeconds/60%60:00}:{totalSeconds%60:00}";
            bool drawn=cameraRoom==RoomId.WORKSHOP || cameraRoom==RoomId.MYROOM;
            illustratedFeed.SetActive(drawn);
            illustratedBackdrop.gameObject.SetActive(cameraRoom==RoomId.WORKSHOP);
            var order=Session.Current;
            illustratedDoll.gameObject.SetActive(cameraRoom==RoomId.WORKSHOP?order!=null && !order.CameraMismatch:order?.CameraMismatch==true);
            if(order!=null) illustratedDoll.Refresh(order.Template.variant,false,false);
            cameraRoomLabel.text=cameraRoom==RoomId.SHOWROOM?"CAM 02 / 진열실":cameraRoom==RoomId.FRONT?"CAM 04 / 현관":cameraRoom==RoomId.WORKSHOP?"CAM 01 / 수선실":"CAM 03 / 내 방";
            workshopChannel.image.color=cameraRoom==RoomId.WORKSHOP ? new Color(.40f,.63f,.90f,.12f) : Color.clear;
            bedroomChannel.image.color=cameraRoom==RoomId.MYROOM ? new Color(.40f,.63f,.90f,.12f) : Color.clear;
            cctvStatus.text=Session.ActiveIncidents>0?$"감지된 이상 징후 {Session.ActiveIncidents}건  ·  현장에서 직접 대응하세요":"감시 중  ·  시간과 정신력은 계속 소모됩니다";
            showroomChannel.image.color=cameraRoom==RoomId.SHOWROOM ? new Color(.40f,.63f,.90f,.12f) : Color.clear;
            frontChannel.image.color=cameraRoom==RoomId.FRONT ? new Color(.40f,.63f,.90f,.12f) : Color.clear;
            surveillance.Refresh(cameraRoom==RoomId.FRONT?RoomId.FRONT:RoomId.SHOWROOM);
        }
    }
}
