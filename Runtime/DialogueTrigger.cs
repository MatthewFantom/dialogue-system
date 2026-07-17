using UnityEngine;

namespace BabahWork.Dialogue
{
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("Dialogue")]
        public DialogueGraph dialogueGraph;

        [Header("Trigger Settings")]
        public bool autoStart = false;
        public bool oneTime = true;
        public KeyCode interactKey = KeyCode.E;

        private bool _used;
        private bool _playerInRange;
        private DialogueRunner _runner;

        private void Start()
        {
            if (_runner == null)
                _runner = FindObjectOfType<DialogueRunner>();

            if (autoStart && _runner != null)
            {
                _used = true;
                var start = dialogueGraph != null ? dialogueGraph.StartNode() : null;
                if (start != null)
                    _runner.StartDialogue(start);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _playerInRange = true;

            if (autoStart && !_used && _runner != null)
            {
                _used = true;
                var start = dialogueGraph != null ? dialogueGraph.StartNode() : null;
                if (start != null)
                    _runner.StartDialogue(start);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInRange = false;
        }

        private void Update()
        {
            if (_playerInRange && !_used && Input.GetKeyDown(interactKey))
            {
                _used = oneTime;
                StartDialogue();
            }
        }

        public void StartDialogue()
        {
            if (_runner == null)
            {
                _runner = FindObjectOfType<DialogueRunner>();
                if (_runner == null)
                {
                    Debug.LogWarning("DialogueRunner not found in scene");
                    return;
                }
            }

            var start = dialogueGraph != null ? dialogueGraph.StartNode() : null;
            if (start != null)
                _runner.StartDialogue(start);
            else
                Debug.LogWarning("No start node found in dialogue graph");
        }
    }
}
