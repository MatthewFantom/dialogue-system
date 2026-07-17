using UnityEngine;

namespace BabahWork.Dialogue
{
    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }

        public LocalizationTable table;
        public string currentLanguage = "ru";
        public string startupLanguage = "ru";

        private void Awake()
        {
            Instance = this;
            currentLanguage = startupLanguage;
        }

        public string Get(string key, string fallback = null)
        {
            if (table == null || string.IsNullOrEmpty(key))
                return fallback;

            string result = table.Get(key, currentLanguage);
            return result ?? fallback;
        }

        public string Get(string key, string fallback, string language)
        {
            if (table == null || string.IsNullOrEmpty(key))
                return fallback;

            string result = table.Get(key, language);
            return result ?? fallback;
        }

        public void SetLanguage(string lang)
        {
            currentLanguage = lang;
            OnLanguageChanged?.Invoke();
        }

        public static System.Action OnLanguageChanged;
    }
}
