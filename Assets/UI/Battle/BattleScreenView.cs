using System;
using System.Collections.Generic;
using ContourUI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// The battle screen: top bar, roster, End turn, and the flow around a level: pause, restart, finishing and
// moving on. BattleInput asks BlocksPoint so that clicks on the interface do not also click the board.
[RequireComponent(typeof(UIDocument))]
public class BattleScreenView : MonoBehaviour
{
    public static BattleScreenView Instance { get; private set; }

    public string menuSceneName = "Menu";
    [Tooltip("Seconds between the last blow and the result screen.")]
    public float resultDelay = 1.2f;

    public bool IsOverlayOpen => (overlay != null && overlay.IsOpen) || IsIntroOpen;
    public bool IsIntroOpen => intro != null && intro.IsOpen;
    public bool IsPaused => overlay != null && overlay.IsPaused;

    VisualElement root, roster, stripe, endTurnButton;
    Label levelLabel, turnLabel, turnOwner, apValue;
    Pips apPips;
    BattleOverlay overlay;
    WorldOverlay world;
    Camera cam;
    TurnBanner banner;
    IntroBox intro;
    bool opened;   // the intro has been shown or passed over
    bool lostAlly;
    int shownPoints = -1;
    readonly Dictionary<Unit, UnitChip> chips = new Dictionary<Unit, UnitChip>();
    readonly List<Unit> gone = new List<Unit>();

    void Awake() { Instance = this; }

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        roster = root.Q<VisualElement>("roster");
        stripe = root.Q<VisualElement>("stripe");
        levelLabel = root.Q<Label>("levelLabel");
        turnLabel = root.Q<Label>("turnLabel");
        turnOwner = root.Q<Label>("turnOwner");
        apValue = root.Q<Label>("apValue");
        apPips = root.Q<Pips>("apPips");
        endTurnButton = root.Q<VisualElement>("endTurnButton");

        endTurnButton.AddManipulator(new Clickable(OnEndTurn));
        root.Q<VisualElement>("menuButton").AddManipulator(new Clickable(Pause));

        overlay = new BattleOverlay(root.Q<VisualElement>("overlayHost"));
        world = new WorldOverlay(root.Q<VisualElement>("worldLayer"));
        banner = new TurnBanner(root.Q<VisualElement>("turnBannerHost"));
        intro = new IntroBox(root.Q<VisualElement>("introHost"));

        // The interface slides in from the edges as the level opens
        root.Q<VisualElement>("levelPlate").Enter("from-left", 100);
        stripe.Enter("from-left", 180);
        root.Q<VisualElement>(className: "ap").Enter("from-above", 140);
        root.Q<VisualElement>("menuButton").Enter("from-right", 180);
        endTurnButton.Enter("from-right", 260);

