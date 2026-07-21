using UnityEditor;
using UnityEngine;

namespace BabahWork.Dialogue.Editor
{
    public static class MistralSettingsProvider
    {
        private static string _testResult = "";
        private static bool _testing;

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            var provider = new SettingsProvider("Project/BabahWork/AI Dialogue", SettingsScope.Project)
            {
                label = "AI Dialogue",
                guiHandler = searchContext =>
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("Mistral AI Settings", EditorStyles.boldLabel);
                    EditorGUILayout.Space();

                    string key = MistralDialogueGenerator.ApiKey;
                    EditorGUI.BeginChangeCheck();
                    key = EditorGUILayout.PasswordField("API Key", key);
                    if (EditorGUI.EndChangeCheck())
                    {
                        MistralDialogueGenerator.ApiKey = key;
                        _testResult = "";
                    }

                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Get API Key", GUILayout.Width(120)))
                        Application.OpenURL("https://console.mistral.ai/api-keys/");

                    EditorGUI.BeginDisabledGroup(_testing || string.IsNullOrWhiteSpace(key));
                    if (GUILayout.Button(_testing ? "Testing..." : "Test Key", GUILayout.Width(100)))
                    {
                        _testing = true;
                        _testResult = "";
                        TestKeyAsync();
                    }
                    EditorGUI.EndDisabledGroup();
                    EditorGUILayout.EndHorizontal();

                    if (!string.IsNullOrEmpty(_testResult))
                    {
                        EditorGUILayout.Space();
                        bool ok = _testResult.StartsWith("OK");
                        EditorGUILayout.HelpBox(_testResult, ok ? MessageType.Info : MessageType.Error);
                    }

                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("Translation", EditorStyles.boldLabel);
                    EditorGUILayout.Space();

                    string lang = MistralDialogueGenerator.TargetLanguage;
                    EditorGUI.BeginChangeCheck();
                    lang = EditorGUILayout.TextField("Target Language", lang);
                    if (EditorGUI.EndChangeCheck())
                        MistralDialogueGenerator.TargetLanguage = lang;
                    EditorGUILayout.HelpBox("Language for AI translation (e.g. English, Russian, German, French, Spanish).", MessageType.Info);

                    EditorGUILayout.Space();
                }
            };
            return provider;
        }

        private static async void TestKeyAsync()
        {
            _testResult = await MistralDialogueGenerator.TestKeyAsync();
            _testing = false;
        }
    }
}
