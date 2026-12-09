using DollShop.Core;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private BookNoteSequence bookNote;
        private GameObject requestClipboard;
        private TMP_Text requestTitle, requestBody;
        private Button requestAccept;

        private bool RequestPresentationOpen =>
            bookNote?.gameObject.activeSelf == true || requestClipboard?.activeSelf == true;

        // The PDF is 16:9. Coordinates here are measured from its top-left at 1920 × 1080.
        private static void SetReferenceRect(Transform target, float x, float y, float width, float height)
        {
            SetDesignRect((RectTransform)target, x / 1920, 1 - (y + height) / 1080, width / 1920, height / 1080);
        }

        private static Sprite ReferenceSprite(string name) => Resources.Load<Sprite>("WorkshopLayout/" + name);

        private static Image ReferenceArt(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = ShopUi.Box("Layout" + name, parent, 0, 0, 1, 1);
            SetReferenceRect(rect, x, y, width, height);
            var art = rect.gameObject.AddComponent<Image>();
            art.sprite = ReferenceSprite(name);
            art.enabled = art.sprite != null;
            art.raycastTarget = false;
            return art;
        }

        private static void UseReferenceSprite(Image image, string name)
        {
            image.sprite = ReferenceSprite(name);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            var outline = image.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
        }

        private static void MakeHitArea(Button button)
        {
            button.transition = Selectable.Transition.None;
            button.image.color = Color.clear;
            var outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            button.GetComponentInChildren<TextMeshProUGUI>().enabled = false;
        }

        private void ApplyWorkshopReference()
        {
            var parent = workshop.transform;
            var board = parent.Find("Clipboard");
            SetReferenceRect(board, 209, 341, 416, 399);
            board.localRotation = Quaternion.identity;
            UseReferenceSprite(board.GetComponent<Image>(), "DeskClipboard");
            board.Find("Clip").gameObject.SetActive(false);
            var paper = board.Find("OrderNote");
            var read = paper.Find("ReadRequest").GetComponent<Button>();
            read.transform.SetParent(parent, false);
            SetReferenceRect(read.transform, 283, 802, 305, 44);
            read.GetComponentInChildren<TextMeshProUGUI>().text = "본문 바로 읽기";
            var bookButton = ui.Button("OpenBookNote", board, "", 0, 0, 1, 1, OpenBookNote);
            MakeHitArea(bookButton);
            paper.gameObject.SetActive(false);
            var boardTip = ui.Label("ReadRequestLabel", board, "의뢰서 열기", .20f, .30f, .58f, .16f, 27,
                ShopUi.Ink, TextAnchor.MiddleCenter);
            boardTip.raycastTarget = false;

            var monitor = parent.Find("DeskMonitor");
            SetReferenceRect(monitor, 1249, 368, 644, 459);
            UseReferenceSprite(monitor.GetComponent<Image>(), "DeskMonitor");
            parent.Find("MonitorStand").gameObject.SetActive(false);
            parent.Find("MonitorFoot").gameObject.SetActive(false);
            monitor.Find("MonitorSticker").gameObject.SetActive(false);
            monitor.Find("MonitorGlass").gameObject.SetActive(false);
            monitor.Find("PowerLight").gameObject.SetActive(false);
            string[] deskChannels = { "수선실", "진열실", "내 방", "현관" };
            for (int i = 0; i < deskChannels.Length; i++)
            {
                var tile = monitor.Find("DeskChannel" + i).GetComponent<Button>();
                SetDesignRect((RectTransform)tile.transform, .207f + (i % 2) * .326f,
                    i < 2 ? .600f : .355f, .312f, .235f);
                MakeHitArea(tile);
                foreach (Transform child in tile.transform) child.gameObject.SetActive(false);
                ui.Label("DeskChannelName", tile.transform, deskChannels[i], .08f, .25f, .84f, .50f,
                    20, Color.white, TextAnchor.MiddleCenter);
            }
            SetDesignRect((RectTransform)cctvButton.transform, .30f, .14f, .42f, .105f);
            cctvButton.GetComponentInChildren<TextMeshProUGUI>().fontSize = 20;

            SetReferenceRect(portrait.transform, 783, 385, 370, 468);
            SetReferenceRect(inspectButton.transform, 783, 385, 370, 468);
            MakeHitArea(inspectButton);
            inspectButton.transform.SetAsLastSibling();
            SetReferenceRect(parent.Find("TurnLeft"), 731, 766, 58, 54);
            SetReferenceRect(parent.Find("TurnRight"), 1131, 766, 58, 54);
            SetReferenceRect(accept.transform, 283, 747, 147, 49);
            SetReferenceRect(reject.transform, 438, 747, 150, 49);
            SetReferenceRect(prepare.transform, 776, 864, 370, 54);
            parent.Find("ShopTitle").gameObject.SetActive(false);

            ReferenceArt(parent, "Lamp", 46, 568, 278, 360);
            ReferenceArt(parent, "Cotton", 484, 630, 200, 165);
            ReferenceArt(parent, "Pincushion", 579, 815, 203, 119);
            ReferenceArt(parent, "Thread", 1171, 665, 136, 127);
            ReferenceArt(parent, "Scissors", 1175, 818, 247, 106);
            accept.transform.SetAsLastSibling();
            reject.transform.SetAsLastSibling();
            read.transform.SetAsLastSibling();
        }

        private void ApplyReferenceHud()
        {
            var calm = safe.Find("CalmCard");
            SetReferenceRect(calm, 51, 52, 413, 88);
            var art = Stage2UiArt.Current;
            if (art?.HudSanity != null)
            {
                Stage2UiArt.ApplyPanel(calm.GetComponent<Image>(), art.HudSanity);
                sanity.color = ShopUi.Paper;
            }
            else UseReferenceSprite(calm.GetComponent<Image>(), "Sanity");
            designSanityMeter = true;
            calm.Find("SanityTrack").gameObject.SetActive(false);
            sanityFill.GetComponent<Outline>().enabled = false;
            SetDesignRect(sanity.rectTransform, .21f, .24f, .71f, .51f);
            sanity.alignment = TextAlignmentOptions.Center;
            sanity.fontSize = 20;
            sanity.transform.SetAsLastSibling();

            var wallet = safe.Find("WalletCard");
            SetReferenceRect(wallet, 1501, 50, 368, 85);
            if (art?.HudMoney != null)
            {
                Stage2UiArt.ApplyPanel(wallet.GetComponent<Image>(), art.HudMoney);
                money.color = ShopUi.Paper;
            }
            else UseReferenceSprite(wallet.GetComponent<Image>(), "Wallet");
            SetDesignRect(money.rectTransform, .24f, .1f, .70f, .8f);
            money.fontSize = 24;

            var menu = safe.Find("Pause").GetComponent<Button>();
            SetReferenceRect(menu.transform, 50, 157, 87, 85);
            UseReferenceSprite(menu.image, "Menu");
            menu.GetComponentInChildren<TextMeshProUGUI>().enabled = false;

            var day = safe.Find("DayCard");
            SetReferenceRect(day, 145, 976, 220, 64);
            Stage2UiArt.ApplyPanel(day.GetComponent<Image>(), art?.HudDate);
            SetReferenceRect(clockArt.transform, 39, 941, 105, 105);
            SetReferenceRect(safe.Find("LedgerCard"), 1648, 945, 220, 52);
            SetReferenceRect(safe.Find("OpenJournal"), 1648, 1001, 220, 57);
        }

        private void BuildRequestPresentation()
        {
            var prefab = Resources.Load<GameObject>("UI/BookNoteSequence");
            var source = prefab.GetComponentInChildren<BookNoteSequence>(true);
            bookNote = Instantiate(source, safe, false);
            bookNote.name = source.name;
            bookNote.gameObject.SetActive(false);

            var veil = ui.Panel("RequestClipboard", safe, 0, 0, 1, 1, new Color(.16f, .10f, .07f, .34f));
            veil.raycastTarget = true;
            requestClipboard = veil.gameObject;
            var board = ReferenceArt(veil.transform, "RequestClipboard", 505, 67, 866, 919);
            requestTitle = RequestText(board.transform, "RequestTitle", .12f, .74f, .80f, .11f, 46);
            requestTitle.alignment = TextAlignmentOptions.Center;
            requestBody = RequestText(board.transform, "RequestBody", .16f, .26f, .72f, .45f, 31);
            requestBody.verticalAlignment = VerticalAlignmentOptions.Top;
            requestAccept = ui.Button("RequestAccept", board.transform, "의뢰 접수", .16f, .13f, .33f, .077f,
                () => { CloseRequestPresentation(); Accept(); }, ShopUi.Sage);
            ui.Button("RequestJournal", board.transform, "수선 노트", .51f, .13f, .33f, .077f,
                () => { CloseRequestPresentation(); OpenStorybook(); });
            ui.Button("CloseRequest", veil.transform, "닫기 ×", .88f, .815f, .092f, .053f, CloseRequestPresentation);
            requestClipboard.SetActive(false);
        }

        private static TMP_Text RequestText(Transform parent, string name,
            float x, float y, float width, float height, int size)
        {
            var label = ShopUi.Box(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            FontRole.Assign(label, FontRoleKind.Body);
            label.fontSize = size;
            label.fontSizeMin = 18;
            label.fontSizeMax = size;
            label.enableAutoSizing = true;
            label.color = ShopUi.Ink;
            label.raycastTarget = false;
            return label;
        }

        private void OpenBookNote()
        {
            if (!CanUseRoom || Session.Room != RoomId.WORKSHOP) return;
            var order = Session.Current;
            var specNote = string.Join("\n\n",DollShop.Core.Spec.GameSpecDatabase.Load().PublishedRules(DayNumber,Session.Spec?.State.campaign)
                .Where(r => r.day==DayNumber && r.placement=="쪽지").Select(r => r.text));
            requestClock ??= Session.ClockLocks.Acquire();
            bookNote.Show(order?.Template.name ?? "수선 노트",
                string.IsNullOrEmpty(specNote) ? order?.Note ?? "도착한 편지를 모두 읽었습니다." : specNote,
                OpenRequestClipboard, CloseRequestPresentation);
            RefreshInteractionAvailability();
        }

        private void OpenRequestClipboard()
        {
            bookNote.gameObject.SetActive(false);
            var order = Session.Current;
            requestTitle.text = order?.Template.name ?? "오늘의 의뢰";
            requestBody.text = order?.Note ?? "도착한 편지를 모두 읽었습니다.";
            requestAccept.interactable = order != null && Session.Phase == ShiftPhase.Review && Session.CanAct;
            requestClipboard.SetActive(true);
            requestClipboard.transform.SetAsLastSibling();
            RefreshInteractionAvailability();
        }

        private void CloseRequestPresentation()
        {
            if (!RequestPresentationOpen) return;
            if (requestClipboard.activeSelf || bookNote.IsNoteVisible) Session.Observe(ObservationTarget.Request);
            bookNote.gameObject.SetActive(false);
            requestClipboard.SetActive(false);
            requestClock?.Dispose(); requestClock=null;
            RefreshInteractionAvailability();
        }
    }
}
