using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;


// Menu: Skyhop > Build Everything
// Creates the sprites, prefabs, Menu scene, Game scene and Build Settings for you.
public static class SkyhopBuilder
{
    const string ArtDir = "Assets/Art/Generated";
    const string PrefabDir = "Assets/Prefabs";
    const string SceneDir = "Assets/Scenes";

    // ---------- colours ----------
    static Color H(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }
    static Color Ink => H("#0d1b2a");
    static Color Paper => H("#fff6d6");
    static Color Pink => H("#ff4f81");
    static Color Mint => H("#5ef2c0");
    static Color Sun => H("#ffd23f");
    static Color UiBlue => H("#1c3249");

    // ---------- anchors ----------
    static readonly Vector2 C = new Vector2(.5f, .5f);
    static readonly Vector2 TL = new Vector2(0f, 1f);
    static readonly Vector2 TR = new Vector2(1f, 1f);
    static readonly Vector2 TC = new Vector2(.5f, 1f);
    static readonly Vector2 BC = new Vector2(.5f, 0f);
    static readonly Vector2 ML = new Vector2(0f, .5f);

    class Sprites { public Sprite square, player, enemy, coin, spike, flag, heart, star, box; }
    class Prefs { public Platform platform; public Enemy enemy; public GameObject coin, spike, flag; }
    class UiPrefs { public WorldRow row; public LevelButton level; }

    static Sprites S;

    // =====================================================================
    [MenuItem("Skyhop/Build Everything")]
    public static void BuildAll()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("Skyhop",
                "TextMeshPro is not set up yet.\n\nGo to  Window > TextMeshPro > Import TMP Essential Resources,\nclick Import, then run  Skyhop > Build Everything  again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int ground = EnsureGroundLayer();
        Dir("Assets", "Art"); Dir("Assets/Art", "Generated");
        Dir("Assets", "Prefabs"); Dir(PrefabDir, "UI");
        Dir("Assets", "Scenes");

        S = MakeSprites();
        var pf = MakePrefabs(ground);
        var ui = MakeUiPrefabs();
        string menu = BuildMenuScene(ui);
        string game = BuildGameScene(pf, ground);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(menu, true),
            new EditorBuildSettingsScene(game, true),
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(menu);
        EditorUtility.DisplayDialog("Skyhop",
            "Done! The Menu scene is open.\n\n1. Set the Game view to 16:9.\n2. Press Play.", "OK");
    }

