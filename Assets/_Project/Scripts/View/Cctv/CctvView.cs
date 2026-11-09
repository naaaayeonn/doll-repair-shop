using System;
using DollShop.Core;
using UnityEngine;

namespace DollShop.View
{
    /// <summary>Owns observation lifetime. Closing, disabling and destroying all clear the Core watch state.</summary>
    public sealed class CctvView : MonoBehaviour
    {
        private ShiftSession session;
        private Action render;
        public RoomId CurrentRoom { get; private set; } = RoomId.SHOWROOM;
        public bool IsOpen { get; private set; }
        public void Bind(ShiftSession value,Action redraw)
        {
            if(session!=null) session.OnChanged-=Refresh;
            session=value; render=redraw;
            if(session!=null) session.OnChanged+=Refresh;
        }
        public void Open()
        {
            if(session==null || !session.CanAct) return;
            IsOpen=true; gameObject.SetActive(true); session.Watch(CurrentRoom); Refresh();
        }
        public void Close()
        {
            IsOpen=false;
            if(session?.WatchedRoom!=null) session.Watch(null);
            gameObject.SetActive(false);
        }
        public void SwitchTab(string roomId)
        { if(Enum.TryParse(roomId,out RoomId room)) SwitchTab(room); }
        public void SwitchTab(RoomId room)
        {
            if(!Enum.IsDefined(typeof(RoomId),room)) return;
            CurrentRoom=room; if(IsOpen) session.Watch(room); Refresh();
        }
        private void Refresh() { if(IsOpen) render?.Invoke(); }
        private void OnDisable() { if(IsOpen) Close(); }
        private void OnDestroy()
        {
            if(session!=null) { session.OnChanged-=Refresh; if(IsOpen) session.Watch(null); }
            session=null; render=null;
        }
    }
}
