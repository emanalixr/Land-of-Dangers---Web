using UnityEngine;

public class LocationClickHandler : MonoBehaviour
{
    // Optional. Leave it empty in Stage2, Stage3, Stage4 and Stage5:
    // the script then uses the character that survived from Stage1.
    public CharacterFollower character;

    public bool moveCharacter = true;

    [Tooltip("Optional. After moving, the character turns to look at this object (for example the lion).")]
    public RectTransform faceTarget;

    public void HandleClick()
    {
        if (!moveCharacter)
            return;

        // After a scene change (or a restart) the reference saved in this scene
        // can point to a destroyed duplicate. Always prefer the living character.
        if (CharacterFollower.Instance != null)
            character = CharacterFollower.Instance;

        if (character == null)
            return;

        RectTransform place =
            GetComponent<RectTransform>();

        if (place != null)
        {
            character.MoveBeside(place);
        }

        if (faceTarget != null && faceTarget.gameObject.activeInHierarchy)
        {
            character.FaceTowards(faceTarget);
        }
    }
}