    // =====================================================================
    // Layer
    static int EnsureGroundLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 8; i < 32; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == "Ground") return i;
        for (int i = 8; i < 32; i++)
        {
            var sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = "Ground";
                tm.ApplyModifiedProperties();
                return i;
            }
        }
        throw new Exception("No free layer slot for 'Ground'.");
    }

    static void Dir(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    // =====================================================================
    // Sprites (simple shapes drawn with code. Replace them with Kenney art later.)
    static bool InRound(int x, int y, int w, int h, int r)
    {
        int cx = Mathf.Clamp(x, r, w - 1 - r), cy = Mathf.Clamp(y, r, h - 1 - r);
        int dx = x - cx, dy = y - cy;
        return dx * dx + dy * dy <= r * r;
    }

    static bool InPoly(Vector2[] poly, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > y) != (poly[j].y > y) &&
                x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
        }
        return inside;
    }

    static Sprite Save(string name, int w, int h, float ppu, Func<int, int, Color> f, bool point = true, float border = 0f)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, f(x, y));
        tex.Apply();

        string path = ArtDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        if (border > 0f) ti.spriteBorder = new Vector4(border, border, border, border);
        var set = new TextureImporterSettings();
        ti.ReadTextureSettings(set);
        set.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(set);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprites MakeSprites()
    {
        var s = new Sprites();
        Color pink = Pink, sun = Sun, clear = Color.clear;
        Color purple = H("#b14aed"), rim = H("#b78b00"), spikeCol = H("#f4f1ea");

        s.square = Save("square", 4, 4, 4f, (x, y) => Color.white);

        s.player = Save("player", 26, 36, 32f, (x, y) =>
        {
            if (!InRound(x, y, 26, 36, 7)) return clear;
            if (x >= 15 && x <= 22 && y >= 14 && y <= 22)
                return (x >= 19 && y >= 16 && y <= 20) ? Color.black : Color.white;
            if (y >= 29) return sun;
            return pink;
        });

        s.enemy = Save("enemy", 32, 28, 32f, (x, y) =>
        {
            float dx = (x - 15.5f) / 16f, dy = (y - 9f) / 18f;
            bool body = y <= 9 || dx * dx + dy * dy <= 1f;
            if (!body) return clear;
            bool eyeL = x >= 7 && x <= 12 && y >= 11 && y <= 18;
            bool eyeR = x >= 19 && x <= 24 && y >= 11 && y <= 18;
            if (eyeL || eyeR)
            {
                bool pupil = y >= 12 && y <= 15 && ((x >= 10 && x <= 12) || (x >= 22 && x <= 24));
                return pupil ? Color.black : Color.white;
            }
            return purple;
        });

        s.coin = Save("coin", 18, 18, 32f, (x, y) =>
        {
            float dx = x - 8.5f, dy = y - 8.5f, d = dx * dx + dy * dy;
            if (d > 81f) return clear;
            return d > 56f ? rim : sun;
        });

        s.spike = Save("spike", 38, 22, 32f, (x, y) =>
        {
            int lx = x % 13;
            float hgt = 22f * (1f - Mathf.Abs(lx - 6f) / 6.5f);
            return (x < 39 && y < hgt) ? spikeCol : clear;
        });

        s.flag = Save("flag", 64, 120, 32f, (x, y) =>
        {
            if (x <= 3) return Color.white;
            if (x >= 5 && x <= 59)
            {
                float t = (x - 5) / 54f;
                if (y <= 119 - t * 15f && y >= 88 + t * 16f) return pink;
            }
            return clear;
        });

        s.heart = Save("heart", 32, 30, 100f, (x, y) =>
        {
            float X = (x - 15.5f) / 13f, Y = (y - 13f) / 13f;
            float a = X * X + Y * Y - 1f;
            return (a * a * a - X * X * Y * Y * Y <= 0f) ? pink : clear;
        }, false);

        var star = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0) ? 15.5f : 6.5f;
            star[i] = new Vector2(15.5f + Mathf.Cos(ang) * r, 15.5f + Mathf.Sin(ang) * r);
        }
        s.star = Save("star", 32, 32, 100f, (x, y) => InPoly(star, x + .5f, y + .5f) ? Color.white : clear, false);

        s.box = Save("box", 32, 32, 100f, (x, y) => InRound(x, y, 32, 32, 10) ? Color.white : clear, false, 10f);
        return s;
    }

    // =====================================================================
    // Game prefabs
    static GameObject SavePrefab(GameObject go, string name)
    {
        var asset = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return asset;
    }

    static SpriteRenderer SR(GameObject go, Sprite sp, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        return sr;
    }

    static Prefs MakePrefabs(int ground)
    {
        var p = new Prefs();

        // Platform (one-way island)
        var go = new GameObject("Platform");
        go.layer = ground;
        var sr = SR(go, S.square, 0);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(4f, 1f);
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(4f, 1f);
        box.usedByEffector = true;
        var eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 170f;
        var top = new GameObject("Top");
        top.transform.SetParent(go.transform, false);
        var tsr = SR(top, S.square, 1);
        tsr.drawMode = SpriteDrawMode.Tiled;
        tsr.size = new Vector2(4f, .28f);
        var plat = go.AddComponent<Platform>();
        plat.body = sr;
        plat.topStrip = tsr;
        p.platform = SavePrefab(go, "Platform").GetComponent<Platform>();

        // Coin
        go = new GameObject("Coin");
        SR(go, S.coin, 5);
        var cc = go.AddComponent<CircleCollider2D>();
        cc.radius = .3f; cc.isTrigger = true;
        go.AddComponent<Coin>();
        p.coin = SavePrefab(go, "Coin");

        // Spike
        go = new GameObject("Spike");
        SR(go, S.spike, 3);
        var sb = go.AddComponent<BoxCollider2D>();
        sb.size = new Vector2(1.1f, .55f); sb.offset = new Vector2(0, -.05f); sb.isTrigger = true;
        go.AddComponent<Spike>();
        p.spike = SavePrefab(go, "Spike");

        // Enemy
        go = new GameObject("Enemy");
        SR(go, S.enemy, 4);
        var eb = go.AddComponent<BoxCollider2D>();
        eb.size = new Vector2(.9f, .8f); eb.isTrigger = true;
        go.AddComponent<Enemy>();
        p.enemy = SavePrefab(go, "Enemy").GetComponent<Enemy>();

        // Flag
        go = new GameObject("Flag");
        SR(go, S.flag, 2);
        var fb = go.AddComponent<BoxCollider2D>();
        fb.size = new Vector2(2f, 3.75f); fb.isTrigger = true;
        go.AddComponent<Flag>();
        p.flag = SavePrefab(go, "Flag");

        return p;
    }

    // =====================================================================
    // UI helpers
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        if (parent) go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = anchor;
        r.anchoredPosition = pos; r.sizeDelta = size;
    }

    static TMP_Text Text(Transform parent, string name, string text, float fontSize, Color col,
        TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = NewRect(name, parent);
        Place(r, anchor, pos, size);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = TMP_Settings.defaultFontAsset;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.color = col;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static Image Img(Transform parent, string name, Sprite sp, Color col, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false)
    {
        var r = NewRect(name, parent);
        Place(r, anchor, pos, size);
        var im = r.gameObject.AddComponent<Image>();
        im.sprite = sp;
        im.color = col;
        im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        im.raycastTarget = false;
        return im;
    }

    static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, bool primary, float fontSize = 44f)
    {
        var im = Img(parent, label + " Button", S.box, primary ? Sun : UiBlue, anchor, pos, size, true);
        im.raycastTarget = true;
        var b = im.gameObject.AddComponent<Button>();
        b.targetGraphic = im;
        var colors = b.colors;
        colors.disabledColor = new Color(.78f, .78f, .78f, .4f);
        b.colors = colors;
        var t = Text(im.transform, "Label", label, fontSize, primary ? Ink : Paper, TextAlignmentOptions.Center, C, Vector2.zero, size);
        Stretch(t.rectTransform);
        return b;
    }

    static Slider MakeSlider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var root = NewRect("Progress", parent);
        Place(root, anchor, pos, size);
        var bg = NewRect("Background", root);
        Stretch(bg);
        var bgi = bg.gameObject.AddComponent<Image>();
        bgi.sprite = S.box; bgi.type = Image.Type.Sliced; bgi.color = new Color(0, 0, 0, .55f); bgi.raycastTarget = false;
        var area = NewRect("Fill Area", root);
        Stretch(area);
        var fill = NewRect("Fill", area);
        fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero;
        var fi = fill.gameObject.AddComponent<Image>();
        fi.sprite = S.box; fi.type = Image.Type.Sliced; fi.color = Mint; fi.raycastTarget = false;
        var sl = root.gameObject.AddComponent<Slider>();
        sl.fillRect = fill;
        sl.direction = Slider.Direction.LeftToRight;
        sl.minValue = 0; sl.maxValue = 1; sl.value = 0;
        sl.interactable = false;
        return sl;
    }

    static Canvas MakeCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = .5f;

        var es = new GameObject("EventSystem", typeof(EventSystem));
        es.AddComponent<StandaloneInputModule>();
        return c;
    }

    static GameObject Overlay(Transform parent, string name)
    {
        var r = NewRect(name, parent);
        Stretch(r);
        var im = r.gameObject.AddComponent<Image>();
        im.color = new Color(.03f, .07f, .1f, .74f);
        return r.gameObject;
    }

    static RectTransform Box(Transform parent, Vector2 size)
    {
        var im = Img(parent, "Box", S.box, UiBlue, C, Vector2.zero, size, true);
        im.gameObject.AddComponent<PopIn>();
        return (RectTransform)im.transform;
    }

    static GameObject CameraObject(Color bg)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 270f / 32f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        go.AddComponent<AudioListener>();
        go.transform.position = new Vector3(15f, -270f / 32f, -10f);
        return go;
    }

    // =====================================================================
    // UI prefabs for the level-select list
    static UiPrefs MakeUiPrefabs()
    {
        var u = new UiPrefs();

        // LevelButton
        var go = new GameObject("LevelButton", typeof(RectTransform));
        ((RectTransform)go.transform).sizeDelta = new Vector2(270, 130);
        var bg = go.AddComponent<Image>();
        bg.sprite = S.box; bg.type = Image.Type.Sliced; bg.color = UiBlue;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;
        var colors = btn.colors;
        colors.disabledColor = new Color(.78f, .78f, .78f, .4f);
        btn.colors = colors;
        var num = Text(go.transform, "Number", "1", 60, Paper, TextAlignmentOptions.Center, C, new Vector2(0, 18), new Vector2(250, 70));
        var stars = new Image[3];
        for (int i = 0; i < 3; i++)
            stars[i] = Img(go.transform, "Star" + (i + 1), S.star, Sun, C, new Vector2(-44 + i * 44, -34), new Vector2(36, 36));
        var locked = Text(go.transform, "Locked", "LOCKED", 28, Sun, TextAlignmentOptions.Center, C, new Vector2(0, -34), new Vector2(250, 40));
        locked.gameObject.SetActive(false);
        var lb = go.AddComponent<LevelButton>();
        lb.button = btn; lb.numberText = num; lb.lockedLabel = locked.gameObject; lb.starIcons = stars;
        u.level = SaveUiPrefab(go, "LevelButton").GetComponent<LevelButton>();

        // WorldRow
        go = new GameObject("WorldRow", typeof(RectTransform));
        ((RectTransform)go.transform).sizeDelta = new Vector2(1500, 140);
        var label = Text(go.transform, "Label", "World", 38, Paper, TextAlignmentOptions.MidlineRight, ML, Vector2.zero, new Vector2(520, 100));
        var holder = NewRect("Buttons", go.transform);
        Place(holder, ML, new Vector2(580, 0), new Vector2(900, 130));
        var hl = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 30;
        hl.childAlignment = TextAnchor.MiddleLeft;
        hl.childControlWidth = false; hl.childControlHeight = false;
        hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
        var wr = go.AddComponent<WorldRow>();
        wr.label = label; wr.buttonsParent = holder;
        u.row = SaveUiPrefab(go, "WorldRow").GetComponent<WorldRow>();

        return u;
    }

    static GameObject SaveUiPrefab(GameObject go, string name)
    {
        var asset = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/UI/" + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return asset;
    }

    // =====================================================================
    // MENU scene
    static string BuildMenuScene(UiPrefs ui)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CameraObject(Ink);
        var canvas = MakeCanvas();
        var mc = new GameObject("MenuController").AddComponent<MenuController>();

        // Title
        var title = NewRect("TitlePanel", canvas.transform);
        Stretch(title);
        title.gameObject.AddComponent<PopIn>();
        var shadow = Text(title, "LogoShadow", "SKYHOP", 260, Pink, TextAlignmentOptions.Center, C, new Vector2(6, 160), new Vector2(1400, 300));
        var logo = Text(title, "Logo", "SKYHOP", 260, Paper, TextAlignmentOptions.Center, C, new Vector2(0, 170), new Vector2(1400, 300));
        shadow.gameObject.AddComponent<Bob>();
        logo.gameObject.AddComponent<Bob>();
        Text(title, "Tagline", "Hop across sky islands, grab coins and reach the flag.\n15 levels, 5 worlds.", 44, Paper,
            TextAlignmentOptions.Center, C, new Vector2(0, -50), new Vector2(1300, 140));
        var play = Btn(title, "Play", C, new Vector2(-230, -270), new Vector2(380, 110), true, 52);
        var how = Btn(title, "How to play", C, new Vector2(230, -270), new Vector2(380, 110), false, 46);

        // How to play
        var howP = NewRect("HowPanel", canvas.transform);
        Stretch(howP);
        howP.gameObject.AddComponent<PopIn>();
        Text(howP, "Title", "How to play", 100, Sun, TextAlignmentOptions.Center, C, new Vector2(0, 330), new Vector2(1200, 140));
        Text(howP, "Body",
            "You run on your own. Jump over gaps and spikes, stomp the blobs, and avoid crumbling islands.\n\n" +
            "Space, Up, W, click or tap to jump. Press again in the air to double jump. Hold for a higher jump.\n\n" +
            "P or Esc pauses.",
            46, Paper, TextAlignmentOptions.Center, C, new Vector2(0, 30), new Vector2(1400, 600));
        var got = Btn(howP, "Got it", C, new Vector2(0, -360), new Vector2(380, 110), true, 52);

        // Level select
        var sel = NewRect("SelectPanel", canvas.transform);
        Stretch(sel);
        sel.gameObject.AddComponent<PopIn>();
        Text(sel, "Title", "Choose a level", 90, Sun, TextAlignmentOptions.Center, TC, new Vector2(0, -30), new Vector2(1200, 110));
        var list = NewRect("LevelList", sel);
        Place(list, C, new Vector2(0, -20), new Vector2(1500, 760));
        var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 14;
        vl.childAlignment = TextAnchor.MiddleCenter;
        vl.childControlWidth = false; vl.childControlHeight = false;
        vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;
        var back = Btn(sel, "Back", BC, new Vector2(0, 30), new Vector2(300, 90), false, 44);

        // Wire
        mc.titlePanel = title.gameObject;
        mc.howPanel = howP.gameObject;
        mc.selectPanel = sel.gameObject;
        mc.listParent = list;
        mc.worldRowPrefab = ui.row;
        mc.levelButtonPrefab = ui.level;
        UnityEventTools.AddPersistentListener(play.onClick, mc.ShowSelect);
        UnityEventTools.AddPersistentListener(how.onClick, mc.ShowHow);
        UnityEventTools.AddPersistentListener(got.onClick, mc.ShowTitle);
        UnityEventTools.AddPersistentListener(back.onClick, mc.ShowTitle);

        howP.gameObject.SetActive(false);
        sel.gameObject.SetActive(false);

        string path = SceneDir + "/Menu.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    // =====================================================================
    // GAME scene
    static string BuildGameScene(Prefs pf, int ground)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camGO = CameraObject(H("#3a5a8c"));
        var rig = camGO.AddComponent<CameraRig>();

        // Level generator
        var gen = new GameObject("Level").AddComponent<LevelGenerator>();
        gen.platformPrefab = pf.platform;
        gen.enemyPrefab = pf.enemy;
        gen.coinPrefab = pf.coin;
        gen.spikePrefab = pf.spike;
        gen.flagPrefab = pf.flag;
        gen.spikeHeight = 22f / 32f;
        gen.enemyHeight = 28f / 32f;
        gen.flagHeight = 3.75f;

        // Player
        var pl = new GameObject("Player");
        pl.tag = "Player";
        pl.transform.position = new Vector3(3.5f, -11.4f, 0);
        var rb = pl.AddComponent<Rigidbody2D>();
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.freezeRotation = true;
        var cap = pl.AddComponent<CapsuleCollider2D>();
        cap.size = new Vector2(.75f, 1.1f);
        var vis = new GameObject("Visual");
        vis.transform.SetParent(pl.transform, false);
        var psr = SR(vis, S.player, 10);
        var feet = new GameObject("Feet");
        feet.transform.SetParent(pl.transform, false);
        feet.transform.localPosition = new Vector3(0, -.55f, 0);
        var rp = pl.AddComponent<RunnerPlayer>();
        rp.feet = feet.transform;
        rp.visual = vis.transform;
        rp.sprite = psr;
        rp.groundMask = 1 << ground;

        // Controller
        var gc = new GameObject("GameController").AddComponent<GameController>();
        gc.level = gen; gc.player = rp; gc.cameraRig = rig;

        // UI
        var canvas = MakeCanvas();
        var hud = NewRect("HUD", canvas.transform);
        Stretch(hud);

        gc.heartIcons = new Image[3];
        for (int i = 0; i < 3; i++)
            gc.heartIcons[i] = Img(hud, "Heart" + (i + 1), S.heart, Color.white, TL, new Vector2(40 + i * 68, -28), new Vector2(60, 56));

        gc.levelText = Text(hud, "LevelText", "1. Moonlit Meadow", 40, Paper, TextAlignmentOptions.MidlineLeft, TL, new Vector2(260, -26), new Vector2(560, 60));
        gc.coinText = Text(hud, "CoinText", "Coins 0/0", 40, Sun, TextAlignmentOptions.MidlineLeft, TL, new Vector2(840, -26), new Vector2(330, 60));
        gc.progressBar = MakeSlider(hud, TL, new Vector2(1190, -45), new Vector2(520, 22));
        var pauseBtn = Btn(hud, "II", TR, new Vector2(-30, -22), new Vector2(90, 80), false, 44);
        gc.countdownText = Text(canvas.transform, "Countdown", "3", 260, Paper, TextAlignmentOptions.Center, C, Vector2.zero, new Vector2(900, 400));
        gc.countdownText.gameObject.SetActive(false);

        // Pause panel
        var pause = Overlay(canvas.transform, "PausePanel");
        var pb = Box(pause.transform, new Vector2(1000, 520));
        Text(pb, "Title", "Paused", 110, Sun, TextAlignmentOptions.Center, C, new Vector2(0, 130), new Vector2(900, 150));
        var bResume = Btn(pb, "Resume", C, new Vector2(-330, -120), new Vector2(300, 100), true);
        var bRestart = Btn(pb, "Restart", C, new Vector2(0, -120), new Vector2(300, 100), false);
        var bLevels1 = Btn(pb, "Levels", C, new Vector2(330, -120), new Vector2(300, 100), false);

        // Win panel
        var win = Overlay(canvas.transform, "WinPanel");
        var wb = Box(win.transform, new Vector2(1200, 720));
        gc.winTitle = Text(wb, "Title", "Level clear!", 100, Sun, TextAlignmentOptions.Center, C, new Vector2(0, 270), new Vector2(1100, 140));
        gc.winStars = new Image[3];
        for (int i = 0; i < 3; i++)
            gc.winStars[i] = Img(wb, "Star" + (i + 1), S.star, Sun, C, new Vector2(-190 + i * 190, 90), new Vector2(160, 160));
        gc.winInfo = Text(wb, "Info", "Coins 0 / 0, hearts left 3", 42, Paper, TextAlignmentOptions.Center, C, new Vector2(0, -90), new Vector2(1100, 80));
        var bNext = Btn(wb, "Next level", C, new Vector2(-380, -250), new Vector2(340, 100), true, 40);
        var bRetry2 = Btn(wb, "Replay", C, new Vector2(0, -250), new Vector2(340, 100), false);
        var bLevels2 = Btn(wb, "Levels", C, new Vector2(380, -250), new Vector2(340, 100), false);
        gc.nextButton = bNext.gameObject;

        // Lose panel
        var lose = Overlay(canvas.transform, "LosePanel");
        var lb = Box(lose.transform, new Vector2(1100, 560));
        Text(lb, "Title", "Out of hearts", 100, Sun, TextAlignmentOptions.Center, C, new Vector2(0, 170), new Vector2(1000, 140));
        gc.loseInfo = Text(lb, "Info", "You collected 0 coins.", 42, Paper, TextAlignmentOptions.Center, C, new Vector2(0, 10), new Vector2(950, 130));
        var bRetry3 = Btn(lb, "Try again", C, new Vector2(-200, -180), new Vector2(340, 100), true);
        var bLevels3 = Btn(lb, "Levels", C, new Vector2(200, -180), new Vector2(340, 100), false);

        // Wire buttons
        UnityEventTools.AddPersistentListener(pauseBtn.onClick, gc.TogglePause);
        UnityEventTools.AddPersistentListener(bResume.onClick, gc.TogglePause);
        UnityEventTools.AddPersistentListener(bRestart.onClick, gc.OnRetry);
        UnityEventTools.AddPersistentListener(bLevels1.onClick, gc.OnLevels);
        UnityEventTools.AddPersistentListener(bNext.onClick, gc.OnNext);
        UnityEventTools.AddPersistentListener(bRetry2.onClick, gc.OnRetry);
        UnityEventTools.AddPersistentListener(bLevels2.onClick, gc.OnLevels);
        UnityEventTools.AddPersistentListener(bRetry3.onClick, gc.OnRetry);
        UnityEventTools.AddPersistentListener(bLevels3.onClick, gc.OnLevels);

        gc.pausePanel = pause;
        gc.winPanel = win;
        gc.losePanel = lose;
        pause.SetActive(false);
        win.SetActive(false);
        lose.SetActive(false);

        string path = SceneDir + "/Game.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }
}
