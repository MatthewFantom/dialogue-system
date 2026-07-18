using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using BabahNode;

namespace BabahWork.Dialogue
{
    public class DialogueRunner : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private RectTransform _panel;
        [SerializeField] private CanvasGroup _panelGroup;
        [SerializeField] private TextMeshProUGUI _speakerText;
        [SerializeField] private TextMeshProUGUI _dialogueText;
        [SerializeField] private RectTransform _choicesContainer;
        [SerializeField] private GameObject _choiceButtonPrefab;

        [Header("Animation")]
        [SerializeField] private float _fadeDuration = 0.5f;
        [SerializeField] private float _textFadeDuration = 0.3f;

        [Header("Buttons")]
        [SerializeField] private Color _hoverColor = Color.yellow;

        [Header("Freeze")]
        [SerializeField] private MonoBehaviour[] _freezeComponents;
        [SerializeField] private bool _autoFreezeCursor = true;

        [Header("Camera Zoom")]
        [SerializeField] private Transform _cameraHolder;
        [SerializeField] private float _zoomDistance = 1.5f;
        [SerializeField] private float _zoomSpeed = 2f;

        [Header("Continue")]
        [SerializeField] private string _continueButtonText = "→";
        [SerializeField] private bool _continueOnClickPanel = true;

        [Header("Localization")]
        [SerializeField] private string _startupLanguage = "ru";

        [Header("Events")]
        public UnityEngine.Events.UnityEvent<string> onDialogueEvent;

        private BabahNode.Node _currentNode;
        private Transform _lookTarget;
        private Vector3 _originalCamPos;
        private Quaternion _originalCamRot;
        private Coroutine _zoomCoroutine;
        private bool _isDialogueActive;
        private bool _wasCursorVisible;
        private CursorLockMode _prevLockState;
        private readonly List<GameObject> _activeButtons = new();
        private Button _activePanelButton;
        private Coroutine _activeCoroutine;

        private void Awake()
        {
            if (_panelGroup != null)
                _panelGroup.alpha = 0f;
        }

