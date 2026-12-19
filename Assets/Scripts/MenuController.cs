using UnityEngine;
using UnityEngine.SceneManagement;

// Goes in the "Menu" scene. Title -> Level select (5 worlds x 3 levels).
public class MenuController : MonoBehaviour
{
    public GameObject titlePanel, howPanel, selectPanel;

    [Header("Level select")]
    public Transform listParent;            // object with a Vertical Layout Group
    public WorldRow worldRowPrefab;
    public LevelButton levelButtonPrefab;
    public string[] worldNames = { "Moonlit Meadow", "Dune Sea", "Frost Peaks", "Neon Harbor", "Ember Works" };

    void Start()
    {
        Time.timeScale = 1f;
        BuildLevelSelect();
        ShowTitle();
    }

    void BuildLevelSelect()
    {
        foreach (Transform c in listParent) Destroy(c.gameObject);
        int unlocked = SaveData.Unlocked;

        for (int w = 0; w < 5; w++)
        {
            var row = Instantiate(worldRowPrefab, listParent);
            row.label.text = worldNames[w];
            for (int i = 1; i <= 3; i++)
            {
                int n = w * 3 + i;
                var b = Instantiate(levelButtonPrefab, row.buttonsParent);
                b.Setup(n, SaveData.GetStars(n), n > unlocked, () => Play(n));
            }
        }
    }

    void Play(int n)
    {
        SaveData.SelectedLevel = n;
        SceneManager.LoadScene("Game");
    }

    // ---------- button functions ----------
    public void ShowTitle()  { Show(titlePanel); }
    public void ShowHow()    { Show(howPanel); }
    public void ShowSelect() { Show(selectPanel); }
    public void Quit()       { Application.Quit(); }

    void Show(GameObject panel)
    {
        titlePanel.SetActive(panel == titlePanel);
        howPanel.SetActive(panel == howPanel);
        selectPanel.SetActive(panel == selectPanel);
    }
}
