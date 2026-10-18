using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DollShop.View
{
    /// <summary>진열 드래그 대상의 시각 피드백만 담당한다.</summary>
    public sealed class ShowroomSlotView : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private GameObject _highlight;
        public event Action<GameObject> OnDropRequested;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_highlight != null) _highlight.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_highlight != null) _highlight.SetActive(false);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (_highlight != null) _highlight.SetActive(false);
            if (eventData.pointerDrag != null) OnDropRequested?.Invoke(eventData.pointerDrag);
        }
    }
}
