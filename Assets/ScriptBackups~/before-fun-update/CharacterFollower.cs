using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CharacterFollower : MonoBehaviour
{
    // The one character that survives between scenes.
    // Clickable objects in any scene can reach it through CharacterFollower.Instance.
    public static CharacterFollower Instance { get; private set; }

    public Image characterImage;
    public Sprite boySprite;
    public Sprite girlSprite;

    [Header("Automatic Movement")]
    public float spacing = 25f;

    [Header("Scenes")]
    [Tooltip("The character is hidden in these scenes (menus).")]
    public string[] hiddenInScenes = { "Main Menu", "ChildScene", "NumberScene" };

    private Vector3 originalScale = Vector3.one;
    private Vector2 startPosition;

    void Awake()
    {
        if (characterImage == null)
            characterImage = GetComponent<Image>();

        if (characterImage == null)
        {
            Debug.LogError("Character Image is not assigned!");
            return;
        }

        // Read the size HERE (Awake), before any other script can call
        // UpdateCharacterImage(). Reading it later in Start() was the bug:
        // PersistentCharacterUI.Start() sometimes ran first, set the scale
        // to (0,0,0) and the character became invisible.
        originalScale = characterImage.rectTransform.localScale;
        if (originalScale.x == 0f || originalScale.y == 0f)
            originalScale = Vector3.one;

        startPosition = characterImage.rectTransform.anchoredPosition;
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        // Only the character inside the surviving CharacterCanvas becomes the Instance.
        // A duplicate CharacterCanvas is destroyed by PersistentCharacterUI.
        if (Instance == null || Instance == this)
            Instance = this;

        UpdateCharacterImage();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (characterImage == null)
            return;

        // Each new scene starts with the character in its default place.
        characterImage.rectTransform.anchoredPosition = startPosition;
        characterImage.rectTransform.localScale = originalScale;

        UpdateCharacterImage(scene.name);
    }

    public void UpdateCharacterImage()
    {
        UpdateCharacterImage(SceneManager.GetActiveScene().name);
    }

    public void UpdateCharacterImage(string sceneName)
    {
        if (characterImage == null)
            return;

        if (GameData.gender == "Boy")
        {
            characterImage.sprite = boySprite;
        }
        else if (GameData.gender == "Girl")
        {
            characterImage.sprite = girlSprite;
        }
        else
        {
            characterImage.sprite = null;
        }

        // Hide the character in menus and while no gender is chosen.
        bool hiddenHere = System.Array.IndexOf(hiddenInScenes, sceneName) >= 0;
        characterImage.enabled = !hiddenHere && characterImage.sprite != null;

        if (sceneName == "Stage1")
        {
            characterImage.rectTransform.localScale = originalScale;
        }
    }

    public bool IsVisible()
    {
        return characterImage != null &&
               characterImage.enabled &&
               characterImage.sprite != null &&
               characterImage.rectTransform.localScale.x != 0f;
    }

    // Puts the character exactly on a point of the scene (used as a start point).
    public void PlaceAt(RectTransform point)
    {
        if (characterImage == null || point == null)
            return;

        characterImage.rectTransform.position = point.position;
    }

    // Turns the character to look at a target without moving it.
    public void FaceTowards(RectTransform target)
    {
        if (characterImage == null || target == null)
            return;

        bool faceRight =
            target.position.x > characterImage.rectTransform.position.x;

        ApplyFacing(faceRight);
    }

    public void MoveBeside(RectTransform place)
    {
        if (characterImage == null || place == null)
            return;

        RectTransform character =
            characterImage.rectTransform;

        Vector3[] placeCorners = new Vector3[4];
        Vector3[] characterCorners = new Vector3[4];

        place.GetWorldCorners(placeCorners);
        character.GetWorldCorners(characterCorners);

        float placeWidth =
            Vector3.Distance(placeCorners[0], placeCorners[3]);

        float placeHeight =
            Vector3.Distance(placeCorners[0], placeCorners[1]);

        float characterWidth =
            Vector3.Distance(characterCorners[0], characterCorners[3]);

        float characterHeight =
            Vector3.Distance(characterCorners[0], characterCorners[1]);

        Vector3 difference =
            character.position - place.position;

        float xRatio =
            Mathf.Abs(difference.x) / (placeWidth / 2f + 1f);

        float yRatio =
            Mathf.Abs(difference.y) / (placeHeight / 2f + 1f);

        Vector3 newPosition = place.position;

        bool faceRight;

        if (xRatio >= yRatio)
        {
            float side = difference.x >= 0 ? 1f : -1f;

            newPosition.x += side *
                (placeWidth / 2f + characterWidth / 2f + spacing);

            faceRight = side < 0;
        }
        else
        {
            float side = difference.y >= 0 ? 1f : -1f;

            newPosition.y += side *
                (placeHeight / 2f + characterHeight / 2f + spacing);

            faceRight = difference.x <= 0;
        }

        character.position = newPosition;

        ApplyFacing(faceRight);
    }

    // Same direction rules as before:
    // the Boy picture looks right, the Girl picture looks left,
    // and the Girl is never flipped in Stage1.
    void ApplyFacing(bool faceRight)
    {
        RectTransform character = characterImage.rectTransform;

        if (GameData.gender == "Girl" &&
            SceneManager.GetActiveScene().name != "Stage1")
        {
            Vector3 scale = originalScale;

            scale.x = Mathf.Abs(originalScale.x) *
                (faceRight ? -1f : 1f);

            character.localScale = scale;
        }
        else if (GameData.gender == "Boy")
        {
            Vector3 scale = originalScale;

            scale.x = Mathf.Abs(originalScale.x) *
                (faceRight ? 1f : -1f);

            character.localScale = scale;
        }
    }
}
