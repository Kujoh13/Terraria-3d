using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MobAudio : MonoBehaviour
{
    [SerializeField] private MobSoundData soundData;
    [SerializeField] private Vector2 idleSoundInterval = new Vector2(5f, 15f);
    private AudioSource audioSource;
    private float idleTimer;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;
    }

    private void Start()
    {
        ResetIdleTimer();
    }

    private void Update()
    {
        idleTimer -= Time.deltaTime;
        if (idleTimer <= 0f)
        {
            PlayIdle();
            ResetIdleTimer();
        }
    }

    public void PlayIdle()
    {
        PlayRandom(soundData.idleSounds);
    }

    public void PlayAttack()
    {
        PlayRandom(soundData.attackSounds);
    }

    public void PlayHurt()
    {
        PlayRandom(soundData.hurtSounds);
    }

    public void PlayDeath()
    {
        SoundManager.Instance.PlayRandomAtPosition(soundData.deathSounds, transform.position);
    }


    private void PlayRandom(AudioClip[] clips)
    {
        if (soundData == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];

        audioSource.PlayOneShot(clip, soundData.volume);
    }

    private void ResetIdleTimer()
    {
        idleTimer = Random.Range(idleSoundInterval.x, idleSoundInterval.y);
    }
}