        private void Start()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.SetLanguage(_startupLanguage);
                LocalizationManager.OnLanguageChanged += RefreshCurrentNode;
            }
        }

        private void OnDestroy()
        {
            LocalizationManager.OnLanguageChanged -= RefreshCurrentNode;
            if (_isDialogueActive)
                Unfreeze();
        }

        private void RefreshCurrentNode()
        {
            DialogueNode dn = _currentNode as DialogueNode;
            if (dn != null)
                DisplayNode(dn);
        }

        public void StartDialogue(BabahNode.Node startNode, Transform lookTarget = null)
        {
            if (startNode == null)
            {
                Debug.LogError("[DialogueRunner] startNode is null");
                return;
            }

            if (_isDialogueActive) return;

            _isDialogueActive = true;
            _currentNode = startNode;
            _lookTarget = lookTarget;
            StopAllCoroutines();

            Freeze();

            if (_lookTarget != null && _cameraHolder != null)
            {
                _originalCamPos = _cameraHolder.position;
                _originalCamRot = _cameraHolder.rotation;
                _zoomCoroutine = StartCoroutine(ZoomToTarget());
            }

            if (_panelGroup != null)
                _panelGroup.alpha = 0f;
            _activeCoroutine = StartCoroutine(ShowPanel());
        }

        private IEnumerator ZoomToTarget()
        {
            Vector3 startPos = _cameraHolder.position;
            Quaternion startRot = _cameraHolder.rotation;

            Vector3 dir = (_lookTarget.position - _cameraHolder.position).normalized;
            Vector3 targetPos = _lookTarget.position - dir * _zoomDistance;
            Quaternion targetRot = Quaternion.LookRotation(_lookTarget.position - targetPos);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * _zoomSpeed;
                float s = Mathf.SmoothStep(0f, 1f, t);
                _cameraHolder.position = Vector3.Lerp(startPos, targetPos, s);
                _cameraHolder.rotation = Quaternion.Slerp(startRot, targetRot, s);
                yield return null;
            }
            _cameraHolder.position = targetPos;
            _cameraHolder.rotation = targetRot;
        }

        private IEnumerator ShowPanel()
        {
            _currentNode = ResolveNode(_currentNode);
            DialogueNode dn = _currentNode as DialogueNode;
            if (dn == null)
            {
                OnDialogueEnd();
                yield break;
            }

            DisplayNode(dn);
            yield return FadePanel(0f, 1f);
        }

        private IEnumerator HidePanel()
        {
            ClearChoices();
            yield return FadePanel(1f, 0f);
        }

        private IEnumerator FadePanel(float alphaFrom, float alphaTo)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / _fadeDuration;
                float s = Mathf.SmoothStep(0f, 1f, t);
                _panelGroup.alpha = Mathf.LerpUnclamped(alphaFrom, alphaTo, s);
                yield return null;
            }
            _panelGroup.alpha = alphaTo;
        }

        private BabahNode.Node ResolveNode(BabahNode.Node node)
        {
            int safety = 100;
            while (node != null)
            {
                if (node is SetFlagNode sf)
                {
                    DialogueFlags.Set(sf.flagName, sf.flagValue);
                    node = sf.GetNextNode();
                }
                else if (node is BranchNode br)
                {
                    node = br.Evaluate();
                }
                else if (node is QuestNode qn)
                {
                    onDialogueEvent?.Invoke(qn.questEventName);
                    node = qn.GetNextNode();
                }
                else if (node is DialogueNode)
                {
                    return node;
                }
                else if (node is DialogueEndNode)
                {
                    return null;
                }
                else
                {
                    return node;
                }

                if (--safety <= 0)
                {
                    Debug.LogError("[DialogueRunner] Loop detected in logic nodes");
                    return null;
                }
            }
            return null;
        }

        private void DisplayNode(DialogueNode node)
        {
            if (node == null)
            {
                OnDialogueEnd();
                return;
            }

            _currentNode = node;

            if (_speakerText != null)
            {
                string speakerName = Localize(node.speakerLocKey, node.speakerName);
                _speakerText.text = speakerName;
            }

            if (_dialogueText != null)
            {
                string localized = Localize(node.locKey, node.text);
                _dialogueText.text = localized;
            }

            ClearChoices();

            if (node.choices != null && node.choices.Count > 0)
            {
                ShowChoiceButtons(node);
                return;
            }

            BabahNode.Node continueNode = node.GetContinueNode();
            if (continueNode != null)
            {
                ShowContinueButton(continueNode);
                return;
            }

            OnDialogueEnd();
            return;
        }

        private void ShowChoiceButtons(DialogueNode node)
        {
            for (int i = 0; i < node.choices.Count; i++)
            {
                int index = i;
                GameObject btnObj = Instantiate(_choiceButtonPrefab, _choicesContainer);
                btnObj.name = $"Choice_{index}";

                Transform textChild = btnObj.transform.Find("DialogText");
                Transform imageChild = btnObj.transform.Find("Image");

                TextMeshProUGUI btnText = textChild != null ? textChild.GetComponent<TextMeshProUGUI>() : null;
                Image bgImage = imageChild != null ? imageChild.GetComponent<Image>() : null;

                if (btnText == null)
                    btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (bgImage == null)
                    bgImage = btnObj.GetComponentInChildren<Image>();

                if (btnText != null)
                {
                    string choiceText = Localize(node.choices[index].locKey, node.choices[index].text);
                    btnText.text = choiceText;
                    btnText.raycastTarget = false;
                }

                HoverColorChanger hover = btnObj.AddComponent<HoverColorChanger>();
                hover.hoverColor = _hoverColor;
                hover.Setup(btnText, bgImage);

                Button button = btnObj.GetComponent<Button>();
                if (button != null)
                {
                    button.transition = Selectable.Transition.None;

                    BabahNode.Node next = node.GetNextChoiceNode(index);
                    if (next != null)
                        button.onClick.AddListener(() => OnChoiceSelected(next));
                    else
                        button.onClick.AddListener(OnDialogueEnd);
                }

                _activeButtons.Add(btnObj);
            }
        }

        private void ShowContinueButton(BabahNode.Node targetNode)
        {
            if (_continueOnClickPanel && _panel != null)
            {
                if (_panel.GetComponent<Image>() == null && _panel.GetComponent<TextMeshProUGUI>() == null)
                {
                    Image img = _panel.gameObject.AddComponent<Image>();
                    img.color = Color.clear;
                    img.raycastTarget = true;
                }

                Button panelBtn = _panel.GetComponent<Button>();
                if (panelBtn == null)
                    panelBtn = _panel.gameObject.AddComponent<Button>();
                panelBtn.transition = Selectable.Transition.None;
                panelBtn.onClick.RemoveAllListeners();
                panelBtn.onClick.AddListener(() =>
                {
                    ClearChoices();
                    OnChoiceSelected(targetNode);
                });
                _activePanelButton = panelBtn;
            }
            else
            {
                GameObject btnObj = Instantiate(_choiceButtonPrefab, _choicesContainer);
                btnObj.name = "Continue";

                TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = _continueButtonText;
                    btnText.raycastTarget = false;
                }

                HoverColorChanger hover = btnObj.AddComponent<HoverColorChanger>();
                hover.Setup(btnText, null);

                Button button = btnObj.GetComponent<Button>();
                if (button != null)
                {
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() => OnChoiceSelected(targetNode));
                }

                _activeButtons.Add(btnObj);
            }
        }

        private void OnChoiceSelected(BabahNode.Node nextNode)
        {
            if (nextNode == null)
            {
                OnDialogueEnd();
                return;
            }

            StartCoroutine(TransitionToNode(nextNode));
        }

        private IEnumerator TransitionToNode(BabahNode.Node nextNode)
        {
            ClearChoices();

            if (_dialogueText != null)
            {
                float t = 0f;
                float startAlpha = _dialogueText.alpha;
                while (t < 1f)
                {
                    t += Time.deltaTime / _textFadeDuration;
                    _dialogueText.alpha = Mathf.LerpUnclamped(startAlpha, 0f, t);
                    yield return null;
                }
                _dialogueText.alpha = 0f;
            }

            BabahNode.Node resolved = ResolveNode(nextNode);

            if (resolved is DialogueNode dn)
            {
                DisplayNode(dn);
                if (_dialogueText != null)
                {
                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.deltaTime / _textFadeDuration;
                        _dialogueText.alpha = Mathf.LerpUnclamped(0f, 1f, t);
                        yield return null;
                    }
                    _dialogueText.alpha = 1f;
                }
            }
            else
            {
                OnDialogueEnd();
            }
        }

        private void OnDialogueEnd()
        {
            if (_activeCoroutine != null)
                StopCoroutine(_activeCoroutine);

            if (_zoomCoroutine != null)
                StopCoroutine(_zoomCoroutine);

            if (_speakerText != null)
                _speakerText.text = string.Empty;

            if (_dialogueText != null)
                _dialogueText.text = string.Empty;

            _activeCoroutine = StartCoroutine(EndSequence());
        }

        private IEnumerator EndSequence()
        {
            if (_cameraHolder != null && _lookTarget != null)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * _zoomSpeed;
                    float s = Mathf.SmoothStep(0f, 1f, t);
                    _cameraHolder.position = Vector3.Lerp(_cameraHolder.position, _originalCamPos, s);
                    _cameraHolder.rotation = Quaternion.Slerp(_cameraHolder.rotation, _originalCamRot, s);
                    yield return null;
                }
                _cameraHolder.position = _originalCamPos;
                _cameraHolder.rotation = _originalCamRot;
                _lookTarget = null;
            }

            Unfreeze();

            yield return HidePanel();

            _isDialogueActive = false;
        }

        private void ClearChoices()
        {
            if (_activePanelButton != null)
            {
                _activePanelButton.onClick.RemoveAllListeners();
                _activePanelButton = null;
            }

            foreach (GameObject btn in _activeButtons)
            {
                if (btn != null)
                {
                    Button b = btn.GetComponent<Button>();
                    if (b != null)
                        b.onClick.RemoveAllListeners();
                    Destroy(btn);
                }
            }
            _activeButtons.Clear();
        }

        private void Freeze()
        {
            foreach (var comp in _freezeComponents)
            {
                if (comp != null)
                    comp.enabled = false;
            }

            if (_autoFreezeCursor)
            {
                _wasCursorVisible = Cursor.visible;
                _prevLockState = Cursor.lockState;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void Unfreeze()
        {
            foreach (var comp in _freezeComponents)
            {
                if (comp != null)
                    comp.enabled = true;
            }

            if (_autoFreezeCursor)
            {
                Cursor.visible = _wasCursorVisible;
                Cursor.lockState = _prevLockState;
            }
        }

        private string Localize(string locKey, string fallback)
        {
            if (LocalizationManager.Instance != null && !string.IsNullOrEmpty(locKey))
                return LocalizationManager.Instance.Get(locKey, fallback);
            return fallback;
        }
    }
}
