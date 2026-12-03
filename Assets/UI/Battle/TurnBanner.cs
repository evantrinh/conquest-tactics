using ContourUI;
using UnityEngine.UIElements;

// A strip that glides across the screen to announce whose turn it is. It never takes clicks.
public class TurnBanner
{
    // Keep these in step with the .turn-banner durations in Battle.uss
    const long DelayMs = 200;    // a short breath after the turn changes
    const long LeaveAtMs = 1600;
    const long LeaveMs = 450;

    readonly VisualElement host;
    VisualElement strip;

    public TurnBanner(VisualElement host) { this.host = host; }

    public void Show(Team team)
    {
        if (strip != null) strip.RemoveFromHierarchy();

        var current = new Shape(ShapeKind.Slant, "turn-banner", 26f) { pickingMode = PickingMode.Ignore };
        current.EnableInClassList("turn-banner--enemy", team != Team.Player);
        var label = new Label(team == Team.Player ? "YOUR TURN" : "ENEMY TURN") { pickingMode = PickingMode.Ignore };
        label.AddToClassList("font-display");
        label.AddToClassList("turn-banner__text");
        current.Add(label);
        host.Add(current);
        strip = current;

        current.Enter("from-sweep", DelayMs);
        label.Enter("from-spread", DelayMs);
        current.schedule.Execute(() => current.AddToClassList("turn-banner--leaving")).StartingIn(LeaveAtMs);
        current.schedule.Execute(current.RemoveFromHierarchy).StartingIn(LeaveAtMs + LeaveMs);
    }
}
