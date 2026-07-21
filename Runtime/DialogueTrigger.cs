using UnityEngine;

namespace BabahWork.Dialogue
{
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField] private DialogueGraph _dialogueGraph;

        [Header("Trigger Settings")]
        [SerializeField] private bool _autoStart = false;
        [SerializeField] private bool _oneTime = true;
        [SerializeField] private KeyCode _interactKey = KeyCode.E;

        private bool _used;
        private bool _playerInRange;
        private DialogueRunner _runner;

        private void Start()
        {
            if (_runner == null)
                _runner = FindObjectOfType<DialogueRunner>();

            if (_autoStart && _runner != null)
            {
                _used = true;
                var start = _dialogueGraph != null ? _dialogueGraph.StartNode() : null;
                if (start != null)
                    _runner.StartDialogue(start);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            _playerInRange = true;

            if (_autoStart && !_used && _runner != null)
            {
                _used = true;
                var start = _dialogueGraph != null ? _dialogueGraph.StartNode() : null;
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
            if (_playerInRange && !_used && Input.GetKeyDown(_interactKey))
            {
                _used = _oneTime;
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

            var start = _dialogueGraph != null ? _dialogueGraph.StartNode() : null;
            if (start != null)
                _runner.StartDialogue(start);
            else
                Debug.LogWarning("No start node found in dialogue graph");
        }
    }
}
