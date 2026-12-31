using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using NationalityMarks.UI;

[InitializeOnLoad]
public static class SetupWarningAndSlide3Cam
{
    static SetupWarningAndSlide3Cam()
    {
        EditorApplication.delayCall += AutoRunIfMissing;
        EditorSceneManager.sceneOpened += (s, mode) => AutoRunIfMissing();
    }

    private static void AutoRunIfMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS") return;

        bool needsWarningRoot = Object.FindFirstObjectByType<Nationality_CountryWarningDialog>(FindObjectsInactive.Include) == null;
        var camCtrl = Object.FindFirstObjectByType<GlobalCameraController>(FindObjectsInactive.Include);
        bool needsCamPoint = camCtrl == null || camCtrl.PageCameraPoints.Count <= 2 || camCtrl.PageCameraPoints[2] == null;

        if (needsWarningRoot || needsCamPoint)
        {
            Debug.Log("[SetupWarningAndSlide3Cam] Setup required in active scene. Running setup...");
            Run();
        }
    }

    [MenuItem("Tools/Nationality Marks/Setup Hierarchy Warning Dialog and Slide 3 Cam", false, 110)]
    public static void Run()
    {
        string scenePath = "Assets/Scenes/AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity";
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS")
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        if (!scene.IsValid())
        {
            Debug.LogError("[SetupWarningAndSlide3Cam] Failed to open scene: " + scenePath);
            return;
        }

        bool modified = false;

        // =========================================================================
        // 1. SETUP COUNTRY WARNING DIALOG ROOT IN CANVAS HIERARCHY
        // =========================================================================
        Canvas targetCanvas = null;
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var c in canvases)
        {
            if (c.gameObject.name == "Canvas" && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                targetCanvas = c;
                break;
            }
        }
        if (targetCanvas == null && canvases.Length > 0)
        {
            foreach (var c in canvases)
            {
                if (c.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    targetCanvas = c;
                    break;
                }
            }
        }

        if (targetCanvas != null)
        {
            Transform existingDialog = targetCanvas.transform.Find("CountryWarningDialogRoot");
            GameObject dialogRootGO = existingDialog != null ? existingDialog.gameObject : null;

            if (dialogRootGO == null)
            {
                dialogRootGO = new GameObject("CountryWarningDialogRoot");
                dialogRootGO.transform.SetParent(targetCanvas.transform, false);

                var rootRect = dialogRootGO.AddComponent<RectTransform>();
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;

                var canvasGroup = dialogRootGO.AddComponent<CanvasGroup>();
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                var warningScript = dialogRootGO.AddComponent<Nationality_CountryWarningDialog>();

                // Backdrop
                var backdropGO = new GameObject("Backdrop");
                backdropGO.transform.SetParent(rootRect, false);
                var backRect = backdropGO.AddComponent<RectTransform>();
                backRect.anchorMin = Vector2.zero;
                backRect.anchorMax = Vector2.one;
                backRect.offsetMin = Vector2.zero;
                backRect.offsetMax = Vector2.zero;
                var backImg = backdropGO.AddComponent<Image>();
                backImg.color = new Color(0f, 0f, 0f, 0.72f);
                var backBtn = backdropGO.AddComponent<Button>();

                // Card
                var cardGO = new GameObject("Card");
                cardGO.transform.SetParent(rootRect, false);
                var cardRect = cardGO.AddComponent<RectTransform>();
                cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.sizeDelta = new Vector2(580f, 280f);
                cardRect.anchoredPosition = Vector2.zero;

                var cardImg = cardGO.AddComponent<Image>();
                cardImg.color = new Color(0.08f, 0.12f, 0.18f, 0.98f);

                var outline = cardGO.AddComponent<Outline>();
                outline.effectColor = new Color(0.95f, 0.72f, 0.12f, 0.9f);
                outline.effectDistance = new Vector2(2f, -2f);

                // Title
                var titleGO = new GameObject("Title");
                titleGO.transform.SetParent(cardRect, false);
                var titleRect = titleGO.AddComponent<RectTransform>();
                titleRect.anchorMin = new Vector2(0f, 1f);
                titleRect.anchorMax = new Vector2(1f, 1f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, -24f);
                titleRect.sizeDelta = new Vector2(-40f, 40f);

                var titleText = titleGO.AddComponent<TextMeshProUGUI>();
                titleText.text = "<b><color=#F5B81F>!  COUNTRY SELECTION REQUIRED</color></b>";
                titleText.fontSize = 24;
                titleText.alignment = TextAlignmentOptions.Center;

                // Message
                var msgGO = new GameObject("Message");
                msgGO.transform.SetParent(cardRect, false);
                var msgRect = msgGO.AddComponent<RectTransform>();
                msgRect.anchorMin = new Vector2(0f, 0f);
                msgRect.anchorMax = new Vector2(1f, 1f);
                msgRect.pivot = new Vector2(0.5f, 0.5f);
                msgRect.anchoredPosition = new Vector2(0f, -8f);
                msgRect.sizeDelta = new Vector2(-60f, -110f);

                var msgText = msgGO.AddComponent<TextMeshProUGUI>();
                msgText.text = "Please select a country on Step 03 first.\nThis step will unlock once a country is selected.";
                msgText.fontSize = 18;
                msgText.color = new Color(0.9f, 0.93f, 0.98f, 1f);
                msgText.alignment = TextAlignmentOptions.Center;

                // Button
                var btnGO = new GameObject("Btn_SelectCountry");
                btnGO.transform.SetParent(cardRect, false);
                var btnRect = btnGO.AddComponent<RectTransform>();
                btnRect.anchorMin = new Vector2(0.5f, 0f);
                btnRect.anchorMax = new Vector2(0.5f, 0f);
                btnRect.pivot = new Vector2(0.5f, 0f);
                btnRect.anchoredPosition = new Vector2(0f, 24f);
                btnRect.sizeDelta = new Vector2(240f, 48f);

                var btnImg = btnGO.AddComponent<Image>();
                btnImg.color = new Color(0.12f, 0.78f, 0.95f, 1f);
                var btn = btnGO.AddComponent<Button>();

                var btnTextGO = new GameObject("Text");
                btnTextGO.transform.SetParent(btnRect, false);
                var btnTextRect = btnTextGO.AddComponent<RectTransform>();
                btnTextRect.anchorMin = Vector2.zero;
                btnTextRect.anchorMax = Vector2.one;
                btnTextRect.offsetMin = Vector2.zero;
                btnTextRect.offsetMax = Vector2.zero;

                var btnText = btnTextGO.AddComponent<TextMeshProUGUI>();
                btnText.text = "<b>GO TO STEP 03</b>";
                btnText.fontSize = 17;
                btnText.color = new Color(0.05f, 0.08f, 0.12f, 1f);
                btnText.alignment = TextAlignmentOptions.Center;

                // Wire SerializedProperties
                var so = new SerializedObject(warningScript);
                so.FindProperty("dialogRoot").objectReferenceValue = dialogRootGO;
                so.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
                so.FindProperty("messageText").objectReferenceValue = msgText;
                so.FindProperty("dismissButton").objectReferenceValue = btn;
                so.FindProperty("backdropButton").objectReferenceValue = backBtn;
                so.ApplyModifiedProperties();

                // Make inactive by default
                dialogRootGO.SetActive(false);
                EditorUtility.SetDirty(dialogRootGO);

                modified = true;
                Debug.Log("[SetupWarningAndSlide3Cam] Created CountryWarningDialogRoot in Canvas hierarchy.");
            }
            else
            {
                // Ensure Nationality_CountryWarningDialog is attached and initialized
                var warningScript = dialogRootGO.GetComponent<Nationality_CountryWarningDialog>();
                if (warningScript == null)
                {
                    warningScript = dialogRootGO.AddComponent<Nationality_CountryWarningDialog>();
                    EditorUtility.SetDirty(dialogRootGO);
                    modified = true;
                }
                warningScript.InitializeReferences();
                dialogRootGO.SetActive(false);
                EditorUtility.SetDirty(dialogRootGO);
            }
        }
        else
        {
            Debug.LogError("[SetupWarningAndSlide3Cam] No suitable Canvas found for CountryWarningDialogRoot!");
        }

        // =========================================================================
        // 2. SETUP SLIDE 03 CAMERA TARGET AND LINK TO CONTROLLERS
        // =========================================================================
        Vector3 slide3Pos = new Vector3(-5.170000076293945f, 12.300000190734864f, -58.08000183105469f);
        Quaternion slide3Rot = new Quaternion(0.0f, 0.10351314395666123f, 0.0f, 0.9946281313896179f);

        GameObject campointParent = GameObject.Find("Campoint");
        Transform slide3CamTransform = null;

        if (campointParent != null)
        {
            var child = campointParent.transform.Find("Slide03_CameraPoint");
            if (child != null)
            {
                slide3CamTransform = child;
            }
        }
        if (slide3CamTransform == null)
        {
            var existing = GameObject.Find("Slide03_CameraPoint");
            if (existing != null)
            {
                slide3CamTransform = existing.transform;
            }
        }

        if (slide3CamTransform == null)
        {
            var camPointGO = new GameObject("Slide03_CameraPoint");
            if (campointParent != null)
            {
                camPointGO.transform.SetParent(campointParent.transform, true);
            }
            camPointGO.transform.SetPositionAndRotation(slide3Pos, slide3Rot);
            camPointGO.transform.localScale = Vector3.one;
            slide3CamTransform = camPointGO.transform;
            EditorUtility.SetDirty(camPointGO);
            modified = true;
            Debug.Log("[SetupWarningAndSlide3Cam] Created Slide03_CameraPoint GameObject.");
        }
        else
        {
            slide3CamTransform.SetPositionAndRotation(slide3Pos, slide3Rot);
            slide3CamTransform.localScale = Vector3.one;
            EditorUtility.SetDirty(slide3CamTransform.gameObject);
        }

        // Wire into GlobalCameraController
        var globalCam = Object.FindFirstObjectByType<GlobalCameraController>(FindObjectsInactive.Include);
        if (globalCam != null)
        {
            globalCam.SetPageCameraPoint(2, slide3CamTransform);
            EditorUtility.SetDirty(globalCam);
            modified = true;
            Debug.Log("[SetupWarningAndSlide3Cam] Linked pageCameraPoints[2] to Slide03_CameraPoint.");
        }
        else
        {
            Debug.LogWarning("[SetupWarningAndSlide3Cam] GlobalCameraController not found!");
        }

        // Wire into CountrySelector
        var countrySelector = Object.FindFirstObjectByType<CountrySelector>(FindObjectsInactive.Include);
        if (countrySelector != null)
        {
            var csSO = new SerializedObject(countrySelector);
            var prop = csSO.FindProperty("defaultSlide3CameraAngle");
            if (prop != null)
            {
                prop.objectReferenceValue = slide3CamTransform;
                csSO.ApplyModifiedProperties();
                EditorUtility.SetDirty(countrySelector);
                modified = true;
                Debug.Log("[SetupWarningAndSlide3Cam] Linked defaultSlide3CameraAngle in CountrySelector.");
            }
        }
        else
        {
            Debug.LogWarning("[SetupWarningAndSlide3Cam] CountrySelector not found!");
        }

        // Save scene if modified
        if (modified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SetupWarningAndSlide3Cam] Completed setup. Scene saved: {saved}");
        }
        else
        {
            Debug.Log("[SetupWarningAndSlide3Cam] Scene already up to date.");
        }
    }
}
