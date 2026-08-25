using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerAudio : MonoBehaviour
{
    private AudioSource audioSource;

    [Header("Player Hurt")]
    public AudioClip[] playerHurt;

    [Header("Player Death")]
    public AudioClip[] playerDeath;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;
    }

    public void PlayHurt()
    {
        PlayRandom(playerHurt);
    }

    public void PlayDeath()
    {
        PlayRandom(playerDeath);
    }


    private void PlayRandom(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        audioSource.PlayOneShot(clip);
    }
}
