using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class BookNoteSequence : MonoBehaviour
    {
        [SerializeField] private Image artwork;
        [SerializeField] private CanvasGroup page;
        [SerializeField] private TMP_Text noteTitle;
        [SerializeField] private TMP_Text noteBody;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private Button advance;
        [SerializeField] private Button close;
        [SerializeField] private Sprite[] stages;
        [SerializeField, Min(0f)] private float fadeSeconds = .16f;

        public bool IsNoteVisible => step == stages.Length - 1;

        private int step;
        private Coroutine transition;
        private Action completed;
        private Action dismissed;

        private void Awake()
        {
            advance.onClick.AddListener(Advance);
            close.onClick.AddListener(Dismiss);
        }

        private void OnEnable()
        {
            page.alpha = 1f;
            advance.interactable = true;
            SetStep(0);
        }

        private void OnDisable()
        {
            if (transition != null) StopCoroutine(transition);
            transition = null;
        }

        public void Show(string title, string body, Action onCompleted, Action onDismissed)
        {
            noteTitle.text = title;
            noteBody.text = body;
            completed = onCompleted;
            dismissed = onDismissed;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        private void Dismiss()
        {
            if (dismissed != null) dismissed.Invoke();
            else Restart();
        }

        private void Advance()
        {
            if (transition != null) return;
            if (step < stages.Length - 1) FadeTo(step + 1);
            else if (completed != null) completed.Invoke();
            else Restart();
        }

        private void Restart()
        {
            if (transition == null && step != 0) FadeTo(0);
        }

        private void FadeTo(int next)
        {
            if (fadeSeconds <= 0f)
            {
                SetStep(next);
                return;
            }
            transition = StartCoroutine(Fade(next));
        }

        private IEnumerator Fade(int next)
        {
            advance.interactable = false;
            yield return FadeToAlpha(0f);
            SetStep(next);
            yield return FadeToAlpha(1f);
            advance.interactable = true;
            transition = null;
        }

        private IEnumerator FadeToAlpha(float target)
        {
            while (!Mathf.Approximately(page.alpha, target))
            {
                page.alpha = Mathf.MoveTowards(page.alpha, target, Time.unscaledDeltaTime / fadeSeconds);
                yield return null;
            }
            page.alpha = target;
        }

        private void SetStep(int index)
        {
            step = index;
            artwork.sprite = stages[index];
            bool last = index == stages.Length - 1;
            noteTitle.gameObject.SetActive(last);
            noteBody.gameObject.SetActive(last);
            prompt.text = last
                ? completed != null ? "클릭하여 의뢰판 보기" : "클릭하여 다시 보기"
                : "클릭하여 계속";
        }
    }
}
