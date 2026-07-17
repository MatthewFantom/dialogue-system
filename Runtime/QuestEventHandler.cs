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
            public string questLocKey;
        }

        public QuestEntry[] quests;

#if UNITY_EDITOR
        [ContextMenu("Generate Loc Keys")]
        private void GenerateLocKeys()
        {
            if (quests == null) return;
            for (int i = 0; i < quests.Length; i++)
            {
                if (string.IsNullOrEmpty(quests[i].questLocKey))
                    quests[i].questLocKey = $"{gameObject.name}_Quest_{System.Guid.NewGuid().ToString("N")[..8]}";
            }
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        public void OnDialogueEvent(string eventName)
        {
            if (quests == null) return;
            foreach (var q in quests)
            {
                if (q.eventName == eventName)
                {
                    string text = Localize(q.questLocKey, q.questText);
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
