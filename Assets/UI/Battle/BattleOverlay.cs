using System;
using System.Collections.Generic;
using ContourUI;
using UnityEngine;
using UnityEngine.UIElements;

// Pause, victory and defeat. All three are the same layout: a slanted banner, then stars for a win,
// then a row of buttons where the first one is the main choice. The parts arrive one after another,
// and a click anywhere skips to the finished screen.
public class BattleOverlay
{
    public bool IsOpen { get; private set; }
    public bool IsPaused { get; private set; }

    readonly VisualElement host;
    VisualElement root;
    readonly List<Action> steps = new List<Action>();   // the animation steps of the open screen

    public BattleOverlay(VisualElement host) { this.host = host; }

    public void ShowPause(string levelName, params (string label, Action action)[] buttons)
    {
        Open("overlay--pause", "PAUSED", levelName);
        AddButtons(buttons, 120);
        IsPaused = true;
        Time.timeScale = 0f;
    }

    public void ShowDefeat(string levelName, params (string label, Action action)[] buttons)
    {
        Open("overlay--defeat", "DEFEAT", levelName);
        AddButtons(buttons, 550);
    }

    public void ShowVictory(string levelName, int turns, (string label, bool earned)[] score,
        params (string label, Action action)[] buttons)
    {
        Open("overlay--victory", "VICTORY", levelName);

        var row = Element("score");
        long at = 450;   // when the next earned star lands
        foreach (var (label, earned) in score)
        {
            var item = Element("score__item");
            item.EnableInClassList("score__item--earned", earned);
            var slot = Element("score__slot");
            slot.Add(new Shape(ShapeKind.Star, "star score__star"));
            if (earned)
            {
                var star = new Shape(ShapeKind.Star, "star star--on score__star score__star--fill");
                slot.Add(star);
                Enter(star, "from-stamp", at);
                at += 300;
            }
            item.Add(slot);
            item.Add(Text(label, "score__label"));
            Enter(item, "from-fade", 300);
            row.Add(item);
        }
        root.Add(row);
        AddTurnCount(turns, 450);
        AddButtons(buttons, at);
    }

    // "Cleared in N turns", counting up from zero
    void AddTurnCount(int turns, long start)
    {
        var label = Text(TurnText(0), "score__turns");
        root.Add(label);
        Enter(label, "from-fade", start);
        long each = Math.Min(80, 600 / Math.Max(1, turns));
        for (int i = 1; i <= turns; i++)
        {
            int shown = i;
            After(start + i * each, () => label.text = TurnText(shown));
        }
    }

    static string TurnText(int turns) => "CLEARED IN " + turns + (turns == 1 ? " TURN" : " TURNS");

    public void Close()
    {
        if (root != null) root.RemoveFromHierarchy();
        root = null;
        steps.Clear();
        if (IsPaused) Time.timeScale = 1f;
        IsPaused = false;
        IsOpen = false;
    }

    void Open(string kind, string title, string subtitle)
    {
        Close();
        IsOpen = true;

        root = Element("overlay");
        root.AddToClassList(kind);
        root.RegisterCallback<PointerDownEvent>(_ => Skip(), TrickleDown.TrickleDown);

        var dim = Element("overlay__dim");
        root.Add(dim);

        var banner = Element("banner");
        var titleLabel = Text(title, "font-display banner__title");
        var subLabel = Text((subtitle ?? "").ToUpperInvariant(), "banner__sub");
        banner.Add(titleLabel);
        banner.Add(subLabel);
        root.Add(banner);
        host.Add(root);

        Enter(dim, "from-fade", 0);
        Enter(banner, "from-diagonal", 40);
        Enter(titleLabel, "from-spread", 160);
        Enter(subLabel, "from-fade", 260);
    }

    void Enter(VisualElement element, string from, long delayMs)
    {
        element.Prepare(from);
        After(30 + delayMs, () => element.RemoveFromClassList(from));
    }

    // Runs the step once, at its time or earlier if the player skips
    void After(long delayMs, Action step)
    {
        bool done = false;
        Action once = () =>
        {
            if (done) return;
            done = true;
            step();
        };
        steps.Add(once);
        root.schedule.Execute(once).StartingIn(delayMs);
    }

    void Skip()
    {
        foreach (var step in steps) step();
        steps.Clear();
    }

    void AddButtons((string label, Action action)[] buttons, long start)
    {
        var row = Element("actions");
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = new Shape(ShapeKind.Slant, i == 0 ? "action action--primary" : "action");
            button.Add(Text(buttons[i].label, "font-display action__text"));
            button.AddManipulator(new Clickable(buttons[i].action));
            Enter(button, "from-below", start + i * 70);
            row.Add(button);
        }
        root.Add(row);
    }

    static VisualElement Element(string className)
    {
        var element = new VisualElement();
        element.AddToClassList(className);
        return element;
    }

    static Label Text(string text, string classNames)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        foreach (var name in classNames.Split(' ')) label.AddToClassList(name);
        return label;
    }
}
