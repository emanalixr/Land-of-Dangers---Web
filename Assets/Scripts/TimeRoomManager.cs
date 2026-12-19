using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Plays the 8 time rooms inside the Stage1 scene.
// TIME MOVES ONLY WHEN YOU MOVE: every step is one tick. When you stand still,
// the music stops, the world turns blue and everything freezes with you.
// The rules live in TimeSim.cs, the rooms in TimeRooms.cs. This script only draws and plays them.
public class TimeRoomManager : MonoBehaviour
{
    [Header("Scene objects (set by the builder)")]
    public RectTransform board;
    public Image background;
    public Sprite[] backgrounds;          // 0 bedroom, 1 fire, 2 garden, 3 sea, 4 night
    public Sprite lionSprite;
    public Sprite clockHeartSprite;       // the chest that is the "heart of the clock" in the final room
    public TMP_FontAsset font;

    [Header("HUD")]
    public TMP_Text titleText;
    public TMP_Text hintText;
    public TMP_Text stepText;
    public TMP_Text clockText;
    public TMP_Text luckyText;
    public TMP_Text frozenText;
    public RectTransform clockHand;
    public Image frozenTint;

    [Header("Story panel")]
    public GameObject storyPanel;
    public TMP_Text storyTitle;
    public TMP_Text storyText;
    public TMP_Text continueLabel;

    [Header("Feel")]
    public float moveTime = 0.17f;
    public float freezeDelay = 1.0f;

    static readonly string[] Music = { "music_clock", "music_tension", "music_hunt", "music_sea", "music_secret" };
    static readonly string[] Ambience = { "", "fire_loop", "amb_garden", "amb_sea", "amb_night" };
    static readonly float[] AmbienceVolume = { 0f, 0.4f, 0.55f, 0.6f, 0.55f };
    static readonly Color FrozenColor = new Color(0.12f, 0.2f, 0.45f, 0.32f);
    static readonly Color RewindColor = new Color(0.45f, 0.15f, 0.6f, 0.35f);

    enum Mode { Loading, Story, Play, Animating, Dead, Won }
    Mode mode = Mode.Loading;

    TimeSim sim;
    int roomIndex;
    float tile;
    readonly List<TimeSim> history = new List<TimeSim>();
    Action onContinue;
    int pendingMove = -1;
    float lastTick = -10f;
    bool frozen;
    float handAngle, handTarget;
    bool tock;

    // visuals
    RectTransform floorLayer, itemLayer, fxLayer, enemyLayer;
    readonly Dictionary<Cell, Image> flames = new Dictionary<Cell, Image>();
    readonly Dictionary<Cell, TMP_Text> flameNumbers = new Dictionary<Cell, TMP_Text>();
    readonly List<Image> gates = new List<Image>();
    readonly List<Image> plates = new List<Image>();
    readonly List<Image> switches = new List<Image>();
    readonly List<Image> shardImages = new List<Image>();
    Image exitImage;
    RectTransform[] lions = new RectTransform[0];
    Image[] ghosts = new Image[0];
    RectTransform playerRT;
    Graphic playerGraphic;
    Vector3 playerBaseScale = Vector3.one;
    bool facingRight = true;

    Sprite sTile, sFlame, sPlate, sSwitch, sGate, sPortal, sShard, sRing, sGlow;

    // ---------------------------------------------------------------- read by the automated tests
    public TimeSim Sim => sim;
    public int RoomIndex => roomIndex;
    public bool CanAct => mode == Mode.Play;
    public bool InStory => mode == Mode.Story;
    public bool IsFrozen => frozen;

    // ---------------------------------------------------------------- start

    void Start()
    {
        sTile = Resources.Load<Sprite>("UI/tile");
        sFlame = Resources.Load<Sprite>("UI/flame");
        sPlate = Resources.Load<Sprite>("UI/plate");
        sSwitch = Resources.Load<Sprite>("UI/switch");
        sGate = Resources.Load<Sprite>("UI/gate");
        sPortal = Resources.Load<Sprite>("UI/portal");
        sShard = Resources.Load<Sprite>("UI/shard");
        sRing = Resources.Load<Sprite>("UI/ring");
        sGlow = Resources.Load<Sprite>("UI/glow");
        if (font == null) font = TMP_Settings.defaultFontAsset;

        if (storyPanel != null) storyPanel.SetActive(false);
        if (frozenTint != null) frozenTint.color = Color.clear;
        if (frozenText != null) frozenText.gameObject.SetActive(false);
        StartCoroutine(Begin());
    }

