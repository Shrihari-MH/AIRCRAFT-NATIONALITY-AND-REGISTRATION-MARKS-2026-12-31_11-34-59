using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace NationalityMarks.UI
{
    /// <summary>
    /// Displays a warning dialog when a learner attempts to access or proceed through
    /// Steps 4-9 before selecting a country on Step 03.
    /// Supports placement directly in the scene hierarchy under Canvas as "CountryWarningDialogRoot",
    /// with automatic fallback to runtime creation if missing.
    /// </summary>
    public class Nationality_CountryWarningDialog : MonoBehaviour
    {
        public static Nationality_CountryWarningDialog Instance { get; private set; }

        [Header("Hierarchy References")]
        [SerializeField] private GameObject dialogRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button dismissButton;
        [SerializeField] private Button backdropButton;

        private Action _onDismissAction;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeReferences();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void InitializeReferences()
        {
            if (dialogRoot == null)
            {
                if (gameObject.name == "CountryWarningDialogRoot")
                {
                    dialogRoot = gameObject;
                }
                else
                {
                    var child = transform.Find("CountryWarningDialogRoot");
                    if (child != null)
                    {
                        dialogRoot = child.gameObject;
                    }
                    else
                    {
                        var found = GameObject.Find("CountryWarningDialogRoot");
                        if (found != null) dialogRoot = found;
                        else dialogRoot = gameObject;
                    }
                }
            }

            if (canvasGroup == null && dialogRoot != null)
            {
                canvasGroup = dialogRoot.GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = dialogRoot.AddComponent<CanvasGroup>();
            }

            if (messageText == null && dialogRoot != null)
            {
                var msgTransform = dialogRoot.transform.Find("Card/Message");
                if (msgTransform != null) messageText = msgTransform.GetComponent<TMP_Text>();
            }

            if (dismissButton == null && dialogRoot != null)
            {
                var btnTransform = dialogRoot.transform.Find("Card/Btn_SelectCountry");
                if (btnTransform != null) dismissButton = btnTransform.GetComponent<Button>();
            }

            if (backdropButton == null && dialogRoot != null)
            {
                var backTransform = dialogRoot.transform.Find("Backdrop");
                if (backTransform != null) backdropButton = backTransform.GetComponent<Button>();
            }

            if (dismissButton != null)
            {
                dismissButton.onClick.RemoveListener(Hide);
                dismissButton.onClick.AddListener(Hide);
            }

            if (backdropButton != null)
            {
                backdropButton.onClick.RemoveListener(Hide);
                backdropButton.onClick.AddListener(Hide);
            }
        }

        public static void Show(string message = "Please select a country on Step 03 first to unlock this step.", Action onDismiss = null)
        {
            if (Instance == null)
            {
                Instance = FindFirstObjectByType<Nationality_CountryWarningDialog>(FindObjectsInactive.Include);
            }

            if (Instance == null)
            {
                var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
                foreach (var t in allTransforms)
                {
                    if (t != null && t.gameObject.name == "CountryWarningDialogRoot" && t.gameObject.scene.isLoaded)
                    {
                        Instance = t.GetComponent<Nationality_CountryWarningDialog>();
                        if (Instance == null)
                        {
                            Instance = t.gameObject.AddComponent<Nationality_CountryWarningDialog>();
                        }
                        break;
                    }
                }
            }

            if (Instance == null)
            {
                var targetCanvas = FindTargetCanvas();
                var go = new GameObject("CountryWarningDialogRoot");
                if (targetCanvas != null)
                {
                    go.transform.SetParent(targetCanvas.transform, false);
                }
                Instance = go.AddComponent<Nationality_CountryWarningDialog>();
                Instance.BuildDialogUIFallback();
            }

            Instance.ShowInternal(message, onDismiss);
        }

        private void ShowInternal(string message, Action onDismiss)
        {
            _onDismissAction = onDismiss;

            InitializeReferences();

            if (dialogRoot != null && dialogRoot.transform.Find("Card") == null)
            {
                BuildDialogUIFallback();
                InitializeReferences();
            }

            if (messageText != null)
            {
                messageText.text = message;
            }

            if (dialogRoot != null)
            {
                dialogRoot.SetActive(true);
                dialogRoot.transform.SetAsLastSibling();
            }
            else
            {
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
        }

        public void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }

            if (dialogRoot != null)
            {
                dialogRoot.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }

            var action = _onDismissAction;
            _onDismissAction = null;
            action?.Invoke();
        }

        private static Canvas FindTargetCanvas()
        {
            Canvas targetCanvas = null;
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    targetCanvas = c;
                    break;
                }
            }
            if (targetCanvas == null && canvases.Length > 0) targetCanvas = canvases[0];

            if (targetCanvas == null)
            {
                var canvasGO = new GameObject("WarningDialogCanvas");
                targetCanvas = canvasGO.AddComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.sortingOrder = 999;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>();
            }

            return targetCanvas;
        }

        private void BuildDialogUIFallback()
        {
            if (dialogRoot == null) dialogRoot = gameObject;

            var rootRect = dialogRoot.GetComponent<RectTransform>();
            if (rootRect == null) rootRect = dialogRoot.AddComponent<RectTransform>();

            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            canvasGroup = dialogRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = dialogRoot.AddComponent<CanvasGroup>();

            // Dark semi-transparent backdrop button
            var backdrop = new GameObject("Backdrop");
            var backRect = backdrop.AddComponent<RectTransform>();
            backRect.SetParent(rootRect, false);
            backRect.anchorMin = Vector2.zero;
            backRect.anchorMax = Vector2.one;
            backRect.offsetMin = Vector2.zero;
            backRect.offsetMax = Vector2.zero;
            var backImg = backdrop.AddComponent<Image>();
            backImg.color = new Color(0f, 0f, 0f, 0.72f);
            backdropButton = backdrop.AddComponent<Button>();
            backdropButton.onClick.AddListener(Hide);

            // Centered card
            var card = new GameObject("Card");
            var cardRect = card.AddComponent<RectTransform>();
            cardRect.SetParent(rootRect, false);
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(580f, 280f);
            cardRect.anchoredPosition = Vector2.zero;

            var cardImg = card.AddComponent<Image>();
            cardImg.color = new Color(0.08f, 0.12f, 0.18f, 0.98f); // MH Cockpit Dark Slate

            var outline = card.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.72f, 0.12f, 0.9f); // Amber Warning
            outline.effectDistance = new Vector2(2f, -2f);

            // Title
            var titleGO = new GameObject("Title");
            var titleRect = titleGO.AddComponent<RectTransform>();
            titleRect.SetParent(cardRect, false);
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -24f);
            titleRect.sizeDelta = new Vector2(-40f, 40f);

            var titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "<b><color=#F5B81F>!  COUNTRY SELECTION REQUIRED</color></b>";
            titleText.fontSize = 24;
            titleText.alignment = TextAlignmentOptions.Center;

            // Message text
            var msgGO = new GameObject("Message");
            var msgRect = msgGO.AddComponent<RectTransform>();
            msgRect.SetParent(cardRect, false);
            msgRect.anchorMin = new Vector2(0f, 0f);
            msgRect.anchorMax = new Vector2(1f, 1f);
            msgRect.pivot = new Vector2(0.5f, 0.5f);
            msgRect.anchoredPosition = new Vector2(0f, -8f);
            msgRect.sizeDelta = new Vector2(-60f, -110f);

            messageText = msgGO.AddComponent<TextMeshProUGUI>();
            messageText.text = "Please select a country on Step 03 first.\nThis step will unlock once a country is selected.";
            messageText.fontSize = 18;
            messageText.color = new Color(0.9f, 0.93f, 0.98f, 1f);
            messageText.alignment = TextAlignmentOptions.Center;

            // Button container
            var btnGO = new GameObject("Btn_SelectCountry");
            var btnRect = btnGO.AddComponent<RectTransform>();
            btnRect.SetParent(cardRect, false);
            btnRect.anchorMin = new Vector2(0.5f, 0f);
            btnRect.anchorMax = new Vector2(0.5f, 0f);
            btnRect.pivot = new Vector2(0.5f, 0f);
            btnRect.anchoredPosition = new Vector2(0f, 24f);
            btnRect.sizeDelta = new Vector2(240f, 48f);

            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = new Color(0.12f, 0.78f, 0.95f, 1f); // Cyan
            dismissButton = btnGO.AddComponent<Button>();
            dismissButton.onClick.AddListener(Hide);

            var btnTextGO = new GameObject("Text");
            var btnTextRect = btnTextGO.AddComponent<RectTransform>();
            btnTextRect.SetParent(btnRect, false);
            btnTextRect.anchorMin = Vector2.zero;
            btnTextRect.anchorMax = Vector2.one;
            btnTextRect.offsetMin = Vector2.zero;
            btnTextRect.offsetMax = Vector2.zero;

            var btnText = btnTextGO.AddComponent<TextMeshProUGUI>();
            btnText.text = "<b>GO TO STEP 03</b>";
            btnText.fontSize = 17;
            btnText.color = new Color(0.05f, 0.08f, 0.12f, 1f);
            btnText.alignment = TextAlignmentOptions.Center;

            dialogRoot.SetActive(false);
        }
    }
}
