using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// On the level button prefab.
public class LevelButton : MonoBehaviour
{
    public Button button;
    public TMP_Text numberText;
    public GameObject lockedLabel;      // optional: a "LOCKED" text object
    public Image[] starIcons;           // 3 small star images
    public Color starOn = new Color(1f, .82f, .25f);
    public Color starOff = new Color(1f, 1f, 1f, .25f);

    public void Setup(int n, int stars, bool locked, Action onClick)
    {
        numberText.text = n.ToString();
        button.interactable = !locked;
        if (lockedLabel) lockedLabel.SetActive(locked);
        for (int i = 0; i < starIcons.Length; i++)
        {
            starIcons[i].gameObject.SetActive(!locked);
            starIcons[i].color = i < stars ? starOn : starOff;
        }
        button.onClick.AddListener(() => onClick());
    }
}
