using ContourUI;
using UnityEngine;
using UnityEngine.UIElements;

// Diamond buttons that fan out beside the selected player unit: its skill and wait.
[RequireComponent(typeof(UIDocument))]
public class ActionFanView : MonoBehaviour
{
    VisualElement fan, skillButton, waitButton;
    Label skillText, skillCost;
    Camera cam;
    Unit fanned;   // the unit the fan is open on

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        fan = root.Q<VisualElement>("fan");
        skillButton = root.Q<VisualElement>("skillButton");
        waitButton = root.Q<VisualElement>("waitButton");
        skillText = root.Q<Label>("skillText");
        skillCost = root.Q<Label>("skillCost");

        skillButton.AddManipulator(new Clickable(OnSkill));
        waitButton.AddManipulator(new Clickable(OnWait));
    }

    void Update()
    {
        var battle = BattleManager.Instance;
        var input = BattleInput.Instance;
        var unit = input == null ? null : input.Selected;

        bool show = unit != null && unit.team == Team.Player && battle.CurrentTeam == Team.Player &&
                    !battle.LevelOver && (input.IsSelecting || input.IsTargeting);
        fan.EnableInClassList("hidden", !show);
        if (!show) { fanned = null; return; }
        if (fanned != unit)
        {
            fanned = unit;
            skillButton.Enter("from-pop");
            waitButton.Enter("from-pop", 50);
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        var at = RuntimePanelUtils.CameraTransformWorldToPanel(fan.panel, unit.transform.position + Vector3.up * 0.8f, cam);
        fan.style.left = at.x;
        fan.style.top = at.y;

        var skill = UnitStats.Skill(unit);
        skillButton.EnableInClassList("hidden", skill == null);
        if (skill != null)
        {
            skillText.text = skill.displayName;
            skillCost.text = skill.actionCost + " AP";
            skillButton.SetEnabled(input.IsSelecting && battle.CanCast(unit, skill));
        }
        waitButton.SetEnabled(input.IsSelecting);
    }

    void OnSkill() => BattleInput.Instance.BeginTargeting();
    void OnWait() => BattleInput.Instance.WaitSelected();
}
