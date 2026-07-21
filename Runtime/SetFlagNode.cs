using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [CreateNodeMenu("Logic/Set Flag", 12)]
    [NodeTint("#4488cc")]
    public class SetFlagNode : Node
    {
        [Input(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode input;

        public string flagName;
        public bool flagValue = true;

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
