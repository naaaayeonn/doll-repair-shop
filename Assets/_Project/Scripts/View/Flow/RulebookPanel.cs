using TMPro;
using System;
using System.Collections.Generic;
using DollShop.Core;
using DollShop.Core.Spec;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    [Serializable] public sealed class RulebookText
    {
        public string title, day, body, note, page, previous, next, confirm, close, readHint, readyHint, empty, confirmed;
        public static RulebookText Load() => JsonUtility.FromJson<RulebookText>(Resources.Load<TextAsset>("RulebookText").text);
    }
    public sealed class RulebookPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI heading, dayLabel, placement, body, counter, hint;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Button previous, next, confirm, close;
        private RuleDef[] rules = Array.Empty<RuleDef>();
        private readonly HashSet<int> readPages = new HashSet<int>();
        private IDisposable clockLease;
        private ShiftSession session;
        private Action confirmed, dismissed;
        private RulebookText words;
        private bool mandatory;
        private int pageIndex;
        public int PageCount => rules.Length;
        public int PageIndex => pageIndex;
        public bool AllRead => rules.Length > 0 && readPages.Count == rules.Length;
        public bool CanConfirm => mandatory && AllRead && session?.Paused != true;
        public string CurrentText => body.text;
        public ScrollRect Scroll => scroll;
        public void Configure(TextMeshProUGUI heading, TextMeshProUGUI dayLabel, TextMeshProUGUI placement, TextMeshProUGUI body, TextMeshProUGUI counter, TextMeshProUGUI hint,
            ScrollRect scroll, Button previous, Button next, Button confirm, Button close)
        {
            this.heading=heading; this.dayLabel=dayLabel; this.placement=placement; this.body=body; this.counter=counter; this.hint=hint;
            this.scroll=scroll; this.previous=previous; this.next=next; this.confirm=confirm; this.close=close;
        }
        private void Awake()
        {
            previous.onClick.AddListener(() => Turn(-1)); next.onClick.AddListener(() => Turn(1));
            confirm.onClick.AddListener(Confirm); close.onClick.AddListener(Dismiss);
            scroll.onValueChanged.AddListener(_ => CheckRead());
        }
        public bool Show(GameSpecDatabase database, ShiftSession session, int day, bool mandatory, Action confirmed, Action dismissed)
        {
            if (day < 1 || day > 9 || session?.Spec == null) return false;
            ReleaseClock(); this.session=session; this.mandatory=mandatory; this.confirmed=confirmed; this.dismissed=dismissed;
            words=RulebookText.Load(); rules=database.PublishedRules(day,session.Spec.State.campaign);
            readPages.Clear(); pageIndex=0; clockLease=session.ClockLocks.Acquire();
            heading.text=words.title; dayLabel.text=string.Format(words.day,day);
            previous.GetComponentInChildren<TextMeshProUGUI>().text=words.previous; next.GetComponentInChildren<TextMeshProUGUI>().text=words.next;
            confirm.GetComponentInChildren<TextMeshProUGUI>().text=words.confirm; close.GetComponentInChildren<TextMeshProUGUI>().text=words.close;
            gameObject.SetActive(true); transform.SetAsLastSibling(); Render(); return true;
        }
        private void Render()
        {
            body.richText=false; // Spec punctuation and negation are literal content.
            body.text=rules.Length==0?words.empty:rules[pageIndex].text;
            placement.text=rules.Length==0?"":rules[pageIndex].placement=="쪽지"?words.note:words.body;
            counter.text=rules.Length==0?"":string.Format(words.page,pageIndex+1,rules.Length);
            confirm.gameObject.SetActive(mandatory);
            previous.interactable=pageIndex>0; next.interactable=pageIndex+1<rules.Length;
            Canvas.ForceUpdateCanvases();
            body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(scroll.viewport.rect.height,body.preferredHeight+32));
            scroll.StopMovement(); scroll.verticalNormalizedPosition=1;
            CheckRead();
        }
        private void LateUpdate() { if (words != null) CheckRead(); }
        private void CheckRead()
        {
            if (words == null || !gameObject.activeInHierarchy) return;
            if (rules.Length>0 && (body.rectTransform.rect.height<=scroll.viewport.rect.height+1 || scroll.verticalNormalizedPosition<=.002f)) readPages.Add(pageIndex);
            hint.text=!mandatory && Equals(session?.Spec?.State.campaign.Get("FLAG_MANUAL_CONFIRMED",false),true)
                ? words.confirmed : AllRead?words.readyHint:words.readHint; confirm.interactable=CanConfirm;
        }
        public void Turn(int direction)
        {
            if (rules.Length==0) return;
            CheckRead(); int target=Mathf.Clamp(pageIndex+direction,0,rules.Length-1);
            if(target==pageIndex)return; pageIndex=target; Render();
        }
        public void Confirm()
        {
            CheckRead(); if(!CanConfirm) return;
            var callback=confirmed; Hide(); callback?.Invoke();
        }
        public void Dismiss() { var callback=dismissed; Hide(); callback?.Invoke(); }
        public void Hide() { gameObject.SetActive(false); ReleaseClock(); }
        private void ReleaseClock() { clockLease?.Dispose(); clockLease=null; }
        private void OnDisable() => ReleaseClock();
        private void OnDestroy() => ReleaseClock();
    }
}
