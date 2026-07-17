using System;
using System.Collections.Generic;
using UnityEngine;

namespace BabahWork.Dialogue
{
    [CreateAssetMenu(menuName = "BabahWork/Localization Table", fileName = "LocalizationTable")]
    public class LocalizationTable : ScriptableObject
    {
        public string[] languages = { "ru", "en" };
        public List<Entry> entries = new List<Entry>();

        [Serializable]
        public class Entry
        {
            public string key;
            public string[] texts;
        }

        public string Get(string key, string language)
        {
            if (string.IsNullOrEmpty(key)) return null;

            int langIndex = -1;
            for (int i = 0; i < languages.Length; i++)
            {
                if (languages[i] == language) { langIndex = i; break; }
            }

            if (langIndex < 0) return null;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key == key)
                {
                    if (langIndex < entries[i].texts.Length)
                        return entries[i].texts[langIndex];
                    return null;
                }
            }

            return null;
        }

        public void Set(string key, string language, string text)
        {
            int langIndex = -1;
            for (int i = 0; i < languages.Length; i++)
            {
                if (languages[i] == language) { langIndex = i; break; }
            }

            if (langIndex < 0) return;

            Entry entry = null;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key == key) { entry = entries[i]; break; }
            }

            if (entry == null)
            {
                entry = new Entry { key = key, texts = new string[languages.Length] };
                entries.Add(entry);
            }
            else if (entry.texts == null || entry.texts.Length != languages.Length)
            {
                Array.Resize(ref entry.texts, languages.Length);
            }

            entry.texts[langIndex] = text;
        }

        public bool HasKey(string key)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key == key) return true;
            }
            return false;
        }

        public void EnsureEntry(string key, string sourceText)
        {
            if (string.IsNullOrEmpty(key)) return;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key == key)
                {
                    if (entries[i].texts == null || entries[i].texts.Length != languages.Length)
                        Array.Resize(ref entries[i].texts, languages.Length);
                    return;
                }
            }

            Entry entry = new Entry { key = key, texts = new string[languages.Length] };
            if (languages.Length > 0)
                entry.texts[0] = sourceText;
            entries.Add(entry);
        }

        public void RemoveKey(string key)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key == key) { entries.RemoveAt(i); return; }
            }
        }
    }
}
