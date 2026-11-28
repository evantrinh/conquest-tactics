using System.Collections.Generic;
using ContourUI;
using UnityEngine;
using UnityEngine.UIElements;

// The HP bar and skill point ticks over every unit, and the floating damage, heal and action point numbers.
// They are interface elements placed over the world position, so they share the fonts and colours.
public class WorldOverlay
{
    const float NumberTime = 0.9f;
    const float NumberRise = 44f;

    class Overhead
    {
        public VisualElement root;
        public HpBar bar;
        public readonly List<VisualElement> ticks = new List<VisualElement>();
        public float height;
    }

    class Floating
    {
        public Label label;
        public Vector3 world;
        public float delay, age;
    }

    readonly VisualElement layer;
    readonly Dictionary<Unit, Overhead> overheads = new Dictionary<Unit, Overhead>();
    readonly List<Floating> numbers = new List<Floating>();
    readonly List<Unit> gone = new List<Unit>();

    public WorldOverlay(VisualElement layer)
    {
        this.layer = layer;
        GameEvents.OnUnitSpawned += OnSpawned;
        GameEvents.OnUnitAttacked += OnAttacked;
        GameEvents.OnUnitHealed += OnHealed;
        GameEvents.OnSkillUsed += OnSkillUsed;
    }

    public void Dispose()
    {
        GameEvents.OnUnitSpawned -= OnSpawned;
        GameEvents.OnUnitAttacked -= OnAttacked;
        GameEvents.OnUnitHealed -= OnHealed;
        GameEvents.OnSkillUsed -= OnSkillUsed;
    }

    void OnSpawned(Unit unit)
    {
        if (overheads.ContainsKey(unit)) return;

        var item = new Overhead { root = new VisualElement(), bar = new HpBar(), height = HeadHeight(unit) };
        item.root.AddToClassList("overhead");
        item.root.pickingMode = PickingMode.Ignore;
        item.bar.EnableInClassList("hp-bar--enemy", unit.team == Team.Enemy);
        item.root.Add(item.bar);

        var row = new VisualElement();
        row.AddToClassList("overhead__sp");
        for (int i = 0; i < BattleManager.Instance.SkillPoints.Cap; i++)
        {
            var tick = new Shape(ShapeKind.Slant, "overhead__tick", 2f);
            item.ticks.Add(tick);
            row.Add(tick);
        }
        item.root.Add(row);

        item.root.Query().ForEach(e => e.pickingMode = PickingMode.Ignore);
        layer.Add(item.root);
        overheads[unit] = item;
    }

    // How far above its feet the top of a unit's model is
    static float HeadHeight(Unit unit)
    {
        var renderers = unit.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 1.2f;
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        return Mathf.Clamp(bounds.max.y - unit.transform.position.y, 0.8f, 2.4f);
    }

    void OnAttacked(Unit attacker, Unit target, int damage) => Add(target, damage.ToString(), null, 0f);
    void OnHealed(Unit unit, int amount) => Add(unit, "+" + amount, "float-number--heal", 0f);

    void OnSkillUsed(Unit caster, SkillData skill, List<Vector2Int> tiles)
    {
        if (skill.effect == SkillEffect.GrantAP) Add(caster, "+" + skill.amount + " AP", "float-number--ap", SkillCast.Windup);
    }

    void Add(Unit unit, string text, string modifier, float delay)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("float-number");
        label.AddToClassList("font-display");
        if (modifier != null) label.AddToClassList(modifier);
        label.style.display = DisplayStyle.None;
        layer.Add(label);

        var head = overheads.TryGetValue(unit, out var item) ? item.height : 1.2f;
        numbers.Add(new Floating { label = label, world = unit.transform.position + Vector3.up * head, delay = delay });
    }

    public void Tick(Camera cam, float deltaTime)
    {
        if (cam == null || layer.panel == null) return;
        var battle = BattleManager.Instance;

        gone.Clear();
        foreach (var pair in overheads)
        {
            var unit = pair.Key;
            var item = pair.Value;
            if (unit == null || unit.currentHP <= 0) { gone.Add(unit); continue; }

            var at = Project(cam, unit.transform.position + Vector3.up * item.height);
            item.root.style.left = at.x;
            item.root.style.top = at.y;
            item.bar.SetHp(unit.currentHP, UnitStats.MaxHP(unit));

            int sp = battle.SkillPoints.Get(unit);
            for (int i = 0; i < item.ticks.Count; i++)
                item.ticks[i].EnableInClassList("overhead__tick--on", i < sp);
        }
        foreach (var unit in gone)
        {
            overheads[unit].root.RemoveFromHierarchy();
            overheads.Remove(unit);
        }

        for (int i = numbers.Count - 1; i >= 0; i--)
        {
            var number = numbers[i];
            if (number.delay > 0f) { number.delay -= deltaTime; continue; }

            number.age += deltaTime;
            if (number.age >= NumberTime)
            {
                number.label.RemoveFromHierarchy();
                numbers.RemoveAt(i);
                continue;
            }

            var at = Project(cam, number.world);
            float t = number.age / NumberTime;
            number.label.style.display = DisplayStyle.Flex;
            number.label.style.left = at.x;
            number.label.style.top = at.y - 8f - NumberRise * t;
            number.label.style.opacity = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
        }
    }

    Vector2 Project(Camera cam, Vector3 world) =>
        RuntimePanelUtils.CameraTransformWorldToPanel(layer.panel, world, cam);
}
