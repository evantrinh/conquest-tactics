using ContourUI;
using UnityEngine;
using UnityEngine.UIElements;

// Fills the unit card from the selected unit. Selection events show and hide it,
// then it reads the battle state every frame so the numbers stay current.
[RequireComponent(typeof(UIDocument))]
public class UnitCardView : MonoBehaviour
{
    VisualElement card, skillBlock, apTag, portraitImage;
    Label portrait, nameLabel, subtitle, hpValue, hpMax, attackStat, moveStat, rangeStat;
    Label skillName, skillSp, skillAp, skillDescription;
    HpBar hpBar;
    SkillRing spRing;
    Unit shown;

    void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        card = root.Q<VisualElement>("unitCard");
        skillBlock = root.Q<VisualElement>("skillBlock");
        apTag = root.Q<VisualElement>("apTag");
        portrait = root.Q<Label>("portrait");
        portraitImage = root.Q<VisualElement>("portraitImage");
        nameLabel = root.Q<Label>("unitName");
        subtitle = root.Q<Label>("unitSubtitle");
        hpValue = root.Q<Label>("hpValue");
        hpMax = root.Q<Label>("hpMax");
        attackStat = root.Q<Label>("attackStat");
        moveStat = root.Q<Label>("moveStat");
        rangeStat = root.Q<Label>("rangeStat");
        skillName = root.Q<Label>("skillName");
        skillSp = root.Q<Label>("skillSp");
        skillAp = root.Q<Label>("skillAp");
        skillDescription = root.Q<Label>("skillDescription");
        hpBar = root.Q<HpBar>("hpBar");
        spRing = root.Q<SkillRing>("spRing");

        GameEvents.OnUnitSelected += Show;
        GameEvents.OnSelectionCleared += Hide;
    }

    void OnDisable()
    {
        GameEvents.OnUnitSelected -= Show;
        GameEvents.OnSelectionCleared -= Hide;
    }

    void Show(Unit unit)
    {
        if (shown != unit) card.Enter("from-left");
        shown = unit;
        card.AddToClassList("unit-card--shown");
        Refresh();
    }

    void Hide()
    {
        shown = null;
        card.RemoveFromClassList("unit-card--shown");
    }

    void Update()
    {
        if (shown != null) Refresh();
    }

    void Refresh()
    {
        var unit = shown;
        var battle = BattleManager.Instance;
        bool ours = unit.team == Team.Player;
        var skill = UnitStats.Skill(unit);

        card.EnableInClassList("unit-card--enemy", !ours);
        hpBar.EnableInClassList("hp-bar--enemy", !ours);

        string unitName = unit.data.displayName;
        Portrait.Show(portraitImage, portrait, unit.data);
        nameLabel.text = unitName;
        subtitle.text = ours ? "PLAYER / " + Status(battle, unit) : "ENEMY";

        int max = UnitStats.MaxHP(unit);
        hpValue.text = Mathf.Max(0, unit.currentHP).ToString();
        hpMax.text = "/ " + max;
        hpBar.SetHp(unit.currentHP, max);
        spRing.SetPoints(battle.SkillPoints.Get(unit), battle.SkillPoints.Cap);

        attackStat.text = UnitStats.Attack(unit).ToString();
        moveStat.text = UnitStats.MoveRange(unit).ToString();
        rangeStat.text = UnitStats.AttackRange(unit).ToString();

        skillBlock.EnableInClassList("hidden", skill == null);
        if (skill == null) return;

        skillName.text = skill.displayName;
        skillSp.text = skill.spCost + " SP";
        apTag.EnableInClassList("hidden", !ours || skill.actionCost == 0);
        skillAp.text = skill.actionCost + " AP";
        skillDescription.text = skill.description;
    }

    static string Status(BattleManager battle, Unit unit)
    {
        if (!battle.CanSelect(unit)) return "DONE";
        if (!battle.CanMove(unit)) return "MOVED";
        if (battle.HasActed(unit)) return "ACTED";
        return "READY";
    }
}
