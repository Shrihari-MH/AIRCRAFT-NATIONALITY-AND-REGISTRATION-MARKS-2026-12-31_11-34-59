using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static class SetupStep2ImageVOButtons
{
    private const string ScenePath = "Assets/Scenes/AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity";
    private const string AudioFolder = "Assets/Audio/Aircraft VO_Step2";
    private const string AnimControllerPath = "Assets/New_Ui/Png_sequence/Png Seq/Image 1.controller";
    private const string SpeakerSpritePath = "Assets/New_Ui/Png_sequence/Speaker in white 1/Comp 1_00000.png";
    public static readonly Color ButtonYellowColor = new Color(241f / 255f, 194f / 255f, 1f / 255f, 1f); // #F1C201

    [MenuItem("Tools/Configure Step 2 Live Anim Buttons", false, 151)]
    public static void MenuConfigureAllButtons()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS")
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        ConfigureAllButtonsInScene(scene);
    }

    public static void ConfigureAllButtonsInScene(Scene scene)
    {
        var buttons = Object.FindObjectsByType<ImagePlateVOButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (buttons == null || buttons.Length == 0) return;

        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimControllerPath);
        var speakerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpeakerSpritePath);

        bool anyModified = false;

        foreach (var voBtn in buttons)
        {
            GameObject btnGo = voBtn.gameObject;
            Image img = btnGo.GetComponent<Image>();
            if (img != null)
            {
                if (speakerSprite != null && img.sprite != speakerSprite)
                {
                    img.sprite = speakerSprite;
                    anyModified = true;
                }
                if (!img.preserveAspect)
                {
                    img.preserveAspect = true;
                    anyModified = true;
                }
            }

            Animator anim = btnGo.GetComponent<Animator>();
            if (anim == null)
            {
                anim = btnGo.AddComponent<Animator>();
                anyModified = true;
            }

            if (anim != null && controller != null && anim.runtimeAnimatorController != controller)
            {
                anim.runtimeAnimatorController = controller;
                anyModified = true;
            }

            // Remove any leftover child Text if present
            Transform txtChild = btnGo.transform.Find("Text");
            if (txtChild != null)
            {
                Object.DestroyImmediate(txtChild.gameObject);
                anyModified = true;
            }

            voBtn.SetAnimator(anim, controller);
            EditorUtility.SetDirty(btnGo);
            EditorUtility.SetDirty(voBtn);
        }

        if (anyModified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SetupStep2ImageVOButtons] Configured {buttons.Length} Step 2 VO buttons with Live_anim in scene '{scene.name}'.");
        }
    }

    [MenuItem("Tools/Setup Step 2 Image VO Buttons", false, 150)]
    public static void Run()
    {
        Debug.Log("[SetupStep2ImageVOButtons] Setting up Step 2 Image Voiceover Buttons...");

        var scene = SceneManager.GetActiveScene();
        if (scene.name != "AIRCRAFT NATIONALITY AND REGISTRATION MARKS")
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        if (!scene.IsValid())
        {
            Debug.LogError("[SetupStep2ImageVOButtons] Scene not valid: " + ScenePath);
            return;
        }

        // 1. Find ImageSlider (on burgerimage)
        var slider = Object.FindFirstObjectByType<ImageSlider>(FindObjectsInactive.Include);
        if (slider == null)
        {
            Debug.LogError("[SetupStep2ImageVOButtons] ImageSlider component not found in scene!");
            return;
        }

        var burgerimage = slider.gameObject;

        // 2. Ensure AudioSource on burgerimage
        var audioSource = burgerimage.GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = burgerimage.AddComponent<AudioSource>();
            Debug.Log("[SetupStep2ImageVOButtons] Added AudioSource to burgerimage.");
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D audio
        audioSource.loop = false;
        audioSource.volume = 1f;
        slider.SetAudioSource(audioSource);

        // 3. Find Slide2 and Image popup container
        Transform slide2Transform = burgerimage.transform.parent; // Slide2
        if (slide2Transform == null)
        {
            var slide2Go = GameObject.Find("Slide2");
            if (slide2Go != null) slide2Transform = slide2Go.transform;
        }

        if (slide2Transform == null)
        {
            Debug.LogError("[SetupStep2ImageVOButtons] Slide2 parent not found!");
            return;
        }

        Transform imagePopupTransform = slide2Transform.Find("Image");
        if (imagePopupTransform == null)
        {
            Debug.LogError("[SetupStep2ImageVOButtons] 'Image' popup container not found under Slide2!");
            return;
        }

        // Ensure StopAudioOnDisable on Image popup
        var stopOnDisable = imagePopupTransform.GetComponent<StopAudioOnDisable>();
        if (stopOnDisable == null)
        {
            stopOnDisable = imagePopupTransform.gameObject.AddComponent<StopAudioOnDisable>();
        }
        stopOnDisable.Setup(audioSource, slider);

        // Ensure Close Button on Image popup
        SetupCloseButton(imagePopupTransform.gameObject, audioSource, slider);

        // 4. Find Displayimage
        Transform displayImageTransform = imagePopupTransform.Find("Displayimage");
        if (displayImageTransform == null)
        {
            Debug.LogError("[SetupStep2ImageVOButtons] 'Displayimage' not found under Image popup!");
            return;
        }

        // 5. Load Audio Clips
        AudioClip[] page1Clips = LoadClips(new string[] {
            "Page01,1.mp3", "Page01, 2.mp3", "Page01, 3.mp3", "Page01, 4.mp3", "Page01, 5.mp3"
        });

        AudioClip[] page2Clips = LoadClips(new string[] {
            "Page02, 1.mp3", "Page02, 2.mp3", "Page02, 3.mp3", "Page02, 4.mp3", "Page02, 5.mp3"
        });

        AudioClip[] page3Clips = LoadClips(new string[] {
            "Page03, 1.mp3", "Page03, 2.mp3", "Page03, 3.mp3", "Page03, 4.mp3", "Page03, 5.mp3", "Page03, 6.mp3"
        });

        AudioClip[] page4Clips = LoadClips(new string[] {
            "Page04, 1.mp3", "Page04, 2.mp3", "Page04, 3.mp3", "Page04, 4.mp3",
            "Page04, 5.mp3", "Page04, 6.mp3", "Page04, 7.mp3", "Page04, 8.mp3"
        });

        // 6. Assets
        Sprite speakerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpeakerSpritePath);
        RuntimeAnimatorController animController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimControllerPath);

        // 7. Create/Update Overlays
        // Page 1: 5 rows (Articles 17-21)
        float[] page1Y = new float[] { 151f, 53f, -45f, -143f, -241f };
        GameObject page1Overlay = SetupOverlayContainer(displayImageTransform, "Page1_Overlay");
        SetupButtonsForOverlay(page1Overlay, page1Clips, page1Y, 255f, new Vector2(68f, 34f), audioSource, slider, speakerSprite, animController);

        // Page 2: 5 rows (Definitions)
        float[] page1Y2 = new float[] { 151f, 53f, -45f, -143f, -241f };
        GameObject page2Overlay = SetupOverlayContainer(displayImageTransform, "Page2_Overlay");
        SetupButtonsForOverlay(page2Overlay, page2Clips, page1Y2, 255f, new Vector2(68f, 34f), audioSource, slider, speakerSprite, animController);

        // Page 3: 6 rows (Where Marks Go)
        float[] page3Y = new float[] { 176f, 94f, -2f, -88f, -168f, -251f };
        GameObject page3Overlay = SetupOverlayContainer(displayImageTransform, "Page3_Overlay");
        SetupButtonsForOverlay(page3Overlay, page3Clips, page3Y, 430f, new Vector2(68f, 32f), audioSource, slider, speakerSprite, animController);

        // Page 4: 8 rows (Character Rules)
        float[] page4Y = new float[] { 170f, 111f, 52f, -7f, -66f, -131f, -196f, -255f };
        GameObject page4Overlay = SetupOverlayContainer(displayImageTransform, "Page4_Overlay");
        SetupButtonsForOverlay(page4Overlay, page4Clips, page4Y, 420f, new Vector2(68f, 28f), audioSource, slider, speakerSprite, animController);

        // 8. Assign overlays to slider
        slider.SetOverlays(new GameObject[] { page1Overlay, page2Overlay, page3Overlay, page4Overlay });

        // Update active overlay according to current index
        page1Overlay.SetActive(slider.CurrentIndex == 0);
        page2Overlay.SetActive(slider.CurrentIndex == 1);
        page3Overlay.SetActive(slider.CurrentIndex == 2);
        page4Overlay.SetActive(slider.CurrentIndex == 3);

        EditorUtility.SetDirty(burgerimage);
        EditorUtility.SetDirty(slider);
        EditorUtility.SetDirty(imagePopupTransform.gameObject);
        EditorUtility.SetDirty(displayImageTransform.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[SetupStep2ImageVOButtons] Successfully configured 4 page overlays and 24 VO buttons!");
    }

    private static AudioClip[] LoadClips(string[] fileNames)
    {
        AudioClip[] clips = new AudioClip[fileNames.Length];
        for (int i = 0; i < fileNames.Length; i++)
        {
            string path = $"{AudioFolder}/{fileNames[i]}";
            clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clips[i] == null)
            {
                Debug.LogWarning($"[SetupStep2ImageVOButtons] Could not load clip at: {path}");
            }
        }
        return clips;
    }

    private static GameObject SetupOverlayContainer(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        GameObject container;
        if (existing != null)
        {
            container = existing.gameObject;
        }
        else
        {
            container = new GameObject(name, typeof(RectTransform));
            container.transform.SetParent(parent, false);
        }

        RectTransform rt = container.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;

        return container;
    }

    private static void SetupButtonsForOverlay(
        GameObject overlay,
        AudioClip[] clips,
        float[] yPositions,
        float xPosition,
        Vector2 buttonSize,
        AudioSource audioSource,
        ImageSlider slider,
        Sprite speakerSprite,
        RuntimeAnimatorController animController)
    {
        for (int i = 0; i < clips.Length; i++)
        {
            int number = i + 1;
            string btnName = $"Btn_VO_{number}";
            Transform existingBtn = overlay.transform.Find(btnName);
            GameObject btnGo;
            if (existingBtn != null)
            {
                btnGo = existingBtn.gameObject;
            }
            else
            {
                btnGo = new GameObject(btnName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Animator), typeof(ImagePlateVOButton));
                btnGo.transform.SetParent(overlay.transform, false);
            }

            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(xPosition, yPositions[i]);
            rt.sizeDelta = buttonSize;
            rt.localScale = Vector3.one;

            Image img = btnGo.GetComponent<Image>();
            if (speakerSprite != null)
            {
                img.sprite = speakerSprite;
            }
            img.color = ButtonYellowColor;
            img.preserveAspect = true;

            Animator anim = btnGo.GetComponent<Animator>();
            if (anim == null) anim = btnGo.AddComponent<Animator>();
            if (animController != null) anim.runtimeAnimatorController = animController;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
            cb.pressedColor = new Color(0.7f, 0.85f, 0.95f, 1f);
            cb.selectedColor = Color.white;
            btn.colors = cb;

            // Remove any leftover child Text if present
            Transform textTransform = btnGo.transform.Find("Text");
            if (textTransform != null)
            {
                Object.DestroyImmediate(textTransform.gameObject);
            }

            // Setup ImagePlateVOButton
            ImagePlateVOButton voBtn = btnGo.GetComponent<ImagePlateVOButton>();
            voBtn.Setup(clips[i], audioSource, slider, $"VO {number}");
            voBtn.SetAnimator(anim, animController);

            // Persistent OnClick listener on Button component
            while (btn.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(btn.onClick, 0);
            }
            UnityEventTools.AddPersistentListener(btn.onClick, voBtn.OnClick);

            EditorUtility.SetDirty(btnGo);
        }
    }

    private static void SetupCloseButton(GameObject imagePopup, AudioSource audioSource, ImageSlider slider)
    {
        Transform existingClose = imagePopup.transform.Find("Btn_ClosePopup");
        GameObject closeGo;
        if (existingClose != null)
        {
            closeGo = existingClose.gameObject;
        }
        else
        {
            closeGo = new GameObject("Btn_ClosePopup", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(PlatePopupCloseButton));
            closeGo.transform.SetParent(imagePopup.transform, false);
        }

        RectTransform rt = closeGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-25f, -25f);
        rt.sizeDelta = new Vector2(40f, 40f);
        rt.localScale = Vector3.one;

        Image img = closeGo.GetComponent<Image>();
        Sprite btnSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (btnSprite != null)
        {
            img.sprite = btnSprite;
            img.type = Image.Type.Sliced;
        }
        img.color = new Color(0.85f, 0.22f, 0.22f, 0.95f);

        Button btn = closeGo.GetComponent<Button>();
        btn.targetGraphic = img;

        PlatePopupCloseButton closeComp = closeGo.GetComponent<PlatePopupCloseButton>();
        if (closeComp == null) closeComp = closeGo.AddComponent<PlatePopupCloseButton>();
        closeComp.Setup(imagePopup, slider, audioSource);

        while (btn.onClick.GetPersistentEventCount() > 0)
        {
            UnityEventTools.RemovePersistentListener(btn.onClick, 0);
        }
        UnityEventTools.AddPersistentListener(btn.onClick, closeComp.Close);

        // Add label "✕"
        Transform textTransform = closeGo.transform.Find("Text");
        GameObject textGo;
        if (textTransform != null)
        {
            textGo = textTransform.gameObject;
        }
        else
        {
            textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(closeGo.transform, false);
        }

        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "✕";
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        EditorUtility.SetDirty(closeGo);
    }
}
