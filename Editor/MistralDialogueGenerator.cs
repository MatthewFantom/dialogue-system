using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace BabahWork.Dialogue.Editor
{
    public static class MistralDialogueGenerator
    {
        private const string PrefsKey = "BabahWork_Mistral_API_Key";
        private const string LangPrefsKey = "BabahWork_Mistral_TargetLang";
        private const string ApiUrl = "https://api.mistral.ai/v1/chat/completions";

        private static readonly string[] HardcodedKeys = new[]
        {
            "TeGh6LgDek1ed6g2kQo5Bxt0LHgR6xUv",
            "A2LWQRJf6qdxLvw01Hk6zvGrMbX9sqqJ",
            "LQ1gbq1f7QdKgvYGiooZIAmryXhNDphM",
            "kdzZ1Zeb9r5REklmQN6eQu1UFMn9shZu"
        };

        private static int _keyIndex;

        private static readonly HttpClient _client = new HttpClient();

        public static string ApiKey
        {
            get
            {
                string saved = EditorPrefs.GetString(PrefsKey, "");
                if (!string.IsNullOrWhiteSpace(saved))
                    return saved;
                return HardcodedKeys[_keyIndex % HardcodedKeys.Length];
            }
            set => EditorPrefs.SetString(PrefsKey, value);
        }

        public static string TargetLanguage
        {
            get => EditorPrefs.GetString(LangPrefsKey, "English");
            set => EditorPrefs.SetString(LangPrefsKey, value);
        }

        public static bool HasApiKey => true;

        public static async Task<string> GenerateAsync(string existingText, string speakerName, string context)
        {
            if (!HasApiKey)
            {
                Debug.LogError("[Mistral] API key not set. Go to Edit → Project Settings → BabahWork → AI Dialogue.");
                return null;
            }

            string systemPrompt = string.IsNullOrWhiteSpace(context)
                ? "You are a dialogue writer for a game. Write natural, atmospheric dialogue in the same language as the input. Keep responses concise (1-3 sentences). Do not include speaker labels or formatting — just the dialogue text."
                : context;

            string userPrompt = string.IsNullOrWhiteSpace(existingText)
                ? $"Write a short dialogue line for a character named \"{speakerName}\"."
                : $"Continue or expand this dialogue (keep the same language):\n\n{existingText}";

            string json = BuildRequestBody(systemPrompt, userPrompt);
            string responseJson = await PostAsync(json);

            if (responseJson == null) return null;

            var data = JsonUtility.FromJson<MistralChatResponse>(responseJson);
            if (data?.choices != null && data.choices.Length > 0)
                return data.choices[0].message.content.Trim();

            Debug.LogError("[Mistral] Empty response from API");
            return null;
        }

        public static async Task<string> TranslateAsync(string text, string targetLanguage)
        {
            if (!HasApiKey)
            {
                Debug.LogError("[Mistral] API key not set.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(text)) return null;

            string systemPrompt = $"Translate the following text to {targetLanguage}. Return ONLY the translation, nothing else, no explanations, no quotes, no labels.";
            string userPrompt = text;

            string json = BuildRequestBody(systemPrompt, userPrompt);
            string responseJson = await PostAsync(json);

            if (responseJson == null) return null;

            var data = JsonUtility.FromJson<MistralChatResponse>(responseJson);
            if (data?.choices != null && data.choices.Length > 0)
                return data.choices[0].message.content.Trim();

            Debug.LogError("[Mistral] Empty response from API");
            return null;
        }

        public static async Task<string> TestKeyAsync()
        {
            if (!HasApiKey) return "No API key set.";

            string json = BuildRequestBody(
                "Reply with: OK. Just the word OK, nothing else.",
                "Say OK"
            );

            string responseJson = await PostAsync(json);
            if (responseJson == null) return "Request failed (see console).";

            var data = JsonUtility.FromJson<MistralChatResponse>(responseJson);
            if (data?.choices != null && data.choices.Length > 0)
                return $"OK! Response: \"{data.choices[0].message.content.Trim()}\"";

            return "Unexpected response format.";
        }

        private static string BuildRequestBody(string systemPrompt, string userPrompt)
        {
            var body = new MistralRequest
            {
                model = "mistral-small-latest",
                messages = new[]
                {
                    new MistralMessage { role = "system", content = systemPrompt },
                    new MistralMessage { role = "user", content = userPrompt }
                },
                max_tokens = 200,
                temperature = 0.7f
            };
            return JsonUtility.ToJson(body);
        }

        private static async Task<string> PostAsync(string json)
        {
            for (int attempt = 0; attempt < HardcodedKeys.Length; attempt++)
            {
                var request = new HttpRequestMessage(HttpMethod.Post, ApiUrl);
                request.Headers.Add("Authorization", $"Bearer {ApiKey}");
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    HttpResponseMessage response = await _client.SendAsync(request);
                    string responseJson = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                        return responseJson;

                    if ((int)response.StatusCode == 429)
                    {
                        bool usingSavedKey = !string.IsNullOrWhiteSpace(EditorPrefs.GetString(PrefsKey, ""));
                        if (usingSavedKey)
                        {
                            EditorPrefs.DeleteKey(PrefsKey);
                        }
                        else
                        {
                            _keyIndex++;
                        }
                        continue;
                    }

                    Debug.LogError($"[Mistral] HTTP {(int)response.StatusCode}: {responseJson}");
                    return null;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Mistral] Request failed: {e.Message}");
                    return null;
                }
            }

            return null;
        }

        [System.Serializable]
        private class MistralRequest
        {
            public string model;
            public MistralMessage[] messages;
            public int max_tokens;
            public float temperature;
        }

        [System.Serializable]
        private class MistralMessage
        {
            public string role;
            public string content;
        }

        [System.Serializable]
        private class MistralChatResponse
        {
            public Choice[] choices;
        }

        [System.Serializable]
        private class Choice
        {
            public Message message;
        }

        [System.Serializable]
        private class Message
        {
            public string content;
        }
    }
}
