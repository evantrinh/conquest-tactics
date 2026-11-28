using System;
using ContourUI;
using UnityEngine;
using UnityEngine.UIElements;

// Pause, victory and defeat. All three are the same layout: a slanted banner, then stars for a win,
// then a row of buttons where the first one is the main choice.
public class BattleOverlay
{
    public bool IsOpen { get; private set; }
    public bool IsPaused { get; private set; }

    readonly VisualElement host;
    VisualElement root;

    public BattleOverlay(VisualElement host) { this.host = host; }

    public void ShowPause(string levelName, params (string label, Action action)[] buttons)
    {
        Open("overlay--pause", "PAUSED", levelName);
        AddButtons(buttons);
        IsPaused = true;
        Time.timeScale = 0f;
    }

    public void ShowDefeat(string levelName, params (string label, Action action)[] buttons)
    {
        Open("overlay--defeat", "DEFEAT", levelName);
        AddButtons(buttons);
    }

    public void ShowVictory(string levelName, (string label, bool earned)[] score,
        params (string label, Action action)[] buttons)
    {
        Open("overlay--victory", "VICTORY", levelName);

        var row = Element("score");
        foreach (var (label, earned) in score)
        {
            var item = Element("score__item");
            item.EnableInClassList("score__item--earned", earned);
            var star = new Shape(ShapeKind.Star, "star score__star");
            star.EnableInClassList("star--on", earned);
            item.Add(star);
            item.Add(Text(label, "score__label"));
            row.Add(item);
        }
        root.Add(row);
        AddButtons(buttons);
    }

    public void Close()
    {
        if (root != null) root.RemoveFromHierarchy();
        root = null;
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
        root.Add(Element("overlay__dim"));

        var banner = Element("banner");
        banner.Add(Text(title, "font-display banner__title"));
        banner.Add(Text((subtitle ?? "").ToUpperInvariant(), "banner__sub"));
        root.Add(banner);
        host.Add(root);
    }

    void AddButtons((string label, Action action)[] buttons)
    {
        var row = Element("actions");
        for (int i = 0; i < buttons.Length; i++)
        {
            var button = new Shape(ShapeKind.Slant, i == 0 ? "action action--primary" : "action");
            button.Add(Text(buttons[i].label, "font-display action__text"));
            button.AddManipulator(new Clickable(buttons[i].action));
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
