using System;
using ContourUI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// The menu pages, built from the GameCatalog at runtime. Editing a CampaignData or LevelData asset
// changes the menu. Levels show their best stars. Choosing a level fills in GameSession and loads the battle scene.
[RequireComponent(typeof(UIDocument))]
public class MenuView : MonoBehaviour
{
    public GameCatalog catalog;
    public string gameTitle = "Contour Tactics";
    public string battleSceneName = "Battle";
    [Tooltip("Draws the level behind the menu. Without it the right side stays a plain panel.")]
    public TileSet tileSet;
    [Tooltip("Shown while no level is under the cursor.")]
    public LevelData skyLevel;

    static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

    VisualElement homePage, campaignPage, levelPage, homeList, campaignList, levelList, feature, featureStars;
    Label levelHeading, featureNumber, featureName, featureText;
    CampaignData chosen;
    LevelData featured;   // the level the right-hand panel shows
    MenuPreview preview;
    VisualElement menuRoot, stripe;

    // The hook for unlock progress later. Everything is open for now.
    bool IsUnlocked(CampaignData campaign, int levelIndex) => true;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.Q<Label>("title").text = gameTitle.ToUpperInvariant().Replace(' ', '\n');
        homePage = root.Q<VisualElement>("homePage");
        campaignPage = root.Q<VisualElement>("campaignPage");
        levelPage = root.Q<VisualElement>("levelPage");
        homeList = root.Q<VisualElement>("homeList");
        campaignList = root.Q<VisualElement>("campaignList");
        levelList = root.Q<VisualElement>("levelList");
        levelHeading = root.Q<Label>("levelHeading");
        feature = root.Q<VisualElement>("feature");
        featureStars = root.Q<VisualElement>("featureStars");
        featureNumber = root.Q<Label>("featureNumber");
        featureName = root.Q<Label>("featureName");
        featureText = root.Q<Label>("featureText");

        Time.timeScale = 1f;

        menuRoot = root.Q<VisualElement>("menuRoot");
        stripe = root.Q<VisualElement>(className: "menu-stripe");
        if (tileSet != null && tileSet.fallbackPrefab != null && skyLevel != null)
        {
            preview = new MenuPreview(tileSet);
            root.Q<VisualElement>("backdrop").AddToClassList("menu-backdrop--clear");
        }

        // The backdrop slides in once, when the menu opens
        root.Q<VisualElement>(className: "menu-stripe").Enter("from-offscreen", 60);
        root.Q<VisualElement>(className: "menu-side").Enter("from-offscreen");
        root.Q<Label>("title").Enter("from-left", 180);

        homeList.Clear();
        homeList.Add(Item(null, "PLAY", ShowCampaigns));
        homeList.Add(Item(null, "QUIT", Quit));

