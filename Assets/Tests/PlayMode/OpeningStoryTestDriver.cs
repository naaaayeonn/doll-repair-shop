using System;
using System.Collections;
using System.Collections.Generic;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace DollShop.PlayTests
{
    public static class OpeningStoryTestDriver
    {
        public static void Click(string name)
        {
            var button=GameObject.Find(name).GetComponent<Button>();Assert.IsTrue(button.IsInteractable(),name);Canvas.ForceUpdateCanvases();
            var rect=button.GetComponent<RectTransform>();var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);Assert.IsNotEmpty(hits,name);
            Assert.AreSame(button.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),name+" covered by "+hits[0].gameObject.name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
        public static IEnumerator Drain(NightShiftController shop,Func<StoryNodeDef,int> choose=null,string stopAt=null)
        {
            int guard=0;
            while(shop.Session.Story?.Refresh()==true) {
                if(shop.Session.Story.Node.id==stopAt)yield break;
                Assert.Less(guard++,100);yield return null;
                var node=shop.Session.Story.Node;Click(node.choices.Length>0?"StoryChoice"+(choose?.Invoke(node)??0):"StoryNext");
            }
            yield return null;
        }
        public static IEnumerator BeginWork(NightShiftController shop)
        {
            if(shop.Session.Story!=null)yield return Drain(shop);else shop.ContinueCampaignProgress();
            Assert.AreEqual(CampaignDayPhase.Manual,shop.Session.Progress.phase);shop.ContinueCampaignProgress();yield return null;
            var book=shop.Rulebook;for(int i=0;i<book.PageCount;i++){book.Scroll.verticalNormalizedPosition=0;book.Turn(1);}book.Confirm();
            Assert.AreEqual(CampaignDayPhase.Working,shop.Session.Progress.phase);yield return null;
        }
    }
}
