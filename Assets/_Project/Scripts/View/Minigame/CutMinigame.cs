using UnityEngine;
using System;
using UnityEngine.EventSystems;

namespace DollShop.View
{
    [RequireComponent(typeof(CutWorkGraphic))]
    public sealed class CutMinigame : MinigameBase, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField, Min(1)] private float minSpeed=400, maxSpeed=900, tolerance=26;
        private CutWorkGraphic graphic;
        private CutTrace trace;
        private int pointer=int.MinValue, soundStep;
        private Vector2 previous;
        private float distance;
        public event Action<float,float> OnProgress;
        public Vector2[] PathPoints => graphic.Points;
        public float Speed => trace?.Speed ?? 0;
        public CutFeedback Feedback => trace?.Feedback ?? CutFeedback.Ready;
        public float Progress => trace?.Progress ?? 0;
        public string Instruction => Feedback == CutFeedback.TooFast ? "너무 빠릅니다 · 조금 천천히" :
            Feedback == CutFeedback.TooSlow ? "천이 씹힙니다 · 조금 빠르게" :
            Feedback == CutFeedback.OffPath ? "점선에서 벗어났습니다" : "빨간 시작점에서 점선을 따라 일정하게 자르세요";
        protected override void OnBegin()
        {
            graphic=GetComponent<CutWorkGraphic>(); graphic.Generate();
            trace=new CutTrace(graphic.Points,tolerance,minSpeed,maxSpeed);
            pointer=int.MinValue; soundStep=0; distance=0; OnProgress?.Invoke(0,100);
        }
        protected override void OnAbort() => CancelPointer();
        private void OnDisable() => CancelPointer();
        private void CancelPointer() { pointer=int.MinValue; trace?.End(); }
        private Vector2 Local(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,data.position,data.pressEventCamera,out var point);
            return point;
        }
        public void OnPointerDown(PointerEventData data)
        {
            if(!isActiveAndEnabled || !IsRunning || pointer!=int.MinValue || data.button!=PointerEventData.InputButton.Left) return;
            previous=Local(data);
            if(trace.Begin(previous,Time.unscaledTimeAsDouble)) pointer=data.pointerId;
        }
        public void OnDrag(PointerEventData data)
        {
            if(!isActiveAndEnabled || !IsRunning || pointer!=data.pointerId) return;
            var point=Local(data); trace.Move(point,Time.unscaledTimeAsDouble);
            distance+=Vector2.Distance(previous,point); previous=point;
            graphic.Show(trace.Progress,point,trace.Feedback!=CutFeedback.Cutting,distance);
            int beat=Mathf.FloorToInt(distance/45);
            if(beat>soundStep) { soundStep=beat; AudioService.Instance?.PlaySfx("cut"); Haptics.Light(); }
            Accuracy=trace.Accuracy; OnProgress?.Invoke(trace.Progress,Accuracy);
            if(trace.Progress>=1) { pointer=int.MinValue; Complete(); }
        }
        public void OnPointerUp(PointerEventData data)
        { if(data.pointerId==pointer) CancelPointer(); }
    }
}
