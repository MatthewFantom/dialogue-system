using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace BabahWork.Dialogue.Editor
{
    public class LocalizationEditorWindow : EditorWindow
    {
        private LocalizationTable _table;
        private DialogueGraph _graph;
        private Vector2 _scrollPos;
        private string _statusMessage = "";
        private double _statusTime;
        private bool _translating;
        private int _translateTotal;
        private int _translateDone;

        [MenuItem("Tools/BabahWork/Localization Editor")]
        private static void Open()
        {
            var w = GetWindow<LocalizationEditorWindow>("Localization Editor");
            w.minSize = new Vector2(600, 400);
        }

        private void OnGUI()
        {
            DrawHeader();
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            if (_table == null)
            {
                EditorGUILayout.HelpBox("Select or create a LocalizationTable.", MessageType.Info);
                EditorGUILayout.EndScrollView();
                return;
            }

            DrawLanguages();
            DrawEntries();
            DrawStatus();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Localization Editor", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.BeginHorizontal();
            _table = (LocalizationTable)EditorGUILayout.ObjectField("Table", _table, typeof(LocalizationTable), false);
            _graph = (DialogueGraph)EditorGUILayout.ObjectField("Graph", _graph, typeof(DialogueGraph), false);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (_graph != null && _table != null && GUILayout.Button("Scan Graph", GUILayout.Width(100)))
                ScanGraph();
            if (_table != null && _table.entries.Count > 0 && GUILayout.Button("Export CSV", GUILayout.Width(100)))
                ExportCSV();
            if (_table != null && GUILayout.Button("Import CSV", GUILayout.Width(100)))
                ImportCSV();
            if (_table != null && _table.entries.Count > 0 && MistralDialogueGenerator.HasApiKey)
            {
                EditorGUI.BeginDisabledGroup(_translating);
                string btnLabel = _translating ? $"Translating {_translateDone}/{_translateTotal}..." : "Translate All";
                if (GUILayout.Button(btnLabel, GUILayout.Width(120)))
                    TranslateAllAsync();
                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
        }

        private void DrawLanguages()
        {
            EditorGUILayout.LabelField("Languages", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();

            int removeLang = -1;
            for (int i = 0; i < _table.languages.Length; i++)
            {
                string lang = _table.languages[i];
                EditorGUI.BeginChangeCheck();
                lang = EditorGUILayout.TextField(lang, GUILayout.Width(120));
                if (EditorGUI.EndChangeCheck())
                {
                    _table.languages[i] = lang;
                    EditorUtility.SetDirty(_table);
                }

                if (GUILayout.Button("-", GUILayout.Width(20)))
                    removeLang = i;
            }

            if (removeLang >= 0) RemoveLanguage(removeLang);

            if (GUILayout.Button("+", GUILayout.Width(25)))
                AddLanguage("new");

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
        }

        private void DrawEntries()
        {
            EditorGUILayout.LabelField($"Entries ({_table.entries.Count})", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            int removeEntry = -1;
            for (int i = 0; i < _table.entries.Count; i++)
            {
                var entry = _table.entries[i];
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(entry.key, EditorStyles.boldLabel, GUILayout.Width(200));

                if (GUILayout.Button("X", GUILayout.Width(25)))
                    removeEntry = i;

                EditorGUILayout.EndHorizontal();

                for (int j = 0; j < _table.languages.Length; j++)
                {
                    if (entry.texts == null || j >= entry.texts.Length)
                    {
                        if (entry.texts == null) entry.texts = new string[_table.languages.Length];
                        else System.Array.Resize(ref entry.texts, _table.languages.Length);
                    }

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(_table.languages[j], GUILayout.Width(60));

                    EditorGUI.BeginChangeCheck();
                    entry.texts[j] = EditorGUILayout.TextArea(entry.texts[j] ?? "", GUILayout.MinHeight(40));
                    if (EditorGUI.EndChangeCheck())
                        EditorUtility.SetDirty(_table);

                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }

            if (removeEntry >= 0)
            {
                _table.entries.RemoveAt(removeEntry);
                EditorUtility.SetDirty(_table);
            }
        }

        private void DrawStatus()
        {
            if (_translating)
            {
                EditorGUILayout.HelpBox($"Translating... {_translateDone}/{_translateTotal}", MessageType.Info);
            }
            else if (!string.IsNullOrEmpty(_statusMessage) && EditorApplication.timeSinceStartup - _statusTime < 5)
            {
                EditorGUILayout.HelpBox(_statusMessage, MessageType.Info);
            }
        }

        private void SetStatus(string msg)
        {
            _statusMessage = msg;
            _statusTime = EditorApplication.timeSinceStartup;
        }

        private void AddLanguage(string name)
        {
            var list = new List<string>(_table.languages) { name };
            _table.languages = list.ToArray();

            for (int i = 0; i < _table.entries.Count; i++)
            {
                if (_table.entries[i].texts == null)
                    _table.entries[i].texts = new string[_table.languages.Length];
                else
                    System.Array.Resize(ref _table.entries[i].texts, _table.languages.Length);
            }

            EditorUtility.SetDirty(_table);
        }

        private void RemoveLanguage(int index)
        {
            if (_table.languages.Length <= 1) return;

            var list = new List<string>(_table.languages);
            list.RemoveAt(index);
            _table.languages = list.ToArray();

            for (int i = 0; i < _table.entries.Count; i++)
            {
                var texts = new List<string>(_table.entries[i].texts ?? new string[0]);
                if (index < texts.Count) texts.RemoveAt(index);
                _table.entries[i].texts = texts.ToArray();
            }

            EditorUtility.SetDirty(_table);
        }

        private void ScanGraph()
        {
            if (_graph == null || _table == null) return;

            string sourceLang = _table.languages.Length > 0 ? _table.languages[0] : null;
            int updated = 0;

            for (int i = 0; i < _graph.nodes.Count; i++)
            {
                var node = _graph.nodes[i];
                if (node == null) continue;

                if (node is DialogueNode dn)
                {
                    if (!string.IsNullOrEmpty(dn.locKey) && sourceLang != null)
                    {
                        _table.Set(dn.locKey, sourceLang, dn.text);
                        updated++;
                    }
                    if (!string.IsNullOrEmpty(dn.speakerLocKey) && sourceLang != null)
                    {
                        _table.Set(dn.speakerLocKey, sourceLang, dn.speakerName);
                        updated++;
                    }
                    if (dn.choices != null)
                    {
                        for (int c = 0; c < dn.choices.Count; c++)
                        {
                            if (!string.IsNullOrEmpty(dn.choices[c].locKey) && sourceLang != null)
                            {
                                _table.Set(dn.choices[c].locKey, sourceLang, dn.choices[c].text);
                                updated++;
                            }
                        }
                    }
                }

            }

            var questHandlers = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            System.Type questHandlerType = System.Type.GetType("BabahWork.Dialogue.QuestEventHandler, DialogueSystem.Runtime");
            if (questHandlerType != null)
            {
                for (int m = 0; m < questHandlers.Length; m++)
                {
                    if (questHandlers[m].GetType() != questHandlerType) continue;

                    var questsField = questHandlerType.GetField("quests");
                    if (questsField == null) continue;

                    var quests = questsField.GetValue(questHandlers[m]) as System.Array;
                    if (quests == null) continue;

                    for (int q = 0; q < quests.Length; q++)
                    {
                        var entry = quests.GetValue(q);
                        if (entry == null) continue;

                        var nestedType = questHandlerType.GetNestedType("QuestEntry");
                        if (nestedType == null) continue;

                        var eventNameField = nestedType.GetField("eventName");
                        var textField = nestedType.GetField("questText");
                        if (eventNameField == null || textField == null) continue;

                        string locKey = eventNameField.GetValue(entry) as string;
                        string questText = textField.GetValue(entry) as string;

                        if (!string.IsNullOrEmpty(locKey) && sourceLang != null)
                        {
                            _table.Set(locKey, sourceLang, questText ?? "");
                            updated++;
                        }
                    }
                }
            }

            EditorUtility.SetDirty(_table);
            SetStatus($"Scan complete. {updated} entries updated.");
        }

        private void ExportCSV()
        {
            if (_table == null || _table.entries.Count == 0) return;

            string path = EditorUtility.SaveFilePanel("Export CSV", "", _table.name + ".csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            var sb = new StringBuilder();
            sb.Append("key");
            for (int i = 0; i < _table.languages.Length; i++)
                sb.Append($";{_table.languages[i]}");
            sb.AppendLine();

            for (int i = 0; i < _table.entries.Count; i++)
            {
                var entry = _table.entries[i];
                sb.Append(EscapeCSV(entry.key));
                for (int j = 0; j < _table.languages.Length; j++)
                {
                    sb.Append(";");
                    sb.Append(EscapeCSV(entry.texts != null && j < entry.texts.Length ? entry.texts[j] : ""));
                }
                sb.AppendLine();
            }

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            SetStatus($"Exported to {path}");
        }

        private void ImportCSV()
        {
            if (_table == null) return;

            string path = EditorUtility.OpenFilePanel("Import CSV", "", "csv");
            if (string.IsNullOrEmpty(path)) return;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length < 2) return;

            string[] headers = lines[0].Split(';');
            if (headers.Length < 2) return;

            string[] csvLangs = new string[headers.Length - 1];
            for (int i = 0; i < csvLangs.Length; i++)
                csvLangs[i] = headers[i + 1];

            int count = 0;
            for (int lineIdx = 1; lineIdx < lines.Length; lineIdx++)
            {
                string line = lines[lineIdx].Trim();
                if (string.IsNullOrEmpty(line)) continue;

                string[] parts = ParseCSVLine(line);
                if (parts.Length < 2) continue;

                string key = parts[0];
                if (string.IsNullOrEmpty(key)) continue;

                for (int i = 0; i < csvLangs.Length && i + 1 < parts.Length; i++)
                {
                    _table.Set(key, csvLangs[i], parts[i + 1]);
                }
                count++;
            }

            EditorUtility.SetDirty(_table);
            SetStatus($"Imported {count} entries from {path}");
        }

        private async void TranslateAllAsync()
        {
            if (_table == null || _translating) return;
            _translating = true;
            _translateDone = 0;

            var todo = new List<(LocalizationTable.Entry entry, int langIndex, string targetLang)>();

            for (int i = 0; i < _table.entries.Count; i++)
            {
                var entry = _table.entries[i];
                string sourceText = (entry.texts != null && entry.texts.Length > 0) ? entry.texts[0] : null;
                if (string.IsNullOrWhiteSpace(sourceText)) continue;

                for (int j = 1; j < _table.languages.Length; j++)
                {
                    string existing = (entry.texts != null && j < entry.texts.Length) ? entry.texts[j] : null;
                    if (string.IsNullOrWhiteSpace(existing))
                        todo.Add((entry, j, _table.languages[j]));
                }
            }

            _translateTotal = todo.Count;

            for (int i = 0; i < todo.Count; i++)
            {
                var (entry, langIndex, targetLang) = todo[i];
                string sourceText = entry.texts[0];

                string translation = await MistralDialogueGenerator.TranslateAsync(sourceText, targetLang);

                if (!string.IsNullOrEmpty(translation))
                {
                    if (entry.texts == null || entry.texts.Length != _table.languages.Length)
                        System.Array.Resize(ref entry.texts, _table.languages.Length);
                    entry.texts[langIndex] = translation;
                }

                _translateDone = i + 1;
                Repaint();
            }

            _translating = false;
            EditorUtility.SetDirty(_table);
            SetStatus($"Translated {_translateDone} phrases.");
            Repaint();
        }

        private string EscapeCSV(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Contains(";") || text.Contains("\"") || text.Contains("\n"))
                return "\"" + text.Replace("\"", "\"\"") + "\"";
            return text;
        }

        private string[] ParseCSVLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ';' && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            result.Add(current.ToString());

            return result.ToArray();
        }
    }
}
