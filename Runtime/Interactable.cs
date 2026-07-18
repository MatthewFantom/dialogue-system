using UnityEngine;

namespace BabahWork.Interaction
{
    public abstract class Interactable : MonoBehaviour
    {
        [Header("Interaction")]
        public KeyCode interactKey = KeyCode.E;
        public float detectionRadius = 3f;
        public bool canInteract = true;

        public abstract void OnInteract(GameObject interactor);

        public virtual void OnEnterRange(GameObject interactor) { }
        public virtual void OnExitRange(GameObject interactor) { }
    }
}