    IEnumerator Begin()
    {
        // Wait one frame: the persistent character sets itself up in its own Start().
        yield return null;
        SetupPlayer();

        int first = Mathf.Clamp(GameData.room, 0, TimeRooms.All.Length - 1);
        LoadRoom(first);
        RoomDef r = TimeRooms.All[first];
        string intro = first == 0
            ? "The old clock gave you a lucky number: <color=#FFD54A>" + GameData.luckyNumber + "</color>\n\n" + r.hint
            : r.hint;
        ShowStory(r.title, intro, "Start", StartPlay);
    }

    void SetupPlayer()
    {
        CharacterFollower character = CharacterFollower.Instance;
        if (character != null && character.characterImage != null && character.characterImage.sprite != null)
        {
            character.SetScared(false);
            playerRT = character.characterImage.rectTransform;
            playerGraphic = character.characterImage;
            character.characterImage.enabled = true;
        }
        else
        {
            // No character (should not happen in the real game): a glowing dot stands in.
            Image dot = NewImage(transform.parent != null ? transform.parent : board.parent, "PlayerDot", sGlow,
                Vector2.zero, new Vector2(80, 80), new Color(1f, 0.85f, 0.3f));
            playerRT = dot.rectTransform;
            playerGraphic = dot;
        }
    }

    // ---------------------------------------------------------------- rooms

    public void LoadRoom(int index)
    {
        StopAllCoroutines();
        roomIndex = index;
        GameData.room = index;
        RoomDef r = TimeRooms.All[index];
        sim = new TimeSim(r, GameData.luckyNumber);
        history.Clear();
        history.Add(sim.Clone());
        pendingMove = -1;

        if (background != null && backgrounds != null && r.background < backgrounds.Length && backgrounds[r.background] != null)
            background.sprite = backgrounds[r.background];
        int place = Mathf.Clamp(r.background, 0, Music.Length - 1);
        AudioManager.PlayMusic(Music[place]);
        if (Ambience[place] == "") AudioManager.StopLoop();
        else AudioManager.PlayLoop(Ambience[place], AmbienceVolume[place]);

        if (titleText != null) titleText.text = r.title;
        SetHint(r.hint);
        if (luckyText != null) luckyText.text = "Your lucky number: <color=#FFD54A>" + GameData.luckyNumber + "</color>";

        BuildBoard();
        handAngle = handTarget = ClockAngle(sim.Clock);
        Render(true);
        PlacePlayer(sim.player);
        if (playerGraphic != null) playerGraphic.color = Color.white;
        SetFrozen(false, true);
    }

    void StartPlay()
    {
        mode = Mode.Play;
        lastTick = Time.time;
        Render(true);
    }

    // ---------------------------------------------------------------- input

