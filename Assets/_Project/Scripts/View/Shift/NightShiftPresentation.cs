using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private void Refresh()
        {
            if(Session==null || money==null) return;
            money.text=$"수선료  {Session.Money:N0} ₩";
            int minutes=Mathf.FloorToInt(Session.SpecMinute);
            dateLabel.text=$"{DayNumber}일차";
            clock.text=$"{minutes/60%24:00}:{minutes%60:00}";
            sanity.text=$"정신력  {Session.Sanity:0} / {Session.MaxSanity:0}";
            UpdateSanityMeter(Session.Sanity/Session.MaxSanity);
            sanityFill.color=Session.Sanity>40?ShopUi.Sage:ShopUi.Rose;
            orders.text=$"수선 {Session.Completed} / {Session.OrderCount}\n휴식 {Session.Faints} / {Session.FaintLimit}";
            sanityOverlay.SetSanity(Session.Sanity/Session.MaxSanity);
            workshop.SetActive(Session.Room==RoomId.WORKSHOP); showroom.SetActive(Session.Room==RoomId.SHOWROOM);
            front.SetActive(Session.Room==RoomId.FRONT); bedroom.SetActive(Session.Room==RoomId.MYROOM);
            RefreshOrder(); RefreshShelves(); RefreshDeskMonitor(); RefreshStorybook();
            RefreshInteractionAvailability(); RefreshOpeningStory(); RefreshCampaignProgress();
            cctvButton.GetComponentInChildren<TextMeshProUGUI>().text="화면 살펴보기";
            cctvButton.image.color=ShopUi.Paper;
            if(Session.ActiveIncidents==0) warningText.text="";
            AudioService.Instance?.SetTension(Mathf.Clamp01((1-Session.Sanity/Session.MaxSanity)*.6f+Session.ActiveIncidents*.25f));
        }
        private void RefreshOrder()
        {
            var order=Session.Current; bool exists=order!=null;
            noteTitle.text=exists?order.Template.name:"접수된 의뢰 없음";
            noteBody.text=exists?"편지와 사진을 함께 보냈어요.\n천천히 살펴봐 주세요.":"모든 의뢰를 확인했습니다. 영업 종료까지 진열실을 감시해 주세요.";
            steps.text=exists?Checklist(order,false):"영업 종료 시 정산";
            portrait.gameObject.SetActive(exists);
            orderPortrait.gameObject.SetActive(exists);
            if(exists) {
                portrait.Refresh(order.Template.variant,order.ExtraSeam,order.ChangedPose);
                orderPortrait.Refresh(order.Template.variant,false,false);
            }
            accept.interactable=Session.Phase==ShiftPhase.Review && Session.CanAct;
            reject.gameObject.SetActive(!Session.MandatoryOrder);
            reject.interactable=(Session.Phase==ShiftPhase.Review || Session.Phase==ShiftPhase.Repair) && Session.CanAct;
            inspectButton.gameObject.SetActive(exists && (Session.Phase==ShiftPhase.Review || Session.Phase==ShiftPhase.ReadyToPlace));
            bool repairing=exists && Session.Phase==ShiftPhase.Repair;
            hint.text=Session.Phase==ShiftPhase.ReadyToPlace?"수선 완료 · 빈 진열칸에 배치하세요":repairing?"작업 중에도 경고음에 귀 기울이세요":"";
            RefreshRepair();
        }
        private void RefreshShelves()
        {
            for(int i=0;i<Session.Slots.Count;i++)
            {
                var doll=Session.Slots[i];
                shelfPortrait[i].gameObject.SetActive(doll!=null);
                if(doll!=null) shelfPortrait[i].Refresh(doll.Order.Template.variant,false,false,doll.Damaged);
                shelfText[i].text=doll==null?"＋ 빈 자리 · 눌러서 배치":Describe(doll);
                shelfButtons[i].image.color=DesignShelfSlotColor(doll?.IncidentActive==true);
                responseButtons[i].gameObject.SetActive(doll?.IncidentActive==true);
            }
            for(int i=0;i<toolButtons.Length;i++) toolButtons[i].image.color=(int)tool==i?ShopUi.Sage:ShopUi.Paper;
        }
        private string Describe(DisplayDoll doll)
        {
            if(doll.IncidentActive)
            {
                if(doll.Order.Oddity==Oddity.Assault) return "옆 인형을 감는 실 · 가위 필요";
                if(doll.Order.Oddity==Oddity.Fire) return "선반에 연기 · 방염포 필요";
                return doll.ApproachStage>=2?"현관으로 이동해 실로 대응":"자리에서 사라짐 · 실 필요";
            }
            if(doll.SecondsOnShelf>=Session.CollectionSeconds) return doll.Damaged?"파손됨 · 눌러서 반환":"손님 도착 · 눌러서 반환";
            if(doll.Damaged) return "파손됨 · 급여 공제 · 인수 대기";
            if(doll.Resolved) return "대응 완료 · 인수 대기";
            return "정상 진열 · 인수 대기";
        }
        private void RefreshCctv() => RefreshMonitor();
    }
}
