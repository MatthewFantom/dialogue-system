using System.Collections.Generic;
using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [System.Serializable]
    public class Choice
    {
        public string text;
        public string locKey;
    }

    [CreateNodeMenu("Dialogue/Node", 0)]
    public class DialogueNode : Node
    {
        [Input(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode input;

        public string speakerName;
        public string speakerLocKey;

        [TextArea(3, 10)]
        public string text;
        public string locKey;

        [Output(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode continueOutput;

        [Output(dynamicPortList = true)]
        public List<Choice> choices = new List<Choice>();

        public override object GetValue(NodePort port)
        {
            return this;
        }

        public DialogueNode GetNextChoiceDialogueNode(int index)
        {
            var port = GetOutputPort($"choices {index}");
            if (port == null || !port.IsConnected) return null;
            return port.Connection.node as DialogueNode;
        }

        public BabahNode.Node GetNextChoiceNode(int index)
        {
            var port = GetOutputPort($"choices {index}");
            if (port == null || !port.IsConnected) return null;
            return port.Connection.node;
        }

        public BabahNode.Node GetContinueNode()
        {
            var port = GetOutputPort("continueOutput");
            if (port != null && port.IsConnected)
                return port.Connection.node;
            return null;
        }
    }
}
