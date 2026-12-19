using System;
using UnityEngine;

// Colours for one world (3 levels). Edit them in the LevelGenerator Inspector.
[Serializable]
public class Theme
{
    public string name;
    public Color sky = Color.black;       // top of sky
    public Color horizon = Color.gray;    // bottom of sky
    public Color body = Color.gray;       // island body
    public Color top = Color.white;       // island top strip
    public bool stars;

    public Theme() { }

    public Theme(string name, string sky, string horizon, string body, string top, bool stars = false)
    {
        this.name = name;
        this.sky = Hex(sky);
        this.horizon = Hex(horizon);
        this.body = Hex(body);
        this.top = Hex(top);
        this.stars = stars;
    }

    public static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out var c);
        return c;
    }
}
