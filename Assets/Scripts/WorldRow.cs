using TMPro;
using UnityEngine;

// On the world row prefab: a name label on the left and a place for 3 level buttons.
public class WorldRow : MonoBehaviour
{
    public TMP_Text label;
    public Transform buttonsParent;    // object with a Horizontal Layout Group
}
