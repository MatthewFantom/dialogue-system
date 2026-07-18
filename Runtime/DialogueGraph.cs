using System.Collections.Generic;
using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [CreateAssetMenu(menuName = "BabahWork/Dialogue Graph", fileName = "NewDialogueGraph")]
    public class DialogueGraph : NodeGraph
    {
        public override Node AddNode(System.Type type)
        {
            Node node = base.AddNode(type);

            if (node is DialogueNode dn)
            {
                if (string.IsNullOrEmpty(dn.locKey))
                    dn.locKey = $"{name}_{type.Name}_{System.Guid.NewGuid().ToString("N")[..8]}";
                if (string.IsNullOrEmpty(dn.speakerLocKey) && !string.IsNullOrEmpty(dn.speakerName))
                    dn.speakerLocKey = $"{name}_{type.Name}_{System.Guid.NewGuid().ToString("N")[..8]}_speaker";
                if (dn.choices != null)
                {
                    for (int i = 0; i < dn.choices.Count; i++)
                    {
                        if (string.IsNullOrEmpty(dn.choices[i].locKey))
                            dn.choices[i].locKey = $"{name}_Choice_{System.Guid.NewGuid().ToString("N")[..8]}";
                    }
                }
            }

            if (node is QuestNode qn && string.IsNullOrEmpty(qn.locKey))
                qn.locKey = $"{name}_{type.Name}_{System.Guid.NewGuid().ToString("N")[..8]}";

            return node;
        }

        public BabahNode.Node StartNode()
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                bool hasInput = false;
                foreach (var port in node.Ports)
                {
                    if (port.IsInput && port.IsConnected) { hasInput = true; break; }
                }
                if (!hasInput)
                    return node;
            }
            return null;
        }

        public List<string> Validate()
        {
            List<string> issues = new List<string>();

            if (nodes == null || nodes.Count == 0)
            {
                issues.Add("Graph is empty — no nodes.");
                return issues;
            }

            if (StartNode() == null)
                issues.Add("No start node found (every node has an input connection).");

            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node == null) continue;

                string prefix = $"[{node.name}] ";

                if (node is DialogueNode dn)
                    ValidateDialogueNode(dn, prefix, issues);
                else if (node is BranchNode br)
                    ValidateBranchNode(br, prefix, issues);
                else if (node is SetFlagNode sf)
                    ValidateSetFlagNode(sf, prefix, issues);
                else if (node is QuestNode qn)
                    ValidateQuestNode(qn, prefix, issues);
            }

            return issues;
        }

        private void ValidateDialogueNode(DialogueNode dn, string prefix, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(dn.speakerName))
                issues.Add(prefix + "Speaker name is empty.");
            if (string.IsNullOrWhiteSpace(dn.text))
                issues.Add(prefix + "Dialogue text is empty.");
            if ((dn.choices == null || dn.choices.Count == 0) && dn.GetContinueNode() == null)
                issues.Add(prefix + "No choices and no continue connection — dialogue will end here.");
        }

        private void ValidateBranchNode(BranchNode br, string prefix, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(br.flagName))
                issues.Add(prefix + "Flag name is empty.");
            if (br.GetTrueNode() == null)
                issues.Add(prefix + "True path is not connected.");
            if (br.GetFalseNode() == null)
                issues.Add(prefix + "False path is not connected.");
        }

        private void ValidateSetFlagNode(SetFlagNode sf, string prefix, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(sf.flagName))
                issues.Add(prefix + "Flag name is empty.");
        }

        private void ValidateQuestNode(QuestNode qn, string prefix, List<string> issues)
        {
            if (string.IsNullOrWhiteSpace(qn.questEventName))
                issues.Add(prefix + "Quest event name is empty.");
        }
    }
}
