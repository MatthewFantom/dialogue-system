using UnityEngine;
using BabahNode;

namespace BabahWork.Dialogue
{
    [CreateNodeMenu("Dialogue/End", 1)]
    [NodeTint("#cc3333")]
    public class DialogueEndNode : Node
    {
        [Input(ShowBackingValue.Never, ConnectionType.Multiple, TypeConstraint.None)]
        public DialogueNode input;

        public override object GetValue(NodePort port)
        {
            return null;
        }
    }
}
