using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Keeps the list of units, whose turn it is, and what each player unit has used this turn.
// Each unit gets one move and one action. Moves and actions spend the shared action points.
public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    public Team CurrentTeam { get; private set; } = Team.Player;
    public int TurnNumber { get; private set; } = 1;

    [Tooltip("Turn this off once enemy AI ends its own turn by calling EndTurn.")]
    public bool autoSkipEnemyTurn = true;
    public float enemyTurnDelay = 1f;
    public float deathDuration = 1.5f;

    readonly List<Unit> units = new List<Unit>();
    readonly HashSet<Unit> moved = new HashSet<Unit>();
    readonly HashSet<Unit> acted = new HashSet<Unit>();
    readonly HashSet<Unit> waited = new HashSet<Unit>();

    public bool LevelOver { get; private set; }

    public IReadOnlyList<Unit> Units => units;

    public ActionPoints Points { get; private set; }
    public SkillPoints SkillPoints { get; private set; }

    

    void Awake()
    {
        Instance = this;
        Points = GetComponent<ActionPoints>();
        if (Points == null) Points = gameObject.AddComponent<ActionPoints>();
        SkillPoints = GetComponent<SkillPoints>();
        if (SkillPoints == null) SkillPoints = gameObject.AddComponent<SkillPoints>();
    }
    void OnEnable() { GameEvents.OnUnitSpawned += Register; }
    void OnDisable() { GameEvents.OnUnitSpawned -= Register; }
    void Start() { GameEvents.OnTurnChanged?.Invoke(CurrentTeam); }

    void Register(Unit unit)
    {
        if (!units.Contains(unit)) units.Add(unit);
    }

    public Unit GetUnitAt(Vector2Int p)
    {
        foreach (var u in units)
            if (u != null && u.gridPos == p) return u;
        return null;
    }

    public HashSet<Vector2Int> OccupiedTiles(Unit except = null)
    {
        var set = new HashSet<Vector2Int>();
        foreach (var u in units)
            if (u != null && u != except) set.Add(u.gridPos);
        return set;
    }

    public bool HasMoved(Unit unit) => moved.Contains(unit);
    public bool HasActed(Unit unit) => acted.Contains(unit);

    // Only the player team spends action points
    public int MoveCost(Unit unit)
    {
        if (unit.team != Team.Player) return 0;
        return Points.Rules.moveCost;
    }

    public int ActionCost(Unit unit) => unit.team == Team.Player ? Points.Rules.actionCost : 0;

    public bool CanMove(Unit unit) =>
        !LevelOver && !waited.Contains(unit) && !moved.Contains(unit) && !acted.Contains(unit) &&
        (MoveCost(unit) == 0 || Points.CanSpend(MoveCost(unit)));

    public bool CanAct(Unit unit) =>
        !LevelOver && !waited.Contains(unit) && !acted.Contains(unit) &&
        (ActionCost(unit) == 0 || Points.CanSpend(ActionCost(unit)));

    public int SkillActionCost(Unit unit, SkillData skill) => unit.team == Team.Player ? skill.actionCost : 0;

    public bool CanCast(Unit unit, SkillData skill) =>
        skill != null && !LevelOver && !waited.Contains(unit) && !acted.Contains(unit) &&
        SkillPoints.Has(unit, skill.spCost) &&
        (SkillActionCost(unit, skill) == 0 || Points.CanSpend(SkillActionCost(unit, skill)));

    public bool CanSelect(Unit unit) =>
        unit != null && unit.team == CurrentTeam && CurrentTeam == Team.Player &&
        (CanMove(unit) || CanAct(unit) || CanCast(unit, UnitStats.Skill(unit)));

    public void MarkMoved(Unit unit)
    {
        Points.Spend(MoveCost(unit));
        moved.Add(unit);
    }

    public void Wait(Unit unit)
    {
        waited.Add(unit);
        GameEvents.OnUnitWaited?.Invoke(unit);
    }

    public void Attack(Unit attacker, Unit target)
    {
        int damage = Combat.Damage(GridManager.Instance, attacker, target);
        Points.Spend(ActionCost(attacker));
        acted.Add(attacker);
        ApplyDamage(attacker, target, damage);
    }

    void ApplyDamage(Unit attacker, Unit target, int damage)
    {
        GameEvents.OnUnitAttacked?.Invoke(attacker, target, damage);
        target.currentHP -= damage;
        GameEvents.OnUnitDamaged?.Invoke(target);
        if (target.currentHP <= 0) Kill(target, attacker);
    }

    void Heal(Unit target, int amount)
    {
        int healed = Mathf.Min(amount, UnitStats.MaxHP(target) - target.currentHP);
        if (healed <= 0) return;
        target.currentHP += healed;
        GameEvents.OnUnitHealed?.Invoke(target, healed);
    }

    // Pays for the skill and starts its effect. The result lands in ResolveCast.
    public bool BeginCast(Unit caster, SkillData skill, Vector2Int center)
    {
        if (!CanCast(caster, skill)) return false;
        var grid = GridManager.Instance;
        Points.Spend(SkillActionCost(caster, skill));
        SkillPoints.Spend(caster, skill.spCost);
        // Rally leaves the caster free to move and attack, so the extra points can all be used
        if (skill.effect != SkillEffect.GrantAP) acted.Add(caster);
        GameEvents.OnSkillUsed?.Invoke(caster, skill, Skills.AreaTiles(grid, skill, center));
        return true;
    }

    public void ResolveCast(Unit caster, SkillData skill, Vector2Int center)
    {
        var grid = GridManager.Instance;
        if (skill.effect == SkillEffect.GrantAP)
        {
            Points.Grant(skill.amount);
            return;
        }

        foreach (var target in Skills.Affected(grid, this, caster, skill, center))
        {
            int amount = Skills.Amount(grid, caster, caster.gridPos, skill, target);
            if (skill.effect == SkillEffect.Damage) ApplyDamage(caster, target, amount);
            else Heal(target, amount);
        }
    }

    void Kill(Unit unit, Unit killer)
    {
        units.Remove(unit);
        GameEvents.OnUnitKilled?.Invoke(unit);
        GameEvents.OnKillScored?.Invoke(killer, unit);
        foreach (var c in unit.GetComponentsInChildren<Collider>()) c.enabled = false;

        var killedSounds = unit.GetComponentInChildren<UnitSounds>();
        if (killedSounds != null) 
        {
            killedSounds.StopMove(); 
            killedSounds.PlayDeath();
        }
        
        var anim = unit.GetComponentInChildren<Animator>();
        if (anim != null) anim.SetBool("IsDead", true);

        Destroy(unit.gameObject,deathDuration);

        bool playersLeft = false, enemiesLeft = false;
        foreach (var u in units)
        {
            if (u.team == Team.Player) playersLeft = true; else enemiesLeft = true;
        }
        if (playersLeft && enemiesLeft) return;
        LevelOver = true;
        GameEvents.OnLevelEnded?.Invoke(playersLeft);
    }

    // Ends the player turn when no unit has a move or an attack left
    public void EndTurnIfNoOptions()
    {
        if (LevelOver || CurrentTeam != Team.Player) return;
        foreach (var u in units)
            if (u != null && u.team == Team.Player && Combat.HasOptions(GridManager.Instance, this, u)) return;
        EndTurn();
    }

    public void EndTurn()
    {
        if (LevelOver) return;
        moved.Clear();
        acted.Clear();
        waited.Clear();
        Points.Refill();
        if (CurrentTeam == Team.Player) CurrentTeam = Team.Enemy;
        else { CurrentTeam = Team.Player; TurnNumber++; }

        GameEvents.OnTurnChanged?.Invoke(CurrentTeam);

        if (CurrentTeam == Team.Enemy && autoSkipEnemyTurn)
            StartCoroutine(SkipEnemyTurn());
    }

    IEnumerator SkipEnemyTurn()
    {
        yield return new WaitForSeconds(enemyTurnDelay);
        EndTurn();
    }
}
