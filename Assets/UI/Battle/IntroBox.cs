using System;
using ContourUI;
using UnityEngine.UIElements;

// The text box that sets the scene before a level. A click shows the next line, Skip ends it.
public class IntroBox
{
    public bool IsOpen => root != null;

    readonly VisualElement host;
    VisualElement root, body, face, faceFrame, namePlate;
    Label initial, speaker, text;
    IntroLine[] lines;
    Action finished;
    int at;

    public IntroBox(VisualElement host) { this.host = host; }

    public void Show(IntroLine[] introLines, Action onFinished)
    {
        lines = introLines;
        finished = onFinished;
        at = 0;
        Build();
        ShowLine();
        body.Enter("from-below");
    }

    public void Close()
    {
        if (root == null) return;
        root.RemoveFromHierarchy();
        root = null;
        var done = finished;
        finished = null;
        done?.Invoke();
    }

    void Next()
    {
        if (++at >= lines.Length) Close();
        else ShowLine();
    }

    void ShowLine()
    {
        var line = lines[at];
        string name = !string.IsNullOrEmpty(line.speaker) ? line.speaker
            : line.unit != null ? line.unit.displayName : "";

        namePlate.EnableInClassList("hidden", string.IsNullOrEmpty(name));
        speaker.text = name;
        text.text = line.text;
        faceFrame.EnableInClassList("hidden", line.unit == null);
        Portrait.Show(face, initial, line.unit);
        text.Enter("from-fade");
    }

    void Build()
    {
        root = Element("intro");
        root.AddManipulator(new Clickable(Next));

        body = Element("intro__body");

        faceFrame = new Shape(ShapeKind.CutRight, "intro__frame") { pickingMode = PickingMode.Ignore };
        initial = Text("font-display intro__initial");
        face = Element("intro__face");
        faceFrame.Add(initial);
        faceFrame.Add(face);
        body.Add(faceFrame);

        var box = Element("intro__box");
        namePlate = new Shape(ShapeKind.Slant, "intro__nameplate") { pickingMode = PickingMode.Ignore };
        speaker = Text("font-display intro__speaker");
        namePlate.Add(speaker);
        text = Text("intro__text");
        box.Add(namePlate);
        box.Add(text);
        var hint = Text("intro__hint");
        hint.text = "CLICK TO CONTINUE";
        box.Add(hint);
        body.Add(box);
        root.Add(body);

        var skip = new Shape(ShapeKind.CutLeft, "intro__skip");
        var skipText = Text("font-display intro__skip-text");
        skipText.text = "SKIP";
        skip.Add(skipText);
        skip.AddManipulator(new Clickable(Close));
        root.Add(skip);

        host.Add(root);
    }

    static VisualElement Element(string className)
    {
        var element = new VisualElement { pickingMode = className == "intro" ? PickingMode.Position : PickingMode.Ignore };
        element.AddToClassList(className);
        return element;
    }

    static Label Text(string classNames)
    {
        var label = new Label { pickingMode = PickingMode.Ignore };
        foreach (var name in classNames.Split(' ')) label.AddToClassList(name);
        return label;
    }
}
