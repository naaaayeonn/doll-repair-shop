using TMPro;
using System;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class StorySequencePlayer : MonoBehaviour
    {
        [SerializeField] private Image artwork;
        [SerializeField] private TextMeshProUGUI speaker, body;
        [SerializeField] private Button next, records;
        [SerializeField] private Button[] choices;
        private StorySequenceRuntime runtime;
        private Action changed, openRecords;
        private string key;
        public Image Artwork => artwork;
        public void Configure(Image artwork,TextMeshProUGUI speaker,TextMeshProUGUI body,Button next,Button records,Button[] choices)
        { this.artwork=artwork;this.speaker=speaker;this.body=body;this.next=next;this.records=records;this.choices=choices; }
        private void Awake()
        {
            var art = Stage2UiArt.Current;
            if (art != null)
            {
                var dialog = speaker.transform.parent.GetComponent<Image>();
                Stage2UiArt.ApplyPanel(dialog, art.Dialog);
                speaker.color = ShopUi.Paper;
                var nameTab = speaker.rectTransform;
                nameTab.anchorMin = new Vector2(.064f, .78f);
                nameTab.anchorMax = new Vector2(.263f, 1f);
                speaker.alignment = TextAlignmentOptions.Center;
                foreach (var choice in choices) art.Choice.Apply(choice);
            }

            next.onClick.AddListener(()=>{ if(runtime?.Advance()==true)changed?.Invoke(); });
            records.onClick.AddListener(()=>openRecords?.Invoke());
            for(int i=0;i<choices.Length;i++) { int index=i;choices[i].onClick.AddListener(()=>{if(runtime?.Choose(index)==true)changed?.Invoke();}); }
        }
        public void Show(StorySequenceRuntime runtime, bool paused, Action changed,Action openRecords)
        {
            this.runtime=runtime;this.changed=changed;this.openRecords=openRecords;var node=runtime.Node;if(node==null){Hide();return;}
            string current=runtime.Scene.id+":"+node.id;
            if(!gameObject.activeSelf || key!=current)transform.SetAsLastSibling();
            gameObject.SetActive(true);key=current;
            speaker.text=node.speaker;body.text=node.text;body.richText=false;
            artwork.sprite=string.IsNullOrEmpty(node.artId)?null:Resources.Load<Sprite>("StoryArt/"+node.artId);
            artwork.color=Color.white; // Missing delivery deliberately stays a blank white image.
            next.GetComponentInChildren<TextMeshProUGUI>().text=runtime.Database.nextText;
            records.GetComponentInChildren<TextMeshProUGUI>().text=runtime.Database.recordsText;
            next.gameObject.SetActive(node.choices.Length==0);next.interactable=!paused;
            for(int i=0;i<choices.Length;i++) {
                choices[i].gameObject.SetActive(i<node.choices.Length);choices[i].interactable=!paused;
                if(i<node.choices.Length)choices[i].GetComponentInChildren<TextMeshProUGUI>().text=node.choices[i].text;
            }
        }
        public void Hide() => gameObject.SetActive(false);
    }
}
