using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>주문서 UI의 표시 전용 컴포넌트. 주문 판정은 Core가 소유한다.</summary>
    public sealed class OrderCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _requirements;
        [SerializeField] private Button _inspectButton;
        [SerializeField] private Button _repairButton;

        public event Action OnInspectRequested;
        public event Action OnRepairRequested;

        private void OnEnable()
        {
            if (_inspectButton != null) _inspectButton.onClick.AddListener(Inspect);
            if (_repairButton != null) _repairButton.onClick.AddListener(Repair);
        }

        private void OnDisable()
        {
            if (_inspectButton != null) _inspectButton.onClick.RemoveListener(Inspect);
            if (_repairButton != null) _repairButton.onClick.RemoveListener(Repair);
        }

        public void Bind(string title, string requirements)
        {
            if (_title != null) _title.text = title;
            if (_requirements != null) _requirements.text = requirements;
        }

        public void SetInteractable(bool value)
        {
            if (_inspectButton != null) _inspectButton.interactable = value;
            if (_repairButton != null) _repairButton.interactable = value;
        }

        private void Inspect() => OnInspectRequested?.Invoke();
        private void Repair() => OnRepairRequested?.Invoke();
    }
}
