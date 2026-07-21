using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [CreateNodeMenu("Logic/Branch", 10)]
    [NodeTint("#44aa66")]
    public class BranchNode : Node
    {
        [Input(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode input;

        public string flagName;

        [Output(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode truePath;

        [Output(ShowBackingValue.Never, ConnectionType.Override, TypeConstraint.None)]
        public DialogueNode falsePath;

        public override object GetValue(NodePort port)
        {
            return null;
        }

        public BabahNode.Node GetTrueNode()
        {
            var port = GetOutputPort("truePath");
            if (port != null && port.IsConnected)
                return port.Connection.node;
            return null;
        }

        public BabahNode.Node GetFalseNode()
        {
            var port = GetOutputPort("falsePath");
            if (port != null && port.IsConnected)
                return port.Connection.node;
            return null;
        }

        public BabahNode.Node Evaluate()
        {
            bool val = DialogueFlags.Has(flagName);
            return val ? GetTrueNode() : GetFalseNode();
        }
    }
}
