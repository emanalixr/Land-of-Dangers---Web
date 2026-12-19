using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu: Tools > Your Lucky Number > Build Game Stages
// Adds the missing objects to Stage1-Stage5, creates FinalResult and fixes Build Settings.
// Safe to run again: objects that already exist are reused, not duplicated.
public static class LuckyGameBuilder
{
    const string ScenesFolder = "Assets/Scenes/";
    const string PhotoFolder = "Assets/photo/";

    static readonly string[] BuildOrder =
    {
        "Main Menu", "ChildScene", "NumberScene",
        "Stage1", "Stage2", "Stage3", "Stage4", "Stage5", "FinalResult"
    };

    static TMP_FontAsset font;

    [MenuItem("Tools/Your Lucky Number/Build Game Stages")]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        BuildAll();

        EditorUtility.DisplayDialog("Your Lucky Number",
            "All stages are ready. Open the Main Menu scene and press Play.", "OK");
    }

    // Used from the command line: -executeMethod LuckyGameBuilder.BuildFromCommandLine
    public static void BuildFromCommandLine()
    {
        BuildAll();
    }

    static void BuildAll()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath("8f586378b4e144a9851e7b34d9b748ee"));
        if (font == null) font = TMP_Settings.defaultFontAsset;

        // FinalResult starts as a copy of Stage5 (camera, EventSystem, Canvas, background).
        string finalPath = ScenesFolder + "FinalResult.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(finalPath) == null)
            AssetDatabase.CopyAsset(ScenesFolder + "Stage5.unity", finalPath);

        BuildStage1();
        BuildStage2();
        BuildStage3();
        BuildStage4();
        BuildStage5();
        BuildFinalResult();
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ScenesFolder + "Main Menu.unity", OpenSceneMode.Single);
        Debug.Log("LuckyGameBuilder: all stages built.");
    }

    // ------------------------------------------------------------------ Stage1

    static void BuildStage1()
    {
        Scene scene = OpenScene("Stage1");
        Transform canvas = FindMainCanvas(scene);
        Stage1Manager manager = FindInScene<Stage1Manager>(scene);

        manager.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1300, 100), 42);

        manager.doorKeyImage = MakeImage(canvas, "DoorKeyImage", LoadSprite("Photo6.png"),
            new Vector2(800, 330), new Vector2(180, 180)).gameObject;
        manager.windowKeyImage = MakeImage(canvas, "WindowKeyImage", LoadSprite("Photo7.png"),
            new Vector2(800, 330), new Vector2(180, 180)).gameObject;
        manager.doorKeyImage.SetActive(false);
        manager.windowKeyImage.SetActive(false);

        EditorUtility.SetDirty(manager);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage2: hallway with fire

    static void BuildStage2()
    {
        Scene scene = OpenScene("Stage2");
        Transform canvas = FindMainCanvas(scene);
        LuckyChoiceStage stage = GetOrCreateManager<LuckyChoiceStage>(scene, "Stage2Manager");

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1400, 100), 40);
        stage.startMessage = "The hallway is on fire! Choose the path with your lucky number.";
        stage.wrongMessage = "Find your lucky number!";
        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(-690, -240));
        stage.characterLooksAt = null;

        Button path1 = MakeChoiceButton(canvas, "Path1", null, "PATH", new Vector2(-250, -370), new Vector2(280, 170));
        Button path2 = MakeChoiceButton(canvas, "Path2", null, "PATH", new Vector2(170, -370), new Vector2(280, 170));
        SetupChoices(stage, path1, path2, null);

        Button extinguisher = MakeImageButton(canvas, "FireExtinguisher", LoadSprite("Photo9.png"),
            new Vector2(400, -120), new Vector2(300, 200));
        ClearClicks(extinguisher);
        UnityEventTools.AddPersistentListener(extinguisher.onClick, new UnityAction(stage.ContinueToNextScene));

        stage.outcomeA = new LuckyChoiceStage.Outcome
        {
            message = "Lucky! You found a fire extinguisher. Click it to put out the fire!",
            journeyStep = "In the burning hallway, your lucky path led you to a fire extinguisher.",
            journeyOnContinue = "You put out the fire and escaped into the garden.",
            showObject = extinguisher.gameObject,
            continueButton = extinguisher,
            nextScene = "Stage3",
        };
        stage.outcomeB = new LuckyChoiceStage.Outcome
        {
            message = "Oh no! The fire spread across your path. Unlucky!",
            journeyStep = "In the burning hallway, the fire spread across your lucky path.",
            nextScene = "Stage5",
            ending = "fire",
        };

        extinguisher.gameObject.SetActive(false);
        EditorUtility.SetDirty(stage);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage3: garden with lion and open gate

    static void BuildStage3()
    {
        Scene scene = OpenScene("Stage3");
        Transform canvas = FindMainCanvas(scene);
        LuckyChoiceStage stage = GetOrCreateManager<LuckyChoiceStage>(scene, "Stage3Manager");

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1400, 100), 40);
        stage.startMessage = "A lion guards the open gate! Pick the item with your lucky number.";
        stage.wrongMessage = "Find your lucky number!";

        // The gate is on the left side of the garden picture.
        Button gate = MakeImageButton(canvas, "GateButton", null, new Vector2(-700, -20), new Vector2(320, 480));
        gate.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f); // invisible but clickable
        MakeText(gate.transform, "Label", "Click the gate!", Vector2.zero, new Vector2(320, 80), 34,
            new Color(1f, 0.9f, 0.3f));
        ClearClicks(gate);
        UnityEventTools.AddPersistentListener(gate.onClick, new UnityAction(stage.ContinueToNextScene));

        // The lion is dangerous: it is not clickable and the character never moves to it.
        Image lion = MakeImage(canvas, "Lion", LoadSprite("Photo11.png"), new Vector2(-250, -250), new Vector2(450, 300));
        lion.raycastTarget = false;

        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(720, -60));
        stage.characterLooksAt = lion.rectTransform;

        Button waterGun = MakeChoiceButton(canvas, "WaterGun", LoadSprite("Photo13.png"), "", new Vector2(230, -400), new Vector2(300, 150));
        Button blaster = MakeChoiceButton(canvas, "ToyBlaster", LoadSprite("Photo12.png"), "", new Vector2(590, -400), new Vector2(300, 164));
        SetupChoices(stage, waterGun, blaster, lion.rectTransform);

        stage.outcomeA = new LuckyChoiceStage.Outcome
        {
            message = "Splash! Your lucky item scared the lion away. Click the open gate to escape!",
            journeyStep = "In the lion's garden, your lucky item scared the lion away.",
            journeyOnContinue = "You ran through the open gate toward the sea.",
            showObject = gate.gameObject,
            hideObject = lion.gameObject,
            continueButton = gate,
            nextScene = "Stage4",
        };
        stage.outcomeB = new LuckyChoiceStage.Outcome
        {
            message = "The lion woke up and blocked the gate. Unlucky!",
            journeyStep = "In the lion's garden, the lion woke up and blocked the gate.",
            nextScene = "Stage5",
            ending = "lion",
        };

        gate.gameObject.SetActive(false);
        EditorUtility.SetDirty(stage);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage4: sea / safe journey

    static void BuildStage4()
    {
        Scene scene = OpenScene("Stage4");
        Transform canvas = FindMainCanvas(scene);
        LuckyChoiceStage stage = GetOrCreateManager<LuckyChoiceStage>(scene, "Stage4Manager");

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1400, 100), 40);
        stage.startMessage = "You reached the sea! Open the chest with your lucky number.";
        stage.wrongMessage = "Find your lucky number!";
        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(600, -200));
        stage.characterLooksAt = null;

        // Your existing "You are lucky! you won." text becomes the final result message.
        GameObject wonText = FindChild(canvas, "Text (TMP)");

        Button chest1 = MakeChoiceButton(canvas, "SeaChest1", LoadSprite("Photo5.png"), "", new Vector2(-550, -330), new Vector2(230, 230));
        Button chest2 = MakeChoiceButton(canvas, "SeaChest2", LoadSprite("Photo5.png"), "", new Vector2(-170, -330), new Vector2(230, 230));
        SetupChoices(stage, chest1, chest2, null);

        Button journey = MakeTextButton(canvas, "JourneyButton", "See Your Journey", new Vector2(640, -430), new Vector2(400, 95));
        ClearClicks(journey);
        UnityEventTools.AddPersistentListener(journey.onClick, new UnityAction(stage.ContinueToNextScene));

        stage.outcomeA = new LuckyChoiceStage.Outcome
        {
            message = "You opened a golden treasure by the sea!",
            journeyStep = "By the sea, your lucky chest was full of golden treasure.",
            showObject = wonText,
            continueButton = journey,
            nextScene = "FinalResult",
            ending = "treasure",
            moveCharacterBeside = wonText != null ? wonText.GetComponent<RectTransform>() : null,
        };
        stage.outcomeB = new LuckyChoiceStage.Outcome
        {
            message = "The chest held a map for a calm boat trip home. A peaceful life awaits!",
            journeyStep = "By the sea, your lucky chest held a map to a calm and peaceful home.",
            showObject = wonText,
            continueButton = journey,
            nextScene = "FinalResult",
            ending = "peaceful",
            moveCharacterBeside = wonText != null ? wonText.GetComponent<RectTransform>() : null,
        };

        journey.gameObject.SetActive(false);
        EditorUtility.SetDirty(stage);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage5: losing screen

    static void BuildStage5()
    {
        Scene scene = OpenScene("Stage5");
        Transform canvas = FindMainCanvas(scene);
        GameObject managerObject = GetOrCreateRoot(scene, "Stage5Manager");
        ResultScreenManager result = GetOrAdd<ResultScreenManager>(managerObject);
        GameFlowButtons flow = GetOrAdd<GameFlowButtons>(managerObject);

        GameObject message = FindChild(canvas, "Text (TMP)");
        result.messageText = message != null ? message.GetComponent<TMP_Text>() : null;
        result.reasonText = MakeText(canvas, "ReasonText", "", new Vector2(420, 120), new Vector2(900, 200), 36,
            Color.white);

        Button journey = MakeTextButton(canvas, "JourneyButton", "Your Journey", new Vector2(420, -170), new Vector2(380, 95));
        ClearClicks(journey);
        UnityEventTools.AddStringPersistentListener(journey.onClick, new UnityAction<string>(flow.OpenScene), "FinalResult");

        Button restart = MakeTextButton(canvas, "RestartButton", "Restart", new Vector2(420, -300), new Vector2(380, 95));
        ClearClicks(restart);
        UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(flow.RestartGame));

        EditorUtility.SetDirty(result);
        EditorUtility.SetDirty(flow);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ FinalResult

    static void BuildFinalResult()
    {
        Scene scene = OpenScene("FinalResult");
        Transform canvas = FindMainCanvas(scene);

        // Remove what came from the Stage5 copy and is not needed here.
        foreach (string name in new[] { "ReasonText", "JourneyButton", "RestartButton" })
        {
            GameObject old = FindChild(canvas, name);
            if (old != null) Object.DestroyImmediate(old);
        }
        GameObject oldManager = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Stage5Manager");
        if (oldManager != null) Object.DestroyImmediate(oldManager);

        GameObject managerObject = GetOrCreateRoot(scene, "FinalResultManager");
        FinalResultManager final = GetOrAdd<FinalResultManager>(managerObject);
        GameFlowButtons flow = GetOrAdd<GameFlowButtons>(managerObject);

        GameObject title = FindChild(canvas, "Text (TMP)");
        if (title != null)
        {
            title.name = "TitleText";
            SetRect(title, new Vector2(0, 450), new Vector2(1400, 100));
        }
        title = FindChild(canvas, "TitleText");
        final.titleText = title.GetComponent<TMP_Text>();
        final.titleText.text = "Your Journey";
        final.titleText.alignment = TextAlignmentOptions.Center;

        final.endingText = MakeText(canvas, "EndingText", "", new Vector2(0, 310), new Vector2(1600, 150), 40,
            new Color(1f, 0.85f, 0.3f));

        Image panel = MakeImage(canvas, "JourneyPanel", null, new Vector2(230, -60), new Vector2(1180, 470));
        panel.color = new Color(0f, 0f, 0f, 0.6f);
        panel.raycastTarget = false;
        final.journeyText = MakeText(panel.transform, "JourneyText", "", Vector2.zero, new Vector2(1120, 430), 30,
            Color.white);
        final.journeyText.alignment = TextAlignmentOptions.TopLeft;

        final.characterSpot = MakePoint(canvas, "CharacterSpot", new Vector2(-690, -150));

        GameObject bg = FindChild(canvas, "BackGround");
        final.backgroundImage = bg != null ? bg.GetComponent<Image>() : null;
        final.luckyBackground = LoadSprite("Photo14.png");
        final.unluckyBackground = LoadSprite("Photo15.jpg");

        Button again = MakeTextButton(canvas, "PlayAgainButton", "Play Again", new Vector2(0, -440), new Vector2(380, 95));
        ClearClicks(again);
        UnityEventTools.AddPersistentListener(again.onClick, new UnityAction(flow.RestartGame));

        EditorUtility.SetDirty(final);
        EditorUtility.SetDirty(flow);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Build Settings

    static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();

        foreach (string name in BuildOrder)
        {
            string path = ScenesFolder + name + ".unity";
            int index = scenes.FindIndex(s => s.path == path);
            if (index >= 0)
                scenes[index] = new EditorBuildSettingsScene(path, true);
            else
                scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ------------------------------------------------------------------ Helpers

    static Scene OpenScene(string name)
    {
        return EditorSceneManager.OpenScene(ScenesFolder + name + ".unity", OpenSceneMode.Single);
    }

    static void SaveScene(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Sprite LoadSprite(string file)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(PhotoFolder + file);
    }

    static T FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }

    static Transform FindMainCanvas(Scene scene)
    {
        Canvas canvas = scene.GetRootGameObjects()
            .Where(g => g.name == "Canvas")
            .Select(g => g.GetComponent<Canvas>())
            .FirstOrDefault(c => c != null);

        if (canvas == null)
            throw new System.Exception("No root object called 'Canvas' in scene " + scene.name);

        return canvas.transform;
    }

    static GameObject FindChild(Transform parent, string name)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            if (child != parent && child.name == name)
                return child.gameObject;
        return null;
    }

    static GameObject GetOrCreateRoot(Scene scene, string name)
    {
        GameObject go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
        if (go == null)
        {
            go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
        }
        return go;
    }

    static T GetOrCreateManager<T>(Scene scene, string name) where T : Component
    {
        return GetOrAdd<T>(GetOrCreateRoot(scene, name));
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    // Direct child of parent with this name, created if missing.
    static GameObject GetOrCreateUI(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        go.transform.SetParent(parent, false);
        return go;
    }

    static void SetRect(GameObject go, Vector2 position, Vector2 size)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
    }

    static RectTransform MakePoint(Transform parent, string name, Vector2 position)
    {
        GameObject go = GetOrCreateUI(parent, name);
        SetRect(go, position, new Vector2(10, 10));
        return go.GetComponent<RectTransform>();
    }

    static TMP_Text MakeText(Transform parent, string name, string text, Vector2 position, Vector2 size,
        float fontSize, Color color)
    {
        GameObject go = GetOrCreateUI(parent, name);
        SetRect(go, position, size);

        TextMeshProUGUI tmp = GetOrAdd<TextMeshProUGUI>(go);
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18;
        tmp.fontSizeMax = fontSize;
        tmp.color = color;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    // A dark box at the top of the screen with the message inside it.
    static TMP_Text MakeMessage(Transform canvas, Vector2 position, Vector2 size, float fontSize)
    {
        Image panel = MakeImage(canvas, "MessagePanel", null, position, size);
        panel.color = new Color(0f, 0f, 0f, 0.6f);
        panel.raycastTarget = false;
        return MakeText(panel.transform, "MessageText", "", Vector2.zero, size - new Vector2(40, 10), fontSize,
            Color.white);
    }

    static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        GameObject go = GetOrCreateUI(parent, name);
        SetRect(go, position, size);
        Image image = GetOrAdd<Image>(go);
        image.sprite = sprite;
        image.preserveAspect = sprite != null;
        return image;
    }

    static Button MakeImageButton(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        Image image = MakeImage(parent, name, sprite, position, size);
        Button button = GetOrAdd<Button>(image.gameObject);
        button.targetGraphic = image;
        return button;
    }

    static Button MakeTextButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        Button button = MakeImageButton(parent, name,
            AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"), position, size);
        Image image = button.GetComponent<Image>();
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
        image.color = new Color(0.45f, 0.2f, 0.75f, 1f);
        MakeText(button.transform, "Label", label, Vector2.zero, size - new Vector2(20, 10), 38, Color.white);
        return button;
    }

    // A clickable choice with a round number badge on top.
    static Button MakeChoiceButton(Transform parent, string name, Sprite sprite, string label, Vector2 position, Vector2 size)
    {
        Button button = MakeImageButton(parent, name, sprite, position, size);
        if (sprite == null)
        {
            Image image = button.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = new Color(0.12f, 0.06f, 0.2f, 0.85f);
        }

        if (!string.IsNullOrEmpty(label))
            MakeText(button.transform, "Label", label, new Vector2(0, -size.y * 0.25f), new Vector2(size.x, 50), 30,
                Color.white);

        Image badge = MakeImage(button.transform, "NumberBadge",
            AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            new Vector2(0, size.y * 0.5f + 10), new Vector2(90, 90));
        badge.color = new Color(0.2f, 0.05f, 0.35f, 0.95f);
        badge.raycastTarget = false;

        MakeText(badge.transform, "NumberText", "?", Vector2.zero, new Vector2(90, 90), 54,
            new Color(1f, 0.85f, 0.3f));
        return button;
    }

    static void SetupChoices(LuckyChoiceStage stage, Button a, Button b, RectTransform faceTarget)
    {
        stage.choiceButtons = new[] { a, b };
        stage.choiceNumbers = new[]
        {
            FindChild(a.transform, "NumberText").GetComponent<TMP_Text>(),
            FindChild(b.transform, "NumberText").GetComponent<TMP_Text>(),
        };

        Button[] buttons = { a, b };
        for (int i = 0; i < 2; i++)
        {
            LocationClickHandler handler = GetOrAdd<LocationClickHandler>(buttons[i].gameObject);
            handler.character = null; // uses the character that survives from Stage1
            handler.moveCharacter = true;
            handler.faceTarget = faceTarget;

            ClearClicks(buttons[i]);
            UnityEventTools.AddIntPersistentListener(buttons[i].onClick, new UnityAction<int>(stage.Choose), i);
            UnityEventTools.AddPersistentListener(buttons[i].onClick, new UnityAction(handler.HandleClick));
            EditorUtility.SetDirty(handler);
        }
    }

    static void ClearClicks(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
    }
}
