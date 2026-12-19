using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The brain of the "Game" scene: starts the level, tracks hearts and coins, shows win / lose / pause.
public class GameController : MonoBehaviour
{
    public static GameController Instance;
    public enum State { Countdown, Playing, Paused, Ended }

    [Header("Scene objects")]
    public LevelGenerator level;
    public RunnerPlayer player;
    public CameraRig cameraRig;

    [Header("HUD")]
    public Image[] heartIcons;          // 3 hearts
    public TMP_Text levelText, coinText, countdownText;
    public Slider progressBar;

    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject winPanel, losePanel;
    public TMP_Text winTitle, winInfo, loseInfo;
    public Image[] winStars;            // 3 stars
    public GameObject nextButton;
    public Color starOn = new Color(1f, .82f, .25f);
    public Color starOff = new Color(1f, 1f, 1f, .2f);

    public State Current { get; private set; }
    public bool IsPlaying => Current == State.Playing;

    int hearts, coins;

    void Awake() { Instance = this; }

    void Start()
    {
        Application.targetFrameRate = 60;
        StartLevel(SaveData.SelectedLevel);
    }

    void StartLevel(int n)
    {
        Time.timeScale = 1f;
        level.Build(n);
        hearts = 3;
        coins = 0;

        pausePanel.SetActive(false);
        winPanel.SetActive(false);
        losePanel.SetActive(false);

        levelText.text = n + ". " + level.CurrentTheme.name;
        UpdateHearts();
        UpdateCoins();
        progressBar.value = 0;

        cameraRig.target = player.transform;
        cameraRig.SetTheme(level.CurrentTheme);

        player.SetSpeed(level.Speed);
        player.Place(level.StartPoint);

        Current = State.Countdown;
        StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        countdownText.gameObject.SetActive(true);
        for (int i = 3; i >= 1; i--)
        {
            countdownText.text = i.ToString();
            countdownText.alpha = 1f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime;
                countdownText.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, t);
                yield return null;
            }
        }
        Current = State.Playing;
        player.SetRunning(true);
        countdownText.text = "GO!";
        float g = 0f;
        while (g < .6f)
        {
            g += Time.deltaTime;
            countdownText.alpha = 1f - g / .6f;
            yield return null;
        }
        countdownText.gameObject.SetActive(false);
    }

    void Update()
    {
        if ((Current == State.Playing || Current == State.Paused) && GameInput.PauseDown())
            TogglePause();

        if (Current == State.Playing)
            progressBar.value = Mathf.Clamp01(player.transform.position.x / level.EndX);
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && Current == State.Playing) SetPaused(true);
    }

    // ---------- events from the game ----------
    public void AddCoin() { coins++; UpdateCoins(); }

    public void OnPlayerHurt()
    {
        if (Current != State.Playing) return;
        hearts--;
        UpdateHearts();
        cameraRig.Shake(.4f);
        if (hearts <= 0) Lose();
    }

    public void OnPlayerFell()
    {
        if (Current != State.Playing) return;
        hearts--;
        UpdateHearts();
        cameraRig.Shake(.3f);
        if (hearts <= 0) { Lose(); return; }
        Platform p = level.GetRespawn(player.transform.position.x);
        player.Respawn(new Vector2(p.Left + 40f * LevelGenerator.U, p.TopY));
    }

    public void Win()
    {
        if (Current != State.Playing) return;
        Current = State.Ended;
        player.SetRunning(false);

        int n = level.Level;
        float ratio = coins / (float)Mathf.Max(1, level.TotalCoins);
        int stars = 1 + (ratio >= .6f ? 1 : 0) + (ratio >= .95f ? 1 : 0);

        SaveData.SetStars(n, stars);
        SaveData.Unlocked = Mathf.Max(SaveData.Unlocked, Mathf.Min(SaveData.TotalLevels, n + 1));
        SaveData.Save();

        winTitle.text = n == SaveData.TotalLevels ? "Skyline conquered!" : "Level clear!";
        winInfo.text = "Coins " + coins + " / " + level.TotalCoins + ", hearts left " + hearts;
        nextButton.SetActive(n < SaveData.TotalLevels);
        winPanel.SetActive(true);
        StartCoroutine(ShowStars(stars));
    }

    void Lose()
    {
        Current = State.Ended;
        player.SetRunning(false);
        int pct = Mathf.RoundToInt(Mathf.Clamp01(player.transform.position.x / level.EndX) * 100f);
        loseInfo.text = "You collected " + coins + " coins and got " + pct + "% of the way.";
        losePanel.SetActive(true);
    }

    // ---------- pause ----------
    public void TogglePause()
    {
        if (Current == State.Playing) SetPaused(true);
        else if (Current == State.Paused) SetPaused(false);
    }

    void SetPaused(bool on)
    {
        Current = on ? State.Paused : State.Playing;
        pausePanel.SetActive(on);
        Time.timeScale = on ? 0f : 1f;
    }

    // ---------- buttons ----------
    public void OnRetry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnNext()
    {
        SaveData.SelectedLevel = Mathf.Min(SaveData.TotalLevels, level.Level + 1);
        OnRetry();
    }

    public void OnLevels()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }

    // ---------- HUD ----------
    void UpdateHearts()
    {
        for (int i = 0; i < heartIcons.Length; i++)
            heartIcons[i].color = i < hearts ? Color.white : new Color(1f, 1f, 1f, .25f);
    }

    void UpdateCoins()
    {
        coinText.text = "Coins " + coins + "/" + level.TotalCoins;
    }

    IEnumerator ShowStars(int earned)
    {
        for (int i = 0; i < winStars.Length; i++)
        {
            winStars[i].color = starOff;
            winStars[i].transform.localScale = Vector3.one;
        }
        yield return new WaitForSecondsRealtime(.35f);
        for (int i = 0; i < earned && i < winStars.Length; i++)
        {
            winStars[i].color = starOn;
            float k = 0f;
            while (k < 1f)
            {
                k += Time.unscaledDeltaTime / .4f;
                winStars[i].transform.localScale = Vector3.one * PopIn.EaseOutBack(Mathf.Clamp01(k));
                yield return null;
            }
            winStars[i].transform.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(.1f);
        }
    }
}
