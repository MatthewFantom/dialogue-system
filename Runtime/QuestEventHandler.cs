using System;
using UnityEngine;

namespace BabahWork.Dialogue
{
    public class QuestEventHandler : MonoBehaviour
    {
        [Serializable]
        public class QuestEntry
        {
            public string eventName;
            public string questText;
        }

        public QuestEntry[] quests;

        public void OnDialogueEvent(string eventName)
        {
            if (quests == null) return;
            foreach (var q in quests)
            {
                if (q.eventName == eventName)
                {
                    string text = Localize(q.eventName, q.questText);
                    QuestNotification note = GetComponent<QuestNotification>();
                    if (note != null)
                        note.ShowQuest(text);
                    else
                        Debug.Log($"[Quest] {text}");
                    return;
                }
            }
        }

        private string Localize(string locKey, string fallback)
        {
            if (LocalizationManager.Instance != null && !string.IsNullOrEmpty(locKey))
                return LocalizationManager.Instance.Get(locKey, fallback);
            return fallback;
        }
    }
}
