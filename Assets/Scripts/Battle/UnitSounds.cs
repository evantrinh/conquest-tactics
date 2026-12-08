using UnityEngine;

public class UnitSounds : MonoBehaviour
{
    AudioSource moveSource;     // the MoveAudio child (looping)
    AudioSource attackSource;   // the AttackAudio child
    AudioSource deathSource;    // the DeathAudio child
    AudioSource skillSource;    // the SkillAudio child

    void Awake()
    {
        var move = transform.Find("MoveAudio");
        if (move != null) moveSource = move.GetComponent<AudioSource>();
        var attack = transform.Find("AttackAudio");
        if (attack != null) attackSource = attack.GetComponent<AudioSource>();
        var death = transform.Find("DeathAudio");
        if (death != null) deathSource = death.GetComponent<AudioSource>();
        var skill = transform.Find("SkillAudio");
        if (skill != null) skillSource = skill.GetComponent<AudioSource>();
    }

    public void StartMove()
    {
        if (moveSource != null && !moveSource.isPlaying) moveSource.Play();
    }

    public void StopMove()
    {
        if (moveSource != null) moveSource.Stop();
    }

    public void PlayAttack()
    {
        if (attackSource != null && attackSource.clip != null)
            attackSource.PlayOneShot(attackSource.clip);
    }

    public void PlayDeath()
    {
        if (deathSource != null && deathSource.clip != null)
        {
            deathSource.pitch = Random.Range(0.9f, 1.1f);   // small variation so deaths don't sound identical
            deathSource.PlayOneShot(deathSource.clip);
        }
    }

    public void PlaySkill()
    {
        if (skillSource != null && skillSource.clip != null)
            skillSource.PlayOneShot(skillSource.clip);
    }
}