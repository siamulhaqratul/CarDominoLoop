using UnityEngine;

public class RTAudioManager : RTObject
{
    public AudioClip backgroundClip;
    public AudioClip successClip, failClip;

    AudioSource soundSource;
    AudioSource musicSource;

    [SerializeField] float overlappingDelay = 0.05f;
    float lastSoundEffectTime;

    public override void Awake()
    {
        base.Awake();

        soundSource = gameObject.AddComponent<AudioSource>();
        soundSource.loop = false;
        soundSource.playOnAwake = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;

    }

    public override void Start()
    {
        base.Start();

        if (backgroundClip != null) PlayThisMusicEffect(backgroundClip);
    }

    public void PlayThisSoundEffect(AudioClip audioClip, bool playInstantly = false)
    {
        if (!gameplayData.GameSettingData.isSoundEffectOn) return;

        if ((Time.time - lastSoundEffectTime) < overlappingDelay && !playInstantly) return;

        lastSoundEffectTime = Time.time;
        soundSource.PlayOneShot(audioClip);
    }

    public void PlayThisMusicEffect(AudioClip audioClip)
    {
        if (!gameplayData.GameSettingData.isBackgroundMusicOn) return;
        //if (musicSource.isPlaying) return;

        musicSource.clip = audioClip;
        musicSource.Play();
    }

    public void OnChangeSoundSettings(bool isSoundOn)
    {
        if (!isSoundOn)
            soundSource.Stop();
    }
    public void OnChangeMusicSettings(bool isMusicOn)
    {
        if (isMusicOn && musicSource != null && musicSource.clip != null)
            musicSource.Play();

        if (!isMusicOn)
            musicSource.Stop();
    }

    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        if (success)
            PlayThisSoundEffect(successClip, true);
        else
            PlayThisSoundEffect(failClip, true);
    }
}
