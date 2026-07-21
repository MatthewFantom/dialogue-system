using UnityEngine;
using BabahWork.Interaction;

namespace BabahWork.Dialogue.Demo
{
    public class DemoPlayer : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 3f;
        public float lookSensitivity = 2f;

        [Header("Interaction")]
        public float interactRange = 4f;
        public KeyCode interactKey = KeyCode.E;

        private Camera _cam;
        private Rigidbody _rb;
        private float _xRotation;
        private Interactable _currentTarget;

        private void Awake()
        {
            _cam = GetComponentInChildren<Camera>();
            _rb = GetComponent<Rigidbody>();
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void FixedUpdate()
        {
            float x = Input.GetAxisRaw("Horizontal");
            float z = Input.GetAxisRaw("Vertical");
            Vector3 move = (transform.right * x + transform.forward * z).normalized * walkSpeed;
            _rb.velocity = new Vector3(move.x, _rb.velocity.y, move.z);
        }

        private void Update()
        {
            float mx = Input.GetAxis("Mouse X") * lookSensitivity;
            float my = Input.GetAxis("Mouse Y") * lookSensitivity;

            _xRotation -= my;
            _xRotation = Mathf.Clamp(_xRotation, -90f, 90f);

            _cam.transform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mx);

            LookForInteractable();

            if (_currentTarget != null && Input.GetKeyDown(interactKey))
                _currentTarget.OnInteract(gameObject);
        }

        private void LookForInteractable()
        {
            Ray ray = new Ray(_cam.transform.position, _cam.transform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, interactRange))
            {
                Interactable interactable = hit.collider.GetComponentInParent<Interactable>();
                if (interactable != null && interactable.canInteract)
                {
                    if (_currentTarget != interactable)
                    {
                        _currentTarget?.OnExitRange(gameObject);
                        _currentTarget = interactable;
                        _currentTarget.OnEnterRange(gameObject);
                    }
                    return;
                }
            }

            if (_currentTarget != null)
            {
                _currentTarget.OnExitRange(gameObject);
                _currentTarget = null;
            }
        }
    }
}
