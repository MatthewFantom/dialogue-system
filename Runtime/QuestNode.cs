using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [CreateNodeMenu("Logic/Quest", 11)]
    [NodeTint("#44aacc")]
    public class QuestNode : Node
    {
        [Input(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode input;

        public string questEventName;
        public string locKey;

        [Output(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode output;

        public override object GetValue(NodePort port)
        {
            return null;
        }

        public BabahNode.Node GetNextNode()
        {
            var port = GetOutputPort("output");
            if (port != null && port.IsConnected)
                return port.Connection.node;
            return null;
        }
    }
}
