using System.Collections.Generic;
using UnityEngine;

// Builds level 1..15 from a number (same maths as the web version).
// 1 Unity unit = 32 "web pixels". Web y goes down, Unity y goes up, so we use -y.
public class LevelGenerator : MonoBehaviour
{
    public const float U = 1f / 32f;

    [Header("Prefabs")]
    public Platform platformPrefab;
    public Enemy enemyPrefab;
    public GameObject coinPrefab;
    public GameObject spikePrefab;
    public GameObject flagPrefab;

    [Header("Sizes in units (centre pivot sprites)")]
    public float spikeHeight = 0.7f;
    public float enemyHeight = 0.9f;
    public float flagHeight = 3.75f;

    [Header("One theme per world (3 levels each)")]
    public Theme[] themes =
    {
        new Theme("Moonlit Meadow", "#14213d", "#3a5a8c", "#2a6f5c", "#5ef2c0", true),
        new Theme("Dune Sea",       "#3d1d3a", "#e8845a", "#9a6b2f", "#ffd23f"),
        new Theme("Frost Peaks",    "#0e2a47", "#8fd3f4", "#5d8fb0", "#e8fbff"),
        new Theme("Neon Harbor",    "#120a2e", "#6a2c91", "#5a2a7a", "#ff4f81", true),
        new Theme("Ember Works",    "#240b0b", "#c2411c", "#6b3a1c", "#ffb347"),
    };

    public int Level { get; private set; }
    public float Speed { get; private set; }          // units per second
    public float EndX { get; private set; }
    public int TotalCoins { get; private set; }
    public Theme CurrentTheme { get; private set; }
    public Vector2 StartPoint { get; private set; }   // where the player's feet start
    public readonly List<Platform> Platforms = new List<Platform>();

    System.Random rng;
    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    bool Chance(float p) => rng.NextDouble() < p;

    public void Build(int n)
    {
        foreach (Transform c in transform) Destroy(c.gameObject);
        Platforms.Clear();
        TotalCoins = 0;

        Level = n;
        rng = new System.Random(n * 7919 + 13);
        float sp = 250 + n * 14;
        Speed = sp * U;
        CurrentTheme = themes[Mathf.Clamp((n - 1) / 3, 0, themes.Length - 1)];

        float x = 560, y = 400;
        AddPlatform(-200, y, 760, false);
        StartPoint = new Vector2(113 * U, -400 * U);

        float target = 2800 + n * 330;
        float gm = Mathf.Min(sp * .5f, 100 + n * 11);

        while (x < target)
        {
            float gap = (n > 1 && Chance(.8f)) ? R(70, gm) : R(0, 30);
            float ny = Mathf.Clamp(y + R(-80, 70), 250, 450);
            float nx = x + gap;
            float w = R(220, 500);

            if (gap > 60)   // coin arc over the gap
            {
                float top = Mathf.Min(y, ny) - 100;
                for (int i = 0; i < 5; i++)
                {
                    float u = (i + .5f) / 5f;
                    AddCoin(x + gap * u, top + Mathf.Pow(2 * u - 1, 2) * 50);
                }
            }

            bool busy = false, crumble = false;
            if (n >= 2 && w >= 260 && Chance(.3f + n * .02f))
            {
                float sx = nx + R(110, w - 110);
                AddSpike(sx, ny);
                busy = true;
                for (int i = -1; i <= 1; i++) AddCoin(sx + 19 + i * 34, ny - 70 + Mathf.Abs(i) * 22);
            }
            else if (n >= 4 && w >= 300 && Chance(.35f))
            {
                AddEnemy(nx + w / 2, ny, nx + 30, nx + w - 30);
                busy = true;
            }
            if (!busy && n >= 6 && w < 340 && Chance(.3f)) crumble = true;
            if (!busy) for (int i = 0; i < 4; i++) AddCoin(nx + 50 + i * 36, ny - 50);

            AddPlatform(nx, ny, w, crumble);
            x = nx + w;
            y = ny;
        }

        AddPlatform(x, y, 700, false);
        EndX = (x + 380) * U;
        AddFlag(x + 380, y);
    }

    // Where to put the player after falling: the nearest safe island behind them.
    public Platform GetRespawn(float playerX)
    {
        Platform best = Platforms[0];
        foreach (var p in Platforms)
            if (!p.Fallen && p.Left < playerX - 20 * U && p.Left > best.Left) best = p;
        return best;
    }

    // ---------- spawners (px = web pixels) ----------
    void AddPlatform(float x, float y, float w, bool crumble)
    {
        var p = Instantiate(platformPrefab, transform);
        p.Init(x * U, -y * U, w * U, CurrentTheme, crumble);
        Platforms.Add(p);
    }

    void AddCoin(float x, float y)
    {
        Instantiate(coinPrefab, new Vector3(x * U, -y * U, 0), Quaternion.identity, transform);
        TotalCoins++;
    }

    void AddSpike(float sx, float y)
    {
        Instantiate(spikePrefab, new Vector3((sx + 19) * U, -y * U + spikeHeight / 2f, 0), Quaternion.identity, transform);
    }

    void AddEnemy(float x, float y, float a, float b)
    {
        var e = Instantiate(enemyPrefab, new Vector3(x * U, -y * U + enemyHeight / 2f, 0), Quaternion.identity, transform);
        e.Setup(a * U, b * U);
    }

    void AddFlag(float x, float y)
    {
        Instantiate(flagPrefab, new Vector3(x * U, -y * U + flagHeight / 2f, 0), Quaternion.identity, transform);
    }
}
