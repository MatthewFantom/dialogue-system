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
        public RectTransform panel;
        public CanvasGroup panelGroup;
        public TextMeshProUGUI speakerText;
        public TextMeshProUGUI dialogueText;
        public RectTransform choicesContainer;
        public GameObject choiceButtonPrefab;

        [Header("Animation")]
        public float fadeDuration = 0.5f;
        public float textFadeDuration = 0.3f;

        [Header("Buttons")]
        public Color hoverColor = Color.yellow;

        [Header("Freeze")]
        public MonoBehaviour[] freezeComponents;
        public bool autoFreezeCursor = true;

        [Header("Camera Zoom")]
        public Transform cameraHolder;
        public float zoomDistance = 1.5f;
        public float zoomSpeed = 2f;

        [Header("Continue")]
        public string continueButtonText = "→";
        public bool continueOnClickPanel = true;

        [Header("Localization")]
        public string startupLanguage = "ru";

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
        private Coroutine _activeCoroutine;

        private void Awake()
        {
            if (panelGroup != null)
                panelGroup.alpha = 0f;
        }

        private void Start()
        {
            if (LocalizationManager.Instance != null)
            {
                LocalizationManager.Instance.SetLanguage(startupLanguage);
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

            if (_lookTarget != null && cameraHolder != null)
            {
                _originalCamPos = cameraHolder.position;
                _originalCamRot = cameraHolder.rotation;
                _zoomCoroutine = StartCoroutine(ZoomToTarget());
            }

            if (panelGroup != null)
                panelGroup.alpha = 0f;
            _activeCoroutine = StartCoroutine(ShowPanel());
        }

        private IEnumerator ZoomToTarget()
        {
            Vector3 startPos = cameraHolder.position;
            Quaternion startRot = cameraHolder.rotation;

            Vector3 dir = (_lookTarget.position - cameraHolder.position).normalized;
            Vector3 targetPos = _lookTarget.position - dir * zoomDistance;
            Quaternion targetRot = Quaternion.LookRotation(_lookTarget.position - targetPos);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime * zoomSpeed;
                float s = Mathf.SmoothStep(0f, 1f, t);
                cameraHolder.position = Vector3.Lerp(startPos, targetPos, s);
                cameraHolder.rotation = Quaternion.Slerp(startRot, targetRot, s);
                yield return null;
            }
            cameraHolder.position = targetPos;
            cameraHolder.rotation = targetRot;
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
                t += Time.deltaTime / fadeDuration;
                float s = Mathf.SmoothStep(0f, 1f, t);
                panelGroup.alpha = Mathf.LerpUnclamped(alphaFrom, alphaTo, s);
                yield return null;
            }
            panelGroup.alpha = alphaTo;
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

            if (speakerText != null)
            {
                string speakerName = Localize(node.speakerLocKey, node.speakerName);
                speakerText.text = speakerName;
            }

            if (dialogueText != null)
            {
                string localized = Localize(node.locKey, node.text);
                dialogueText.text = localized;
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
                GameObject btnObj = Instantiate(choiceButtonPrefab, choicesContainer);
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
                hover.hoverColor = hoverColor;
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
            if (continueOnClickPanel && panel != null)
            {
                if (panel.GetComponent<Image>() == null && panel.GetComponent<TextMeshProUGUI>() == null)
                {
                    Image img = panel.gameObject.AddComponent<Image>();
                    img.color = Color.clear;
                    img.raycastTarget = true;
                }

                Button panelBtn = panel.GetComponent<Button>();
                if (panelBtn == null)
                    panelBtn = panel.gameObject.AddComponent<Button>();
                panelBtn.transition = Selectable.Transition.None;
                panelBtn.onClick.RemoveAllListeners();
                panelBtn.onClick.AddListener(() =>
                {
                    ClearChoices();
                    OnChoiceSelected(targetNode);
                });
                _activeButtons.Add(panelBtn.gameObject);
            }
            else
            {
                GameObject btnObj = Instantiate(choiceButtonPrefab, choicesContainer);
                btnObj.name = "Continue";

                TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = continueButtonText;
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

            if (dialogueText != null)
            {
                float t = 0f;
                float startAlpha = dialogueText.alpha;
                while (t < 1f)
                {
                    t += Time.deltaTime / textFadeDuration;
                    dialogueText.alpha = Mathf.LerpUnclamped(startAlpha, 0f, t);
                    yield return null;
                }
                dialogueText.alpha = 0f;
            }

            BabahNode.Node resolved = ResolveNode(nextNode);

            if (resolved is DialogueNode dn)
            {
                DisplayNode(dn);
                if (dialogueText != null)
                {
                    float t = 0f;
                    while (t < 1f)
                    {
                        t += Time.deltaTime / textFadeDuration;
                        dialogueText.alpha = Mathf.LerpUnclamped(0f, 1f, t);
                        yield return null;
                    }
                    dialogueText.alpha = 1f;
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

            if (speakerText != null)
                speakerText.text = string.Empty;

            if (dialogueText != null)
                dialogueText.text = string.Empty;

            _activeCoroutine = StartCoroutine(EndSequence());
        }

        private IEnumerator EndSequence()
        {
            if (cameraHolder != null && _lookTarget != null)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime * zoomSpeed;
                    float s = Mathf.SmoothStep(0f, 1f, t);
                    cameraHolder.position = Vector3.Lerp(cameraHolder.position, _originalCamPos, s);
                    cameraHolder.rotation = Quaternion.Slerp(cameraHolder.rotation, _originalCamRot, s);
                    yield return null;
                }
                cameraHolder.position = _originalCamPos;
                cameraHolder.rotation = _originalCamRot;
                _lookTarget = null;
            }

            Unfreeze();

            yield return HidePanel();

            _isDialogueActive = false;
        }

        private void ClearChoices()
        {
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
            foreach (var comp in freezeComponents)
            {
                if (comp != null)
                    comp.enabled = false;
            }

            if (autoFreezeCursor)
            {
                _wasCursorVisible = Cursor.visible;
                _prevLockState = Cursor.lockState;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void Unfreeze()
        {
            foreach (var comp in freezeComponents)
            {
                if (comp != null)
                    comp.enabled = true;
            }

            if (autoFreezeCursor)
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
