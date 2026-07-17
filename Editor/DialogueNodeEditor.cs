using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using BabahNode;
using BabahNodeEditor;

namespace BabahWork.Dialogue.Editor
{
    [CustomNodeEditor(typeof(DialogueNode))]
    public class DialogueNodeEditor : NodeEditor
    {
        private Task<string> _genTask;
        private bool _genStarted;
        private Task<string> _transTask;
        private bool _transStarted;
        private string[] _excludes = { "m_Script", "graph", "position", "ports" };

        public override void OnBodyGUI()
        {
            serializedObject.Update();

            SerializedProperty iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (_excludes.Contains(iterator.name)) continue;

                NodeEditorGUILayout.PropertyField(iterator, true);

                if (iterator.name == "text")
                    DrawGenerateButton();
            }

            foreach (BabahNode.NodePort dynamicPort in target.DynamicPorts)
            {
                if (NodeEditorGUILayout.IsDynamicPortListPort(dynamicPort)) continue;
                NodeEditorGUILayout.PortField(dynamicPort);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawGenerateButton()
        {
            EditorGUILayout.Space();
            bool busy = _genStarted || _transStarted;

            if (_genStarted)
            {
                if (_genTask != null && _genTask.IsCompleted)
                {
                    ApplyResult(_genTask.Result, ref _genStarted, ref _genTask);
                }
                else
                {
                    EditorGUILayout.LabelField("Generating...", EditorStyles.miniLabel);
                    window.Repaint();
                    return;
                }
            }

            if (_transStarted)
            {
                if (_transTask != null && _transTask.IsCompleted)
                {
                    ApplyResult(_transTask.Result, ref _transStarted, ref _transTask);
                }
                else
                {
                    EditorGUILayout.LabelField("Translating...", EditorStyles.miniLabel);
                    window.Repaint();
                    return;
                }
            }

            EditorGUILayout.BeginHorizontal();
            {
                EditorGUI.BeginDisabledGroup(busy);
                if (GUILayout.Button("Generate", EditorStyles.miniButton, GUILayout.Width(80)))
                {
                    if (!MistralDialogueGenerator.HasApiKey) { ShowKeyRequired(); return; }
                    DialogueNode dn = target as DialogueNode;
                    _genStarted = true;
                    _genTask = MistralDialogueGenerator.GenerateAsync(dn.text, dn.speakerName, null);
                }

                if (GUILayout.Button("Settings", EditorStyles.miniButton, GUILayout.Width(60)))
                    SettingsService.OpenProjectSettings("Project/BabahWork/AI Dialogue");

                EditorGUI.EndDisabledGroup();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void ApplyResult(string result, ref bool started, ref Task<string> task)
        {
            started = false;
            task = null;

            if (!string.IsNullOrEmpty(result))
            {
                serializedObject.Update();
                SerializedProperty textProp = serializedObject.FindProperty("text");
                if (textProp != null)
                {
                    textProp.stringValue = result;
                    serializedObject.ApplyModifiedProperties();
                }
                EditorUtility.SetDirty(target);
            }
        }

        private void ShowKeyRequired()
        {
            EditorUtility.DisplayDialog(
                "API Key Required",
                "Set your Mistral AI API key in:\nEdit → Project Settings → BabahWork → AI Dialogue",
                "OK"
            );
        }
    }

    [CustomNodeEditor(typeof(BranchNode))]
    public class BranchNodeEditor : NodeEditor
    {
        public override Color GetTint()
        {
            BranchNode br = target as BranchNode;
            if (br != null && HasIssues(br))
                return new Color(0.9f, 0.5f, 0.5f);
            return base.GetTint();
        }

        private bool HasIssues(BranchNode br)
        {
            if (string.IsNullOrWhiteSpace(br.flagName)) return true;
            if (br.GetTrueNode() == null) return true;
            if (br.GetFalseNode() == null) return true;
            return false;
        }
    }

    [CustomNodeEditor(typeof(SetFlagNode))]
    public class SetFlagNodeEditor : NodeEditor
    {
        public override Color GetTint()
        {
            SetFlagNode sf = target as SetFlagNode;
            if (sf != null && string.IsNullOrWhiteSpace(sf.flagName))
                return new Color(0.9f, 0.5f, 0.5f);
            return base.GetTint();
        }
    }

    [CustomNodeEditor(typeof(QuestNode))]
    public class QuestNodeEditor : NodeEditor
    {
        public override Color GetTint()
        {
            QuestNode qn = target as QuestNode;
            if (qn != null && string.IsNullOrWhiteSpace(qn.questEventName))
                return new Color(0.9f, 0.5f, 0.5f);
            return base.GetTint();
        }
    }
}
