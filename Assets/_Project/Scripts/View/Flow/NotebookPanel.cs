using TMPro;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class NotebookPanel : MonoBehaviour
    {
        private readonly DollId[] dolls = { DollId.RABBIT, DollId.OCTOPUS, DollId.BEAR };
        private readonly string[] names = { "토끼 인형", "문어 인형", "곰 인형" };
        private readonly string[] channels = { "눈으로 본 것", "귀로 들은 것", "남겨진 흔적" };
        private TextMeshProUGUI heading, completion;
        private readonly TextMeshProUGUI[] records = new TextMeshProUGUI[3];
        private readonly Image[] cards = new Image[3];
        private int page;
        public void Initialize(ShopUi ui)
        {
            heading=ui.Label("ClueDoll",transform,"",.1f,.82f,.8f,.10f,29);
            completion=ui.Label("NoteCompletion",transform,"",.1f,.74f,.8f,.06f,18,ShopUi.Wood);
            for(int i=0;i<3;i++) {
                cards[i]=ui.Panel("ClueCard"+i,transform,.09f,.51f-i*.185f,.82f,.167f,new Color(.93f,.83f,.67f),true);
                ui.Label("Channel",cards[i].transform,channels[i],.06f,.64f,.88f,.28f,16,ShopUi.Wood);
                records[i]=ui.Label("Record",cards[i].transform,"",.06f,.04f,.88f,.59f,18,ShopUi.Ink,TextAnchor.UpperLeft);
            }
            ui.Button("PreviousDoll",transform,"←",.1f,.036f,.16f,.07f,()=>{page=(page+dolls.Length-1)%dolls.Length; Refresh();});
            ui.Label("NotebookHint",transform,"기록은 다음 밤에도 남아요",.28f,.033f,.44f,.076f,14,null,TextAnchor.MiddleCenter);
            ui.Button("NextDoll",transform,"→",.74f,.036f,.16f,.07f,()=>{page=(page+1)%dolls.Length; Refresh();});
            Refresh();
        }
        private void OnEnable() { NoteSystem.OnClueAdded+=Added; Refresh(); }
        private void OnDisable() { NoteSystem.OnClueAdded-=Added; }
        private void Added(ClueId id) => Refresh();
        public void Refresh()
        {
            if(heading==null) return;
            heading.text=$"{names[page]}의 기록  {page+1}/{dolls.Length}";
            completion.text=$"모은 단서 {NoteSystem.Unlocked.Count} / {NoteSystem.Entries.Count}    ·    완성도 {NoteSystem.Completion:P0}";
            for(int i=0;i<3;i++) {
                ClueTableSO.Entry found=null;
                foreach(var entry in NoteSystem.Entries)
                    if(entry.dollId==dolls[page].ToString() && entry.channel==((ClueChannel)i).ToString()) { found=entry; break; }
                bool known=found!=null && NoteSystem.IsUnlocked(found.clueId);
                records[i].text=known?found.noteText:"아직 기록하지 못한 이야기";
                cards[i].color=known?new Color(.90f,.91f,.74f):new Color(.93f,.83f,.67f);
            }
        }
    }
}
