using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using BabahNode;
using BabahNodeEditor;

namespace BabahWork.Dialogue.Editor
{
    [CustomNodeGraphEditor(typeof(DialogueGraph))]
    public class DialogueGraphEditor : NodeGraphEditor
    {
        public override void OnOpen()
        {
            string name = target != null ? target.name : "Dialogue Graph";
            window.titleContent.text = $"BabahWork Dialogue Graph - {name}";

            NodeEditorPreferences.GetSettings().dragToCreate = true;
        }

        public override void OnGUI()
        {
            var dg = target as DialogueGraph;
            if (dg == null) return;

            float w = window.position.width;
            GUILayout.BeginArea(new Rect(w - 90, 0, 85, 20));
            if (GUILayout.Button("Tools", EditorStyles.toolbarDropDown, GUILayout.Width(80)))
            {
                GenericMenu menu = new GenericMenu();
                menu.AddItem(new GUIContent("Validate"), false, () =>
                {
                    List<string> issues = dg.Validate();
                    if (issues.Count == 0)
                        EditorUtility.DisplayDialog("Validation", "No issues found.", "OK");
                    else
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine($"<b>{dg.name}</b> validation issues:");
                        for (int i = 0; i < issues.Count; i++)
                            sb.AppendLine(issues[i]);
                        Debug.LogWarning(sb.ToString(), dg);
                        EditorUtility.DisplayDialog("Validation", $"{issues.Count} issue(s) found. See console for details.", "OK");
                    }
                });
                menu.AddItem(new GUIContent("Generate Loc Keys"), false, () =>
                {
                    int count = 0;
                    for (int i = 0; i < dg.nodes.Count; i++)
                    {
                        if (dg.nodes[i] is DialogueNode dn)
                            count += GenerateKeysForNode(dn, dg.name);
                        if (dg.nodes[i] is QuestNode qn && string.IsNullOrEmpty(qn.locKey))
                        {
                            qn.locKey = $"{dg.name}_{qn.GetType().Name}_{System.Guid.NewGuid().ToString("N")[..8]}";
                            count++;
                        }
                    }
                    EditorUtility.SetDirty(dg);
                    AssetDatabase.SaveAssets();
                    EditorUtility.DisplayDialog("Generate Keys", $"{count} key(s) generated.", "OK");
                });
                menu.ShowAsContext();
            }
            GUILayout.EndArea();
        }

        public override void AddContextMenuItems(GenericMenu menu, Type compatibleType = null, NodePort.IO direction = NodePort.IO.Input)
        {
            base.AddContextMenuItems(menu, null, direction);
        }

        private static int GenerateKeysForNode(DialogueNode dn, string graphName)
        {
            int count = 0;
            if (string.IsNullOrEmpty(dn.locKey))
            {
                dn.locKey = $"{graphName}_{dn.GetType().Name}_{System.Guid.NewGuid().ToString("N")[..8]}";
                count++;
            }
            if (string.IsNullOrEmpty(dn.speakerLocKey) && !string.IsNullOrEmpty(dn.speakerName))
            {
                dn.speakerLocKey = $"{graphName}_{dn.GetType().Name}_{System.Guid.NewGuid().ToString("N")[..8]}_speaker";
                count++;
            }
            if (dn.choices != null)
            {
                for (int i = 0; i < dn.choices.Count; i++)
                {
                    if (string.IsNullOrEmpty(dn.choices[i].locKey))
                    {
                        dn.choices[i].locKey = $"{graphName}_Choice_{System.Guid.NewGuid().ToString("N")[..8]}";
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
