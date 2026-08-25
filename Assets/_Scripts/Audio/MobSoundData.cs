using UnityEngine;

[CreateAssetMenu(fileName = "MobSoundData", menuName = "Audio/MobSoundData")]
public class MobSoundData : ScriptableObject
{
    [Header("Idle")]
    public AudioClip[] idleSounds;

    [Header("Attack")]
    public AudioClip[] attackSounds;

    [Header("Hurt")]
    public AudioClip[] hurtSounds;

    [Header("Death")]
    public AudioClip[] deathSounds;

    [Header("Settings")]
    [Range(0f, 1f)]
    public float volume = 1f;
}
