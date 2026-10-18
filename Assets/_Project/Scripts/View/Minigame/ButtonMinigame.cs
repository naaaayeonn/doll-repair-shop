using UnityEngine;
using System;
using UnityEngine.EventSystems;

namespace DollShop.View
{
    [RequireComponent(typeof(ButtonWorkGraphic))]
    public sealed class ButtonMinigame : MinigameBase, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField, Min(1)] private float snapRadius = 60;
        [SerializeField, Min(.1f)] private float holdDuration = 1.2f;
        private ButtonWorkGraphic graphic;
        private ButtonPlacement task;
        private int pointer = int.MinValue, holdBeat;
        private bool dragging;
        private Vector2 position;
        public event Action<float,float> OnProgress;
        public float Progress => task?.Progress ?? 0;
        public int Attached => task?.Attached ?? 0;
        public Vector2 Tray => graphic.Tray;
        public Vector2 Target => task.Target;
        public bool IsSnapped => task?.Snapped == true;
        public string Instruction => task == null ? "" : task.Snapped ? "단추를 1.2초 꾹 눌러 고정하세요" : "오른쪽 단추를 빈 눈 자리로 끌어 놓으세요";

        protected override void OnBegin()
        {
            graphic=GetComponent<ButtonWorkGraphic>();
            task=new ButtonPlacement(graphic.Targets,snapRadius,holdDuration);
            pointer=int.MinValue; dragging=false; holdBeat=0; position=graphic.Tray; Redraw();
        }
        protected override void OnAbort() => CancelPointer();
        private void OnDisable() => CancelPointer();
        private void CancelPointer()
        { pointer=int.MinValue; dragging=false; task?.Release(); Redraw(); }
        private Vector2 Local(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,data.position,data.pressEventCamera,out var point);
            return point;
        }
        public void OnPointerDown(PointerEventData data)
        {
            if(!isActiveAndEnabled || !IsRunning || pointer!=int.MinValue || data.button!=PointerEventData.InputButton.Left) return;
            position=Local(data);
            if(task.Snapped)
            { if(!task.Press(position)) return; }
            else
            { if(Vector2.Distance(position,graphic.Tray)>40) return; dragging=true; }
            pointer=data.pointerId; AudioService.Instance?.PlaySfx("tap"); Redraw();
        }
        public void OnDrag(PointerEventData data)
        {
            if(!isActiveAndEnabled || !IsRunning || data.pointerId!=pointer) return;
            position=Local(data);
            if(!dragging) task.MoveHeld(position);
            Redraw();
        }
        public void OnPointerUp(PointerEventData data)
        {
            if(!isActiveAndEnabled || !IsRunning || data.pointerId!=pointer) return;
            if(dragging)
            {
                if(task.Drop(Local(data))) { AudioService.Instance?.PlaySfx("snap"); Haptics.Medium(); }
                else AudioService.Instance?.PlaySfx("error");
            }
            else task.Release();
            pointer=int.MinValue; dragging=false; Redraw();
        }
        protected override void Update()
        {
            base.Update(); if(!IsRunning || task==null) return;
            bool attached=task.Advance(Time.deltaTime);
            if(attached)
            {
                pointer=int.MinValue; AudioService.Instance?.PlaySfx("stitch"); Haptics.Medium();
            }
            int beat=Mathf.FloorToInt(task.HoldProgress*4);
            if(task.Holding && beat!=holdBeat) { AudioService.Instance?.PlaySfx("stitch"); Haptics.Light(); }
            holdBeat=beat; graphic.Show(task,position,dragging,attached);
            Accuracy=task.Accuracy; OnProgress?.Invoke(task.Progress,Accuracy);
            if(task.Finished) Complete();
        }
        private void Redraw()
        { if(graphic!=null) { graphic.Show(task,position,dragging); OnProgress?.Invoke(task.Progress,task.Accuracy); } }
    }
}