        // Coming back from a battle to pick another level
        if (GameSession.openLevelSelect && GameSession.selectedCampaign != null) ShowLevels(GameSession.selectedCampaign);
        else if (GameSession.openLevelSelect) ShowCampaigns();
        else ShowHome();
        GameSession.openLevelSelect = false;
    }

    void Update()
    {
        if (preview == null) return;
        float width = menuRoot.layout.width;
        if (width > 0f) preview.Frame(stripe.layout.width / width);
    }

    void Show(VisualElement page)
    {
        preview?.Show(skyLevel);
        homePage.EnableInClassList("hidden", page != homePage);
        campaignPage.EnableInClassList("hidden", page != campaignPage);
        levelPage.EnableInClassList("hidden", page != levelPage);
        feature.EnableInClassList("hidden", page != levelPage);
    }

    void ShowHome()
    {
        Show(homePage);
        Reveal(homeList, 260);
    }

    // The entries of a page slide in one after another
    static void Reveal(VisualElement list, long start = 0)
    {
        int i = 0;
        foreach (var item in list.Children())
            item.Enter("from-left", start + Math.Min(i++, 8) * 55);
    }

    void ShowCampaigns()
    {
        campaignList.Clear();
        if (catalog == null || catalog.campaigns == null || catalog.campaigns.Length == 0)
            campaignList.Add(new Label("The GameCatalog is empty or not assigned."));
        else
            for (int i = 0; i < catalog.campaigns.Length; i++)
            {
                var campaign = catalog.campaigns[i];
                if (campaign == null) continue;
                campaignList.Add(Item(Numeral(i), CampaignName(campaign), () => ShowLevels(campaign)));
            }
        campaignList.Add(Back(ShowHome));
        Show(campaignPage);
        Reveal(campaignList);
    }

    void ShowLevels(CampaignData campaign)
    {
        chosen = campaign;
        levelHeading.text = CampaignName(campaign).ToUpperInvariant();
        levelList.Clear();
        Show(levelPage);
        feature.AddToClassList("hidden");
        featured = null;
        if (campaign.levels == null || campaign.levels.Length == 0)
            levelList.Add(new Label("This campaign has no levels yet."));
        else
            for (int i = 0; i < campaign.levels.Length; i++)
            {
                var level = campaign.levels[i];
                if (level == null) continue;

                int index = i;
                var item = Item(Numeral(i), LevelName(level), () => StartLevel(level));
                var stars = new VisualElement();
                stars.AddToClassList("menu-item__stars");
                AddStars(stars, LevelScore.Best(level));
                item.Add(stars);
                item.RegisterCallback<PointerEnterEvent>(_ => Feature(index, level));
                item.SetEnabled(IsUnlocked(campaign, i));
                levelList.Add(item);
            }
        levelList.Add(Back(ShowCampaigns));
        Reveal(levelList);
    }

    // The large panel on the right for the level under the cursor
    void Feature(int index, LevelData level)
    {
        int best = LevelScore.Best(level);
        featureNumber.text = Numeral(index);
        featureName.text = LevelName(level);
        featureText.text = best == 0 ? "Not cleared yet." : best == LevelScore.MaxStars
            ? "Cleared with every star." : "Best score " + best + " of " + LevelScore.MaxStars + ".";
        featureStars.Clear();
        AddStars(featureStars, best);
        feature.RemoveFromClassList("hidden");

        // Only a different level replays the entrance, not hovering the same one again
        if (level != featured) feature.Enter("from-right");
        featured = level;
        preview?.Show(level);
    }

    static void AddStars(VisualElement row, int earned)
    {
        for (int i = 0; i < LevelScore.MaxStars; i++)
        {
            var star = new Shape(ShapeKind.Star, "star");
            star.EnableInClassList("star--on", i < earned);
            star.pickingMode = PickingMode.Ignore;
            row.Add(star);
        }
    }

    static Shape Item(string number, string name, Action onClick)
    {
        var item = new Shape(ShapeKind.CutRight, "menu-item");
        if (number != null)
        {
            var numeral = new Label(number) { pickingMode = PickingMode.Ignore };
            numeral.AddToClassList("font-display");
            numeral.AddToClassList("menu-item__number");
            item.Add(numeral);
        }
        var label = new Label(name) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("font-display");
        label.AddToClassList("menu-item__name");
        item.Add(label);
        item.AddManipulator(new Clickable(onClick));
        return item;
    }

    static Shape Back(Action onClick)
    {
        var item = Item(null, "BACK", onClick);
        item.AddToClassList("menu-item--back");
        return item;
    }

    static string Numeral(int index) => index < Numerals.Length ? Numerals[index] : (index + 1).ToString();
    static string CampaignName(CampaignData c) => string.IsNullOrEmpty(c.campaignName) ? c.name : c.campaignName;
    static string LevelName(LevelData l) => string.IsNullOrEmpty(l.levelName) ? l.name : l.levelName;

    void StartLevel(LevelData level)
    {
        GameSession.selectedCampaign = chosen;
        GameSession.selectedLevel = level;
        SceneManager.LoadScene(battleSceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
