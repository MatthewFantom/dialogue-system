using System.Collections;
using UnityEngine;
using TMPro;

namespace BabahWork.Dialogue
{
    public class QuestNotification : MonoBehaviour
    {
        public CanvasGroup canvasGroup;
        public TextMeshProUGUI questText;
        public float fadeDuration = 0.5f;

        private void Awake()
        {
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
        }

        public void ShowQuest(string questName)
        {
            if (questText == null)
            {
                Debug.LogWarning($"[QuestNotification] questText is not assigned on {gameObject.name}");
                return;
            }

            questText.text = questName;
            StopAllCoroutines();
            StartCoroutine(Fade(1f));
        }

        private System.Collections.IEnumerator Fade(float targetAlpha)
        {
            if (canvasGroup == null) yield break;

            float startAlpha = canvasGroup.alpha;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / fadeDuration;
                canvasGroup.alpha = Mathf.LerpUnclamped(startAlpha, targetAlpha, t);
                yield return null;
            }
            canvasGroup.alpha = targetAlpha;
        }
    }
}
