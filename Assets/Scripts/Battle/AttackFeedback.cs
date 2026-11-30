using System.Collections;
using UnityEngine;

// Hit feedback without animation: the target flashes white.
// The floating numbers are drawn by the interface in WorldOverlay.
public class AttackFeedback : MonoBehaviour
{
    public float flashTime = 0.15f;

    void OnEnable() { GameEvents.OnUnitAttacked += OnAttacked; }
    void OnDisable() { GameEvents.OnUnitAttacked -= OnAttacked; }

    void OnAttacked(Unit attacker, Unit target, int damage) => StartCoroutine(Flash(target));

    IEnumerator Flash(Unit target)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor("_BaseColor", Color.white);
        block.SetColor("_Color", Color.white);
        var renderers = target.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers) r.SetPropertyBlock(block);
        yield return new WaitForSeconds(flashTime);
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(null);
    }
}
