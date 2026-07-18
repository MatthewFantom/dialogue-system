using UnityEditor;
using UnityEngine;
using BabahNode;
using BabahNodeEditor;

namespace BabahWork.Dialogue.Editor
{
    [CustomNodeEditor(typeof(DialogueNode))]
    public class DialogueNodeEditor : NodeEditor
    {
        public override void OnHeaderGUI()
        {
            DialogueNode dn = target as DialogueNode;
            if (dn == null) return;

            string title = string.IsNullOrEmpty(dn.speakerName) ? "Dialogue" : dn.speakerName;
            GUILayout.Label(title, NodeEditorResources.styles.nodeHeader, GUILayout.Height(30));
        }

        public override void OnBodyGUI() { base.OnBodyGUI(); }
    }

    [CustomNodeEditor(typeof(QuestNode))]
    public class QuestNodeEditor : NodeEditor
    {
        public override Color GetTint()
        {
            return base.GetTint();
        }

        public override void OnBodyGUI()
        {
            QuestNode qn = target as QuestNode;
            if (qn == null) return;

            serializedObject.Update();

            NodeEditorGUILayout.PortField(new GUIContent("Input"), target.GetInputPort("input"), GUILayout.Width(100));

            EditorGUILayout.PropertyField(serializedObject.FindProperty("questEventName"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("locKey"));

            NodeEditorGUILayout.PortField(new GUIContent("Output"), target.GetOutputPort("output"), GUILayout.Width(100));

            serializedObject.ApplyModifiedProperties();
        }
    }
}
