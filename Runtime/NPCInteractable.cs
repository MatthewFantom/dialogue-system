using BabahWork.Dialogue;
using UnityEngine;

namespace BabahWork.Interaction
{
    public class NPCInteractable : Interactable
    {
        [Header("NPC Settings")]
        [SerializeField] private DialogueGraph _dialogueGraph;
        [SerializeField] private Transform _cameraLookTarget;

        private DialogueRunner _runner;

        public override void OnInteract(GameObject interactor)
        {
            if (_runner == null)
                _runner = FindObjectOfType<DialogueRunner>();

            if (_runner == null)
            {
                Debug.LogWarning($"[NPC] DialogueRunner not found in scene");
                return;
            }

            if (_dialogueGraph == null)
            {
                Debug.LogWarning($"[NPC] dialogueGraph is not assigned");
                return;
            }

            var startNode = _dialogueGraph.StartNode();
            if (startNode != null)
                _runner.StartDialogue(startNode, _cameraLookTarget);
            else
                Debug.LogWarning($"[NPC] no start node in dialogue graph");
        }
    }
}