        GameEvents.OnUnitSpawned += OnSpawned;
        GameEvents.OnUnitKilled += OnKilled;
        GameEvents.OnLevelEnded += OnLevelEnded;
        GameEvents.OnTurnChanged += OnTurnChanged;
    }

    void OnDisable()
    {
        GameEvents.OnUnitSpawned -= OnSpawned;
        GameEvents.OnUnitKilled -= OnKilled;
        GameEvents.OnLevelEnded -= OnLevelEnded;
        GameEvents.OnTurnChanged -= OnTurnChanged;
        if (world != null) world.Dispose();
        if (overlay != null) overlay.Close();
        Time.timeScale = 1f;
    }

    // True when the pointer is over a part of the interface that takes clicks
    public bool BlocksPoint(Vector2 mouse)
    {
        var panel = root == null ? null : root.panel;
        if (panel == null) return false;
        var point = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(mouse.x, Screen.height - mouse.y));
        return panel.Pick(point) != null;
    }

    public void Pause()
    {
        var battle = BattleManager.Instance;
        if (IsOverlayOpen || (battle != null && battle.LevelOver)) return;
        overlay.ShowPause(LevelName(),
            ("RESUME", Resume), ("RESTART", Restart), ("LEVEL SELECT", LevelSelect), ("MAIN MENU", MainMenu));
    }

    public void Resume()
    {
        if (IsPaused) overlay.Close();
    }

    void OnSpawned(Unit unit)
    {
        if (unit.team != Team.Player || chips.ContainsKey(unit)) return;

        var chip = new UnitChip();
        chip.RegisterCallback<ClickEvent>(_ => BattleInput.Instance.Choose(unit));
        roster.Add(chip);
        chip.Enter("from-below", 200 + chips.Count * 60);
        chips[unit] = chip;
    }

    void OnKilled(Unit unit)
    {
        if (unit.team == Team.Player) lostAlly = true;
    }

    // The first turn is announced by OpenLevel, after the intro
    void OnTurnChanged(Team team)
    {
        if (opened && !IsIntroOpen) banner.Show(team);
    }

    public void SkipIntro()
    {
        if (IsIntroOpen) intro.Close();
    }

    void OpenLevel(BattleManager battle)
    {
        opened = true;
        var level = CurrentLevel();
        bool play = !GameSession.skipIntro && level != null && level.intro != null && level.intro.Length > 0;
        GameSession.skipIntro = false;

        if (play) intro.Show(level.intro, () => banner.Show(battle.CurrentTeam));
        else banner.Show(battle.CurrentTeam);
    }

    void OnLevelEnded(bool playerWon)
    {
        var level = CurrentLevel();
        int turns = BattleManager.Instance.TurnNumber;
        if (playerWon) LevelScore.Record(level, LevelScore.Stars(true, lostAlly, turns));

        // Wait for the last unit to fall before covering the board
        root.schedule.Execute(() => ShowResult(playerWon, turns)).StartingIn((long)(resultDelay * 1000));
    }

    void ShowResult(bool playerWon, int turns)
    {
        if (!playerWon)
        {
            overlay.ShowDefeat(LevelName(), ("RETRY", Restart), ("LEVEL SELECT", LevelSelect));
            return;
        }

        var score = new[]
        {
            ("VICTORY", true),
            ("NO ALLY LOST", !lostAlly),
            ("WITHIN " + LevelScore.ParTurns + " TURNS", turns <= LevelScore.ParTurns)
        };

        var buttons = new List<(string, Action)>();
        var next = NextLevel();
        if (next != null) buttons.Add(("NEXT LEVEL", () => Load(next)));
        buttons.Add(("RETRY", Restart));
        buttons.Add(("LEVEL SELECT", LevelSelect));
        overlay.ShowVictory(LevelName(), turns, score, buttons.ToArray());
    }

    static LevelData CurrentLevel() => GridManager.Instance == null ? null : GridManager.Instance.level;

    static string LevelName()
    {
        var level = CurrentLevel();
        if (level == null) return "";
        return string.IsNullOrEmpty(level.levelName) ? level.name : level.levelName;
    }

    // The level after this one in the chosen campaign, or null
    static LevelData NextLevel()
    {
        var campaign = GameSession.selectedCampaign;
        if (campaign == null || campaign.levels == null) return null;
        int at = Array.IndexOf(campaign.levels, CurrentLevel());
        return at >= 0 && at + 1 < campaign.levels.Length ? campaign.levels[at + 1] : null;
    }

    void Restart()
    {
        GameSession.skipIntro = true;
        Load(CurrentLevel());
    }

    void Load(LevelData level)
    {
        Time.timeScale = 1f;
        GameSession.selectedLevel = level;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void LevelSelect()
    {
        GameSession.openLevelSelect = true;
        LeaveToMenu();
    }

    void MainMenu()
    {
        GameSession.openLevelSelect = false;
        LeaveToMenu();
    }

    void LeaveToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    void OnEndTurn()
    {
        var battle = BattleManager.Instance;
        if (battle != null && battle.CurrentTeam == Team.Player) battle.EndTurn();
    }

    void Update()
    {
        var battle = BattleManager.Instance;
        if (battle == null) return;
        var input = BattleInput.Instance;
        // Waits for the first frame, when the level is sure to be built
        if (!opened) OpenLevel(battle);

        bool playerSide = battle.CurrentTeam == Team.Player;
        levelLabel.text = LevelName();
        turnLabel.text = "Turn " + battle.TurnNumber;
        turnOwner.text = playerSide ? "Your turn" : "Enemy turn";
        turnOwner.EnableInClassList("level-plate__owner--enemy", !playerSide);
        stripe.EnableInClassList("level-plate__stripe--enemy", !playerSide);
        apValue.text = battle.Points.Remaining + " / " + battle.Points.Max;
        apPips.SetPips(battle.Points.Remaining, battle.Points.Max);
        if (shownPoints >= 0 && shownPoints != battle.Points.Remaining) apValue.Bump();
        shownPoints = battle.Points.Remaining;
        endTurnButton.SetEnabled(playerSide && !battle.LevelOver && !input.IsMoving);

        gone.Clear();
        foreach (var pair in chips)
        {
            var unit = pair.Key;
            if (unit == null || unit.currentHP <= 0) { gone.Add(unit); continue; }

            pair.Value.Show(unit.data, unit.currentHP, UnitStats.MaxHP(unit), battle.CanSelect(unit));
            pair.Value.SetSelected(input.Selected == unit);
        }
        foreach (var unit in gone)
        {
            chips[unit].RemoveFromHierarchy();
            chips.Remove(unit);
        }
    }

    // After the camera has moved, so the bars do not trail behind their units
    void LateUpdate()
    {
        if (BattleManager.Instance == null) return;
        if (cam == null) cam = Camera.main;
        if (world != null) world.Tick(cam, Time.deltaTime);
    }
}