    void Update()
    {
        // Buttons must not keep the keyboard focus (Space would click them again).
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);

        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (mode == Mode.Story)
            {
                if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                    Continue();
            }
            else if (mode == Mode.Play || mode == Mode.Animating)
            {
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Move(0);
                else if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Move(1);
                else if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Move(2);
                else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Move(3);
                else if (k.spaceKey.wasPressedThisFrame) Move(4);
                else if (k.rKey.wasPressedThisFrame) Retry();
            }
        }

        // Time freezes when the player stands still.
        if (mode == Mode.Play && !frozen && Time.time - lastTick > freezeDelay)
            SetFrozen(true, false);

        // The clock hand glides to its new number.
        handAngle = Mathf.LerpAngle(handAngle, handTarget, 1f - Mathf.Exp(-14f * Time.deltaTime));
        if (clockHand != null) clockHand.localRotation = Quaternion.Euler(0, 0, handAngle);

        // The exit glows; shards float.
        if (exitImage != null && sim != null && sim.ExitOpen)
            exitImage.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * 0.06f);
        for (int i = 0; i < shardImages.Count; i++)
            if (shardImages[i] != null)
                shardImages[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f + i) * 12f);
    }

    // Connected to the arrow buttons: 0 up, 1 down, 2 left, 3 right, 4 wait.
    public void Move(int direction)
    {
        if (direction < 0 || direction > 4) return;
        if (mode == Mode.Animating) { pendingMove = direction; return; }
        if (mode != Mode.Play) return;
        DoStep(Cell.Moves[direction]);
    }

    // Clicking a floor tile walks one step toward it (still only one tick per click).
    void ClickCell(Cell target)
    {
        if (mode != Mode.Play) return;
        if (target == sim.player) { Move(4); return; }
        Cell? first = FirstStepToward(target);
        if (first.HasValue) DoStep(first.Value);
    }

    Cell? FirstStepToward(Cell target)
    {
        var prev = new Dictionary<Cell, Cell>();
        var queue = new Queue<Cell>();
        queue.Enqueue(sim.player);
        prev[sim.player] = sim.player;
        Cell[] dirs = { Cell.Up, Cell.Down, Cell.Left, Cell.Right };
        while (queue.Count > 0)
        {
            Cell c = queue.Dequeue();
            if (c == target) break;
            foreach (Cell d in dirs)
            {
                Cell n = c + d;
                if (prev.ContainsKey(n) || !sim.CanEnter(n)) continue;
                prev[n] = c;
                queue.Enqueue(n);
            }
        }
        if (!prev.ContainsKey(target)) return null;
        Cell step = target;
        while (prev[step] != sim.player) step = prev[step];
        return new Cell(step.x - sim.player.x, step.y - sim.player.y);
    }

    // ---------------------------------------------------------------- one tick

    void DoStep(Cell move)
    {
        TimeSim before = sim.Clone();
        StepResult result = sim.Step(move);

        if (result == StepResult.Blocked)
        {
            AudioManager.Play("bump", 0.7f);
            if (sim.Tile(before.player + move) == 'G')
                SetHint("The gate is closed. " + GateHint());
            if (playerRT != null) Tween.Punch(playerRT, -0.06f, 0.15f);
            return;
        }

        history.Add(sim.Clone());
        StartCoroutine(AnimateTick(before, move, result));
    }

    IEnumerator AnimateTick(TimeSim before, Cell move, StepResult result)
    {
        mode = Mode.Animating;
        OnTimeMoves(before.player);

        if (move.x != 0) Face(move.x > 0);

        // Everyone moves at the same time: the child and every lion.
        Vector3 from = PlayerWorld(before.player), to = PlayerWorld(sim.player);
        RoomDef r = sim.room;
        var lionPaths = new List<Vector2>[r.enemies.Length];
        for (int i = 0; i < r.enemies.Length; i++)
        {
            EnemyDef e = r.enemies[i];
            lionPaths[i] = new List<Vector2> { CellPos(e.At(sim.time - 1)) };
            for (int s = 1; s <= e.speed; s++)
                lionPaths[i].Add(CellPos(e.AtIndex(e.offset + (sim.time - 1) * e.speed + s)));
            float dx = lionPaths[i][lionPaths[i].Count - 1].x - lionPaths[i][0].x;
            if (Mathf.Abs(dx) > 1f) FaceLion(i, dx > 0);
            if (i < ghosts.Length) ghosts[i].enabled = false;
        }

        float t = 0f;
        while (t < moveTime)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / moveTime));
            float hop = Mathf.Sin(k * Mathf.PI) * tile * 0.18f;
            if (playerRT != null)
                playerRT.position = Vector3.Lerp(from, to, k) + board.TransformVector(new Vector3(0, hop, 0));
            for (int i = 0; i < lions.Length; i++)
                lions[i].anchoredPosition = AlongPath(lionPaths[i], k) + new Vector2(0, hop * 0.7f);
            yield return null;
        }
        PlacePlayer(sim.player);
        Render(false);

        switch (result)
        {
            case StepResult.Caught:
            case StepResult.Burned:
                yield return Die(result);
                yield break;
            case StepResult.Won:
                yield return Win();
                yield break;
        }

        // Events of this tick.
        if (sim.shards != before.shards)
        {
            int got = 0;
            for (int i = 0; i < sim.ShardCount; i++)
                if (sim.HasShard(i) && !before.HasShard(i)) got = i;
            AudioManager.Play("shard");
            ScreenFader.Flash(new Color(0.5f, 0.9f, 1f, 0.35f), 0.5f);
            string text = got < r.shardTexts.Length ? r.shardTexts[got] : "A memory shard!";
            SetHint(sim.AllShards ? text + "\nThe clock's heart is open!" : text);
        }
        else if (sim.switchOn && !before.switchOn)
        {
            AudioManager.Play("switch");
            AudioManager.Play("door", 0.7f);
            ScreenFader.Flash(new Color(1f, 0.85f, 0.3f, 0.35f), 0.5f);
            foreach (Image g in gates) Tween.Punch(g.transform, 0.25f, 0.3f);
            SetHint("Clock " + sim.Clock + " = your lucky number! The gate opened.");
        }
        else if (sim.Tile(sim.player) == 'S' && !sim.switchOn)
        {
            AudioManager.Play("wrong", 0.4f);
            SetHint("The clock shows " + sim.Clock + ". The switch needs YOUR number: " + GameData.luckyNumber +
                    ". (Space = wait one tick)");
        }
        else if (sim.hasPlates && sim.GateOpen != before.GateOpenAt(before.time, before.player))
        {
            AudioManager.Play("door", 0.5f);
        }

        // Warnings: fire lighting up, and a growl when a lion will be next to you.
        foreach (Cell c in flames.Keys)
            if (sim.TrapBurning(c, sim.time) && !sim.TrapBurning(c, before.time))
            {
                AudioManager.Play("ignite", 0.35f);
                break;
            }
        for (int i = 0; i < r.enemies.Length; i++)
        {
            Cell next = sim.EnemyAt(i, sim.time + 1);
            if (Mathf.Abs(next.x - sim.player.x) + Mathf.Abs(next.y - sim.player.y) <= 1)
            {
                AudioManager.Play("growl", 0.7f);
                if (lions[i] != null) Tween.Punch(lions[i], 0.12f, 0.25f);
                break;
            }
        }

        mode = Mode.Play;
        if (pendingMove >= 0)
        {
            int m = pendingMove;
            pendingMove = -1;
            Move(m);
        }
    }

    static Vector2 AlongPath(List<Vector2> path, float k)
    {
        if (path.Count == 1) return path[0];
        float f = k * (path.Count - 1);
        int i = Mathf.Min(Mathf.FloorToInt(f), path.Count - 2);
        return Vector2.Lerp(path[i], path[i + 1], f - i);
    }

    // The moment time moves: tick sound, ripple, the world gets its colour back, the music plays.
    void OnTimeMoves(Cell from)
    {
        lastTick = Time.time;
        AudioManager.Play(tock ? "clock_tock" : "clock_tick", 1f);
        tock = !tock;
        SetFrozen(false, false);
        Ripple(CellPos(from), new Color(0.6f, 0.85f, 1f, 0.8f));
        handTarget = ClockAngle(sim.Clock);
        if (clockText != null)
        {
            clockText.text = sim.Clock.ToString();
            clockText.color = sim.Clock == GameData.luckyNumber ? new Color(1f, 0.84f, 0.3f) : Color.white;
            Tween.Punch(clockText.transform, 0.3f, 0.2f);
        }
        if (stepText != null) stepText.text = "Ticks: " + sim.time;
    }

    void SetFrozen(bool on, bool instant)
    {
        frozen = on;
        AudioManager.SetMusicFlow(!on);
        if (on && !instant) AudioManager.Play("time_stop", 0.7f);
        if (frozenTint != null)
        {
            if (instant) frozenTint.color = on ? FrozenColor : Color.clear;
            else
            {
                frozenTint.color = on ? new Color(FrozenColor.r, FrozenColor.g, FrozenColor.b, 0f) : frozenTint.color;
                Tween.Fade(frozenTint, on ? FrozenColor.a : 0f, on ? 0.25f : 0.12f);
            }
        }
        if (frozenText != null)
        {
            frozenText.gameObject.SetActive(on && mode == Mode.Play);
            if (on) Tween.Punch(frozenText.transform, 0.2f, 0.25f);
        }
    }

    // ---------------------------------------------------------------- lose, retry, win

    IEnumerator Die(StepResult how)
    {
        mode = Mode.Dead;
        GameData.rewinds++;
        bool lion = how == StepResult.Caught;
        AudioManager.Play(lion ? "roar" : "fire_burst");
        AudioManager.Play("heart_lost", 0.7f);
        ScreenFader.Flash(new Color(0.7f, 0f, 0f, 0.6f), 0.7f);
        Tween.Shake(board, 0.5f, 18f);
        if (playerGraphic != null) playerGraphic.color = new Color(1f, 0.35f, 0.35f);
        Ripple(CellPos(sim.player), new Color(1f, 0.3f, 0.2f, 0.9f));
        SetHint(lion ? "The lion caught you! Time rewinds..." : "The fire got you! Time rewinds...");
        yield return new WaitForSeconds(1.1f);
        yield return Rewind();
        SetHint("Time rewound. Watch the pattern and try another plan.");
    }

    // Connected to the Retry button (R key). The room starts again.
    public void Retry()
    {
        if (mode != Mode.Play || history.Count <= 1) return;
        StartCoroutine(RetryRoutine());
    }

    IEnumerator RetryRoutine()
    {
        mode = Mode.Dead;
        yield return Rewind();
        SetHint(sim.room.hint);
    }

    // VFX: time runs backwards to the start of the room.
    IEnumerator Rewind()
    {
        AudioManager.Play("time_rewind");
        AudioManager.SetMusicFlow(false);
        if (frozenTint != null) frozenTint.color = RewindColor;
        if (frozenText != null) frozenText.gameObject.SetActive(false);

        float each = Mathf.Clamp(0.9f / history.Count, 0.025f, 0.09f);
        for (int i = history.Count - 1; i >= 0; i--)
        {
            sim = history[i].Clone();
            Render(true);
            PlacePlayer(sim.player);
            handTarget = ClockAngle(sim.Clock);
            if (clockText != null) clockText.text = sim.Clock.ToString();
            yield return new WaitForSeconds(each);
        }

        sim = history[0].Clone();
        history.RemoveRange(1, history.Count - 1);
        if (playerGraphic != null) playerGraphic.color = Color.white;
        Render(true);
        PlacePlayer(sim.player);
        SetFrozen(false, true);
        mode = Mode.Play;
        lastTick = Time.time;
    }

    IEnumerator Win()
    {
        mode = Mode.Won;
        RoomDef r = sim.room;
        AudioManager.Play("win");
        AudioManager.Play("door", 0.6f);
        if (exitImage != null) Tween.Punch(exitImage.transform, 0.4f, 0.5f);
        if (playerRT != null) Tween.Punch(playerRT, 0.2f, 0.4f);
        Ripple(CellPos(sim.player), new Color(1f, 0.85f, 0.3f, 1f));
        ScreenFader.Flash(new Color(1f, 0.9f, 0.5f, 0.4f), 0.6f);
        SetHint(r.winText);
        GameData.totalTicks += sim.time;
        GameData.AddJourneyStep(r.title + ": " + r.winText + " (" + sim.time + " ticks)");
        yield return new WaitForSeconds(1.2f);

        int next = roomIndex + 1;
        if (next >= TimeRooms.All.Length)
        {
            ShowStory("Why Time Stopped", r.winText + "\n\n" + TimeRooms.Secret, "Your Journey", Finish);
            yield break;
        }

        LoadRoom(next);
        RoomDef n = TimeRooms.All[next];
        ShowStory(n.title, "<color=#FFD54A>" + r.winText + "</color>\n\n" + n.hint, "Enter Room", StartPlay);
    }

    void Finish()
    {
        GameData.ending = "time";
        GameData.hearts = GameData.rewinds <= 3 ? 3 : GameData.rewinds <= 9 ? 2 : 1;
        GameData.AddJourneyStep("You found the secret: plan every step, and luck will follow you.");
        GameFlow.LoadScene("FinalResult", 0.2f);
    }

    // ---------------------------------------------------------------- story panel

    void ShowStory(string title, string text, string button, Action next)
    {
        mode = Mode.Story;
        onContinue = next;
        AudioManager.SetMusicFlow(true);
        if (frozenText != null) frozenText.gameObject.SetActive(false);
        if (storyPanel == null) { Continue(); return; }
        storyPanel.SetActive(true);
        if (storyTitle != null) storyTitle.text = title;
        if (storyText != null) storyText.text = text;
        if (continueLabel != null) continueLabel.text = button;
        Tween.Punch(storyPanel.transform, 0.08f, 0.3f);
    }

    // Connected to the story panel's button (Enter / Space also work).
    public void Continue()
    {
        if (mode != Mode.Story) return;
        if (storyPanel != null) storyPanel.SetActive(false);
        Action next = onContinue;
        onContinue = null;
        mode = Mode.Loading;
        next?.Invoke();
    }

    // ---------------------------------------------------------------- drawing

    Vector2 CellPos(Cell c) =>
        new Vector2((c.x - (sim.width - 1) / 2f) * tile, ((sim.height - 1) / 2f - c.y) * tile);

    Vector3 PlayerWorld(Cell c) => board.TransformPoint(CellPos(c) + new Vector2(0, tile * 0.28f));

    void PlacePlayer(Cell c)
    {
        if (playerRT == null) return;
        playerRT.position = PlayerWorld(c);
        float height = Mathf.Max(1f, playerRT.rect.height);
        float s = tile * 1.35f / height * board.lossyScale.y / Mathf.Max(0.0001f, playerRT.parent != null ? playerRT.parent.lossyScale.y : 1f);
        playerBaseScale = new Vector3(s, s, 1f);
        Face(facingRight);
    }

    void Face(bool right)
    {
        facingRight = right;
        if (playerRT == null) return;
        // The Boy picture looks right, the Girl picture looks left.
        bool flip = GameData.gender == "Girl" ? right : !right;
        playerRT.localScale = new Vector3(playerBaseScale.x * (flip ? -1f : 1f), playerBaseScale.y, 1f);
    }

    void FaceLion(int i, bool right)
    {
        // The lion picture looks right.
        Vector3 s = lions[i].localScale;
        s.x = Mathf.Abs(s.x) * (right ? 1f : -1f);
        lions[i].localScale = s;
        if (i < ghosts.Length)
        {
            Vector3 g = ghosts[i].rectTransform.localScale;
            g.x = Mathf.Abs(g.x) * (right ? 1f : -1f);
            ghosts[i].rectTransform.localScale = g;
        }
    }

    float ClockAngle(int clock) => -36f * (clock % 10);

    void BuildBoard()
    {
        for (int i = board.childCount - 1; i >= 0; i--)
            Destroy(board.GetChild(i).gameObject);
        flames.Clear(); flameNumbers.Clear(); gates.Clear(); plates.Clear(); switches.Clear(); shardImages.Clear();
        exitImage = null;

        tile = Mathf.Min(1500f / sim.width, 690f / sim.height, 125f);
        board.sizeDelta = new Vector2(sim.width * tile, sim.height * tile);
        board.localScale = Vector3.one;

        // A dark glass plate under the room so the tiles are easy to read on any picture.
        Image shade = NewImage(board, "Shade", null, Vector2.zero, board.sizeDelta + new Vector2(30, 30),
            new Color(0.02f, 0.01f, 0.06f, 0.72f));
        shade.preserveAspect = false;

        floorLayer = NewLayer("Floor");
        itemLayer = NewLayer("Items");
        fxLayer = NewLayer("Effects");
        enemyLayer = NewLayer("Lions");

        Vector2 size = Vector2.one * tile;
        for (int y = 0; y < sim.height; y++)
        for (int x = 0; x < sim.width; x++)
        {
            Cell c = new Cell(x, y);
            char ch = sim.Tile(c);
            Vector2 p = CellPos(c);

            if (ch == '#')
            {
                if (!NextToFloor(c)) continue;
                Image wall = NewImage(floorLayer, "Wall", sTile, p, size * 1.02f, new Color(0.07f, 0.05f, 0.13f, 0.88f));
                wall.raycastTarget = false;
                continue;
            }

            bool checker = (x + y) % 2 == 0;
            Image floor = NewImage(floorLayer, "Floor " + x + "," + y, sTile, p, size * 0.96f,
                checker ? new Color(1f, 1f, 1f, 0.34f) : new Color(0.85f, 0.9f, 1f, 0.26f));
            floor.raycastTarget = true;
            Button b = floor.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            Cell captured = c;
            b.onClick.AddListener(() => ClickCell(captured));

            switch (ch)
            {
                case 'E':
                {
                    bool chest = sim.ShardCount > 0 && clockHeartSprite != null;
                    exitImage = NewImage(itemLayer, "Exit", chest ? clockHeartSprite : sPortal, p,
                        size * (chest ? 1.1f : 1.05f), chest ? Color.white : new Color(1f, 0.85f, 0.35f));
                    break;
                }
                case 'G':
                    gates.Add(NewImage(itemLayer, "Gate", sGate, p, size, new Color(0.75f, 0.55f, 0.3f)));
                    break;
                case 'S':
                {
                    Image sw = NewImage(itemLayer, "Switch", sSwitch, p, size * 0.8f, new Color(0.95f, 0.3f, 0.35f));
                    TMP_Text n = NewText(sw.transform, GameData.luckyNumber.ToString(), Vector2.zero, tile * 0.38f,
                        Color.white);
                    n.rectTransform.sizeDelta = size;
                    switches.Add(sw);
                    break;
                }
                case 'O':
                    plates.Add(NewImage(itemLayer, "Plate", sPlate, p, size * 0.85f, new Color(0.5f, 0.75f, 1f)));
                    break;
                case 'K':
                    shardImages.Add(NewImage(itemLayer, "Shard", sShard, p, size * 0.7f, new Color(0.55f, 0.95f, 1f)));
                    break;
            }

            if (TimeSim.TrapPhase(ch) >= 0)
            {
                Image f = NewImage(itemLayer, "Fire", sFlame, p, size * 0.9f, Color.white);
                flames[c] = f;
                TMP_Text n = NewText(floor.transform, "", new Vector2(tile * 0.3f, -tile * 0.3f), tile * 0.26f, Color.white);
                n.rectTransform.sizeDelta = size * 0.4f;
                flameNumbers[c] = n;
            }
        }

        // Shards keep the order of TimeSim (row by row), so index i matches.
        RoomDef r = sim.room;
        lions = new RectTransform[r.enemies.Length];
        ghosts = new Image[r.enemies.Length];
        for (int i = 0; i < r.enemies.Length; i++)
        {
            float big = r.enemies[i].speed > 1 ? 1.45f : 1.2f;
            ghosts[i] = NewImage(fxLayer, "LionNext", lionSprite, Vector2.zero, size * big, new Color(1f, 0.4f, 0.3f, 0.3f));
            Image lion = NewImage(enemyLayer, "Lion", lionSprite, Vector2.zero, size * big, Color.white);
            if (r.enemies[i].speed > 1)
            {
                TMP_Text x2 = NewText(lion.transform, "x2", new Vector2(tile * 0.4f, tile * 0.45f), tile * 0.3f,
                    new Color(1f, 0.85f, 0.3f));
                x2.rectTransform.sizeDelta = size * 0.6f;
            }
            lions[i] = lion.rectTransform;
        }
    }

    bool NextToFloor(Cell c)
    {
        for (int dx = -1; dx <= 1; dx++)
        for (int dy = -1; dy <= 1; dy++)
            if (sim.Tile(c.x + dx, c.y + dy) != '#') return true;
        return false;
    }

    // Shows the state of time "now": lions, fire, gate, shards, clock.
    void Render(bool snapLions)
    {
        if (sim == null) return;
        RoomDef r = sim.room;

        for (int i = 0; i < lions.Length; i++)
        {
            Cell now = sim.EnemyAt(i, sim.time);
            if (snapLions || mode != Mode.Animating) lions[i].anchoredPosition = CellPos(now);
            Cell next = sim.EnemyAt(i, sim.time + 1);
            ghosts[i].rectTransform.anchoredPosition = CellPos(next);
            ghosts[i].enabled = next != now && (mode == Mode.Play || mode == Mode.Animating || mode == Mode.Story);
            if (next.x != now.x) FaceLion(i, next.x > now.x);
        }

        foreach (var pair in flames)
        {
            bool burning = sim.TrapBurning(pair.Key, sim.time);
            bool soon = !burning && sim.TrapBurning(pair.Key, sim.time + 1);
            Image f = pair.Value;
            if (burning)
            {
                f.color = Color.white;
                f.rectTransform.localScale = Vector3.one;
            }
            else if (soon)
            {
                f.color = new Color(1f, 0.45f, 0.2f, 0.55f);
                f.rectTransform.localScale = Vector3.one * 0.45f;
            }
            else
            {
                f.color = new Color(1f, 0.5f, 0.3f, 0.15f);
                f.rectTransform.localScale = Vector3.one * 0.3f;
            }
            TMP_Text n = flameNumbers[pair.Key];
            n.text = sim.TrapTicksToChange(pair.Key, sim.time).ToString();
            n.color = burning ? new Color(1f, 0.85f, 0.3f) : new Color(0.7f, 0.9f, 1f);
        }

        bool open = sim.GateOpen;
        foreach (Image g in gates)
        {
            g.color = open ? new Color(0.75f, 0.55f, 0.3f, 0.18f) : new Color(0.75f, 0.55f, 0.3f, 1f);
            g.rectTransform.localScale = open ? new Vector3(1f, 0.25f, 1f) : Vector3.one;
        }

        bool held = sim.PlateHeld(sim.time, sim.player);
        foreach (Image p in plates)
            p.color = held ? new Color(0.5f, 1f, 0.6f) : new Color(0.5f, 0.75f, 1f, 0.9f);

        foreach (Image s in switches)
            s.color = sim.switchOn ? new Color(0.35f, 0.95f, 0.45f) : new Color(0.95f, 0.3f, 0.35f);

        for (int i = 0; i < shardImages.Count; i++)
            shardImages[i].enabled = !sim.HasShard(i);

        if (exitImage != null)
        {
            exitImage.color = sim.ExitOpen
                ? (sim.ShardCount > 0 ? Color.white : new Color(1f, 0.85f, 0.35f))
                : new Color(0.4f, 0.4f, 0.45f, 0.6f);
            if (!sim.ExitOpen) exitImage.rectTransform.localScale = Vector3.one;
        }

        if (clockText != null)
        {
            clockText.text = sim.Clock.ToString();
            clockText.color = sim.Clock == GameData.luckyNumber ? new Color(1f, 0.84f, 0.3f) : Color.white;
        }
        if (stepText != null) stepText.text = "Ticks: " + sim.time;
        handTarget = ClockAngle(sim.Clock);
    }

    string GateHint()
    {
        if (sim.hasPlates) return "Something must stand on the blue plate.";
        return "Stand on the switch when the clock shows " + GameData.luckyNumber + ".";
    }

    void SetHint(string text)
    {
        if (hintText == null) return;
        hintText.text = text;
        Tween.Punch(hintText.transform, 0.05f, 0.2f);
    }

    void Ripple(Vector2 position, Color color)
    {
        if (fxLayer == null) return;
        Image ring = NewImage(fxLayer, "Ripple", sRing, position, Vector2.one * tile, color);
        StartCoroutine(RippleRoutine(ring));
    }

    IEnumerator RippleRoutine(Image ring)
    {
        Color c = ring.color;
        float t = 0f;
        while (t < 0.45f && ring != null)
        {
            t += Time.deltaTime;
            float k = t / 0.45f;
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 2.6f, k);
            ring.color = new Color(c.r, c.g, c.b, c.a * (1f - k));
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }

    // ---------------------------------------------------------------- small UI helpers

    RectTransform NewLayer(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(board, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = board.sizeDelta;
        return rt;
    }

    Image NewImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = sprite != null;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TMP_Text NewText(Transform parent, string text, Vector2 pos, float fontSize, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(0, 0, 0, 200);
        return t;
    }
}
