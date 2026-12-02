using UnityEngine;

public class Unit : MonoBehaviour
{
    public UnitData data;
    public Team team;
    public Vector2Int gridPos;
    public int currentHP;

    void Start()
    {
        if (data != null) currentHP = UnitStats.MaxHP(this);  // Now copies HP plus multiplication from UnitStats.cs
    }
}