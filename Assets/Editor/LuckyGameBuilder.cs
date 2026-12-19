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
        "Main Menu", "ChildScene",
        "Stage1", "FinalResult"
    };

    // The older stages stay in the project (nothing is deleted) but are not part of the game now.
    static readonly string[] OldStages = { "NumberScene", "Stage2", "Stage3", "Stage4", "Stage5" };

    static TMP_FontAsset font;

    // The name of the game (window title, build name and the Main Menu title).
    public const string GameName = "Land of Dangers";

    [MenuItem("Tools/Land of Dangers/Build Game Stages")]
    public static void BuildFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        BuildAll();

        EditorUtility.DisplayDialog(GameName,
            "All stages are ready. Open the Main Menu scene and press Play.", "OK");
    }

    // Used from the command line: -executeMethod LuckyGameBuilder.BuildFromCommandLine
    public static void BuildFromCommandLine()
    {
        BuildAll();
    }

    static void BuildAll()
    {
        LuckyAssetGenerator.GenerateAll();

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath("8f586378b4e144a9851e7b34d9b748ee"));
        if (font == null) font = TMP_Settings.defaultFontAsset;

        // FinalResult starts as a copy of Stage5 (camera, EventSystem, Canvas, background).
        string finalPath = ScenesFolder + "FinalResult.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(finalPath) == null)
            AssetDatabase.CopyAsset(ScenesFolder + "Stage5.unity", finalPath);

        PlayerSettings.productName = GameName;
        BuildMainMenu();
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

    // Main Menu: only the title text changes to the game's name.
    static void BuildMainMenu()
    {
        Scene scene = OpenScene("Main Menu");
        foreach (TMP_Text text in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TMP_Text>(true)))
        {
            string t = text.text.Trim().ToLower();
            if (t != "your luck" && t != GameName.ToLower()) continue;
            text.text = GameName;
            text.enableAutoSizing = true;
            text.fontSizeMin = 40;
            text.fontSizeMax = 100;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            EditorUtility.SetDirty(text);
        }
        SaveScene(scene);
    }

    // Stage1 now holds the 8 TIME ROOMS (time moves only when you move).
    // It is the scene with the CharacterCanvas, so the one persistent character plays every room.
    // The old bedroom objects (chests, door, window, Stage1Manager) are only switched OFF, not deleted.
    static readonly string[] TimeRoomObjects = { "TimeBoard", "FrozenTint", "TimeHUD", "StoryPanel" };

    static void BuildStage1()
    {
        Scene scene = OpenScene("Stage1");
        Transform canvas = FindMainCanvas(scene);
        RemoveOld(scene, canvas, "TimeRoomManager", TimeRoomObjects);

        // Switch off the old chest game.
        Stage1Manager old = FindInScene<Stage1Manager>(scene);
        if (old != null) old.gameObject.SetActive(false);
        foreach (Transform child in canvas)
            if (child.name != "BackGround" && System.Array.IndexOf(TimeRoomObjects, child.name) < 0)
                child.gameObject.SetActive(false);

        TimeRoomManager rooms = GetOrCreateManager<TimeRoomManager>(scene, "TimeRoomManager");
        rooms.font = font;
        GameObject bg = FindChild(canvas, "BackGround");
        rooms.background = bg != null ? bg.GetComponent<Image>() : null;
        rooms.backgrounds = new[]
        {
            LoadSprite("photo4.png"), LoadSprite("Photo8.png"), LoadSprite("Photo10.png"),
            LoadSprite("Photo14.png"), LoadSprite("Photo15.jpg")
        };
        rooms.lionSprite = LoadSprite("Photo11.png");
        rooms.clockHeartSprite = LoadSprite("Photo5.png");

        // The board: the manager draws the room's tiles inside it.
        GameObject boardGo = GetOrCreateUI(canvas, "TimeBoard");
        SetRect(boardGo, new Vector2(0, -20), new Vector2(1200, 600));
        rooms.board = boardGo.GetComponent<RectTransform>();

        // Blue "frozen time" colour over the world (the character stays in colour above it).
        Image tint = MakeImage(canvas, "FrozenTint", null, Vector2.zero, Vector2.zero);
        Stretch(tint.rectTransform);
        tint.color = new Color(0, 0, 0, 0);
        tint.raycastTarget = false;
        rooms.frozenTint = tint;

        // HUD
        GameObject hud = GetOrCreateUI(canvas, "TimeHUD");
        Stretch(hud.GetComponent<RectTransform>());

        Image titlePanel = MakeImage(hud.transform, "TitlePanel", null, new Vector2(0, 482), new Vector2(1050, 90));
        titlePanel.color = new Color(0.05f, 0.03f, 0.12f, 0.75f);
        titlePanel.raycastTarget = false;
        rooms.titleText = MakeText(titlePanel.transform, "TitleText", "Room 1", Vector2.zero, new Vector2(1010, 80), 50,
            new Color(1f, 0.85f, 0.35f));

        rooms.frozenText = MakeText(hud.transform, "FrozenText", "TIME STOPPED - your move", new Vector2(0, 405),
            new Vector2(700, 50), 32, new Color(0.7f, 0.85f, 1f));

        Image stepPanel = MakeImage(hud.transform, "StepPanel", null, new Vector2(-790, 482), new Vector2(300, 80));
        stepPanel.color = new Color(0.05f, 0.03f, 0.12f, 0.75f);
        stepPanel.raycastTarget = false;
        rooms.stepText = MakeText(stepPanel.transform, "StepText", "Ticks: 0", Vector2.zero, new Vector2(280, 70), 38,
            Color.white);

        Image clock = MakeImage(hud.transform, "ClockFace", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/clockface.png"),
            new Vector2(835, 410), new Vector2(210, 210));
        clock.raycastTarget = false;
        Image hand = MakeImage(clock.transform, "ClockHand", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/hand.png"),
            Vector2.zero, new Vector2(26, 78));
        hand.preserveAspect = false;
        hand.color = new Color(0.95f, 0.8f, 0.4f);
        hand.raycastTarget = false;
        hand.rectTransform.pivot = new Vector2(0.5f, 0f);
        rooms.clockHand = hand.rectTransform;
        rooms.clockText = MakeText(clock.transform, "ClockText", "10", new Vector2(0, -30), new Vector2(90, 60), 44,
            Color.white);
        rooms.luckyText = MakeText(hud.transform, "LuckyText", "Your lucky number", new Vector2(770, 282),
            new Vector2(360, 50), 30, Color.white);

        Image hintPanel = MakeImage(hud.transform, "HintPanel", null, new Vector2(-110, -478), new Vector2(1180, 112));
        hintPanel.color = new Color(0.05f, 0.03f, 0.12f, 0.8f);
        hintPanel.raycastTarget = false;
        rooms.hintText = MakeText(hintPanel.transform, "HintText", "", Vector2.zero, new Vector2(1140, 104), 32,
            Color.white);

        Button retry = MakeTextButton(hud.transform, "RetryButton", "Retry (R)", new Vector2(-830, -478), new Vector2(200, 90));
        ClearClicks(retry);
        UnityEventTools.AddPersistentListener(retry.onClick, new UnityAction(rooms.Retry));

        // Move buttons (keyboard: arrows / WASD, Space = wait). 0 up, 1 down, 2 left, 3 right, 4 wait.
        Sprite arrow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/arrow.png");
        string[] names = { "UpButton", "DownButton", "LeftButton", "RightButton" };
        float[] angles = { 0f, 180f, 90f, -90f };
        float[] xs = { 610f, 700f, 520f, 790f };
        for (int i = 0; i < 4; i++)
        {
            Button b = MakeTextButton(hud.transform, names[i], "", new Vector2(xs[i], -478), new Vector2(82, 82));
            Image icon = MakeImage(b.transform, "Arrow", arrow, Vector2.zero, new Vector2(50, 50));
            icon.raycastTarget = false;
            icon.rectTransform.localRotation = Quaternion.Euler(0, 0, angles[i]);
            ClearClicks(b);
            UnityEventTools.AddIntPersistentListener(b.onClick, new UnityAction<int>(rooms.Move), i);
            b.navigation = new Navigation { mode = Navigation.Mode.None };
        }
        Button wait = MakeTextButton(hud.transform, "WaitButton", "Wait", new Vector2(895, -478), new Vector2(110, 82));
        ClearClicks(wait);
        UnityEventTools.AddIntPersistentListener(wait.onClick, new UnityAction<int>(rooms.Move), 4);
        wait.navigation = new Navigation { mode = Navigation.Mode.None };
        retry.navigation = new Navigation { mode = Navigation.Mode.None };

        // Story panel: room intro, win text and the final secret. Drawn above the character.
        GameObject story = GetOrCreateUI(canvas, "StoryPanel");
        Stretch(story.GetComponent<RectTransform>());
        Canvas storyCanvas = GetOrAdd<Canvas>(story);
        storyCanvas.overrideSorting = true;
        storyCanvas.sortingOrder = 10;
        GetOrAdd<GraphicRaycaster>(story);
        Image dim = GetOrAdd<Image>(story);
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        Image box = MakeImage(story.transform, "Box", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            Vector2.zero, new Vector2(1250, 620));
        box.type = Image.Type.Sliced;
        box.preserveAspect = false;
        box.color = new Color(0.1f, 0.05f, 0.2f, 0.95f);
        rooms.storyPanel = story;
        rooms.storyTitle = MakeText(box.transform, "StoryTitle", "", new Vector2(0, 225), new Vector2(1150, 90), 58,
            new Color(1f, 0.85f, 0.35f));
        rooms.storyText = MakeText(box.transform, "StoryText", "", new Vector2(0, 25), new Vector2(1130, 300), 36,
            Color.white);
        Button go = MakeTextButton(box.transform, "ContinueButton", "Start", new Vector2(0, -225), new Vector2(380, 95));
        ClearClicks(go);
        UnityEventTools.AddPersistentListener(go.onClick, new UnityAction(rooms.Continue));
        go.navigation = new Navigation { mode = Navigation.Mode.None };
        rooms.continueLabel = FindChild(go.transform, "Label").GetComponent<TMP_Text>();
        story.SetActive(false);

        EditorUtility.SetDirty(rooms);
        SaveScene(scene);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    // ------------------------------------------------------------------ Stage2: hallway with fire (race against time)

    static void BuildStage2()
    {
        Scene scene = OpenScene("Stage2");
        Transform canvas = FindMainCanvas(scene);
        RemoveOld(scene, canvas, "Stage2Manager", "Path1", "Path2", "Path3", "FireExtinguisher", "CharacterStart", "FireOverlay", "TimerText");
        FireStageManager stage = GetOrCreateManager<FireStageManager>(scene, "Stage2Manager");

        // Orange glow over the background that grows as the fire spreads.
        Image overlay = MakeImage(canvas, "FireOverlay", null, Vector2.zero, Vector2.zero);
        RectTransform ort = overlay.rectTransform;
        ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.sizeDelta = Vector2.zero;
        overlay.color = new Color(1f, 0.35f, 0f, 0.05f);
        overlay.raycastTarget = false;
        GameObject bg = FindChild(canvas, "BackGround");
        overlay.transform.SetSiblingIndex(bg != null ? bg.transform.GetSiblingIndex() + 1 : 0);
        stage.fireOverlay = overlay;

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1300, 100), 38);
        stage.timerText = MakeText(canvas, "TimerText", "Time: 12", new Vector2(820, 455), new Vector2(260, 90), 46, Color.white);
        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(-690, -240));

        Button[] paths =
        {
            MakeChoiceButton(canvas, "Path1", null, "PATH", new Vector2(-330, -380), new Vector2(250, 160)),
            MakeChoiceButton(canvas, "Path2", null, "PATH", new Vector2(30, -380), new Vector2(250, 160)),
            MakeChoiceButton(canvas, "Path3", null, "PATH", new Vector2(390, -380), new Vector2(250, 160)),
        };
        stage.pathButtons = paths;
        stage.pathNumbers = paths.Select(NumberOf).ToArray();
        for (int i = 0; i < paths.Length; i++)
        {
            LocationClickHandler handler = GetOrAdd<LocationClickHandler>(paths[i].gameObject);
            handler.character = null;
            handler.moveCharacter = true;
            ClearClicks(paths[i]);
            UnityEventTools.AddIntPersistentListener(paths[i].onClick, new UnityAction<int>(stage.ChoosePath), i);
            UnityEventTools.AddPersistentListener(paths[i].onClick, new UnityAction(handler.HandleClick));
        }

        Button extinguisher = MakeImageButton(canvas, "FireExtinguisher", LoadSprite("Photo9.png"),
            new Vector2(30, -110), new Vector2(280, 187));
        ClearClicks(extinguisher);
        UnityEventTools.AddPersistentListener(extinguisher.onClick, new UnityAction(stage.UseExtinguisher));
        stage.extinguisher = extinguisher;
        extinguisher.gameObject.SetActive(false);

        EditorUtility.SetDirty(stage);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage3: the lion chase

    static void BuildStage3()
    {
        Scene scene = OpenScene("Stage3");
        Transform canvas = FindMainCanvas(scene);
        RemoveOld(scene, canvas, "Stage3Manager", "WaterGun", "ToyBlaster", "Extinguisher", "GateButton", "Lion", "CharacterStart");
        LionChaseManager stage = GetOrCreateManager<LionChaseManager>(scene, "Stage3Manager");

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1300, 100), 38);

        // The gate is on the left side of the garden picture.
        Button gate = MakeImageButton(canvas, "GateButton", null, new Vector2(-700, -20), new Vector2(320, 480));
        gate.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f); // invisible but clickable
        MakeText(gate.transform, "Label", "Click the gate!", Vector2.zero, new Vector2(320, 80), 34,
            new Color(1f, 0.9f, 0.3f));
        ClearClicks(gate);
        UnityEventTools.AddPersistentListener(gate.onClick, new UnityAction(stage.OpenGate));
        stage.gateButton = gate;
        gate.gameObject.SetActive(false);

        // The lion is dangerous: it is not clickable and the character never walks to it.
        Image lion = MakeImage(canvas, "Lion", LoadSprite("Photo11.png"), new Vector2(-640, -250), new Vector2(450, 300));
        lion.raycastTarget = false;
        stage.lion = lion.rectTransform;

        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(720, -60));
        GameObject bg = FindChild(canvas, "BackGround");
        stage.shakeOnCatch = bg != null ? bg.GetComponent<RectTransform>() : null;

        Button[] items =
        {
            MakeChoiceButton(canvas, "WaterGun", LoadSprite("Photo13.png"), "", new Vector2(110, -420), new Vector2(260, 130)),
            MakeChoiceButton(canvas, "ToyBlaster", LoadSprite("Photo12.png"), "", new Vector2(390, -420), new Vector2(260, 142)),
            MakeChoiceButton(canvas, "Extinguisher", LoadSprite("Photo9.png"), "", new Vector2(650, -420), new Vector2(200, 133)),
        };
        stage.itemButtons = items;
        stage.itemNumbers = items.Select(NumberOf).ToArray();
        for (int i = 0; i < items.Length; i++)
        {
            ClearClicks(items[i]);
            UnityEventTools.AddIntPersistentListener(items[i].onClick, new UnityAction<int>(stage.UseItem), i);
        }

        EditorUtility.SetDirty(stage);
        SaveScene(scene);
    }

    // ------------------------------------------------------------------ Stage4: the sea chest shuffle

    static void BuildStage4()
    {
        Scene scene = OpenScene("Stage4");
        Transform canvas = FindMainCanvas(scene);
        RemoveOld(scene, canvas, "Stage4Manager", "SeaChest1", "SeaChest2", "SeaChest3", "JourneyButton", "CharacterStart");
        ShellGameManager stage = GetOrCreateManager<ShellGameManager>(scene, "Stage4Manager");

        stage.messageText = MakeMessage(canvas, new Vector2(0, 455), new Vector2(1300, 100), 38);
        stage.characterStart = MakePoint(canvas, "CharacterStart", new Vector2(600, -200));

        // Your existing "You are lucky! you won." text appears when you win.
        stage.resultText = FindChild(canvas, "Text (TMP)");

        Button[] chests =
        {
            MakeChoiceButton(canvas, "SeaChest1", LoadSprite("Photo5.png"), "", new Vector2(-600, -330), new Vector2(220, 220)),
            MakeChoiceButton(canvas, "SeaChest2", LoadSprite("Photo5.png"), "", new Vector2(-300, -330), new Vector2(220, 220)),
            MakeChoiceButton(canvas, "SeaChest3", LoadSprite("Photo5.png"), "", new Vector2(0, -330), new Vector2(220, 220)),
        };
        stage.chests = chests;
        stage.chestNumbers = chests.Select(NumberOf).ToArray();
        for (int i = 0; i < chests.Length; i++)
        {
            ClearClicks(chests[i]);
            UnityEventTools.AddIntPersistentListener(chests[i].onClick, new UnityAction<int>(stage.Pick), i);
        }

        Button journey = MakeTextButton(canvas, "JourneyButton", "See Your Journey", new Vector2(640, -430), new Vector2(400, 95));
        ClearClicks(journey);
        UnityEventTools.AddPersistentListener(journey.onClick, new UnityAction(stage.ContinueToJourney));
        stage.journeyButton = journey;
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

        // Dark box behind the title, ending text and stars so they are easy to read.
        Image header = MakeImage(canvas, "HeaderPanel", null, new Vector2(0, 330), new Vector2(1750, 330));
        header.color = new Color(0f, 0f, 0f, 0.55f);
        header.raycastTarget = false;
        GameObject finalBg = FindChild(canvas, "BackGround");
        header.transform.SetSiblingIndex(finalBg != null ? finalBg.transform.GetSiblingIndex() + 1 : 0);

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

        Image panel = MakeImage(canvas, "JourneyPanel", null, new Vector2(230, -95), new Vector2(1180, 440));
        panel.color = new Color(0f, 0f, 0f, 0.6f);
        panel.raycastTarget = false;
        final.journeyText = MakeText(panel.transform, "JourneyText", "", Vector2.zero, new Vector2(1120, 400), 30,
            Color.white);
        final.journeyText.alignment = TextAlignmentOptions.TopLeft;

        final.characterSpot = MakePoint(canvas, "CharacterSpot", new Vector2(-690, -150));

        Sprite star = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/star.png");
        final.stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            final.stars[i] = MakeImage(canvas, "Star" + (i + 1), star, new Vector2(-100 + i * 100, 185), new Vector2(85, 85));
            final.stars[i].raycastTarget = false;
        }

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

        foreach (string name in OldStages)
        {
            int index = scenes.FindIndex(s => s.path == ScenesFolder + name + ".unity");
            if (index >= 0) scenes[index] = new EditorBuildSettingsScene(scenes[index].path, false);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ------------------------------------------------------------------ Helpers

    // Deletes objects this builder made before, so they are rebuilt fresh.
    static void RemoveOld(Scene scene, Transform canvas, string managerName, params string[] childNames)
    {
        GameObject manager = scene.GetRootGameObjects().FirstOrDefault(g => g.name == managerName);
        if (manager != null) Object.DestroyImmediate(manager);

        foreach (string name in childNames)
        {
            GameObject old;
            while ((old = FindChild(canvas, name)) != null)
                Object.DestroyImmediate(old);
        }
    }

    static TMP_Text NumberOf(Button button)
    {
        return FindChild(button.transform, "NumberText").GetComponent<TMP_Text>();
    }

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

    static void ClearClicks(Button button)
    {
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
    }
}
