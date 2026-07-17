using UnityEngine;
using TMPro;

namespace BabahWork.Dialogue
{
    public class QuestNotification : MonoBehaviour
    {
        public GameObject questPanel;
        public TextMeshProUGUI questText;
        public float displayDuration = 4f;

        private void Awake()
        {
            questPanel.SetActive(false);
        }

        public void ShowQuest(string questName)
        {
            StopAllCoroutines();
            questText.text = questName;
            questPanel.SetActive(true);
            Invoke(nameof(Hide), displayDuration);
        }

        private void Hide()
        {
            questPanel.SetActive(false);
        }
    }
}
