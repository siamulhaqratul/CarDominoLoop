using System.Collections.Generic;

using UnityEngine;

public class RTUIFireworkParticle : RTObject
{
    ParticleSystem _particleSystem;
    ParticleSystem _psFlash;

    [SerializeField] List<AudioClip> _audioClips;
    [SerializeField] float audioDelay = 0.05f;

    public override void OnEnable()
    {
        base.OnEnable();

        if (_particleSystem == null) _particleSystem = GetComponent<ParticleSystem>();
        if (_psFlash == null) _psFlash = transform.GetChild(0).GetComponent<ParticleSystem>();
    }

    public void Play(Color _color)
    {
        _particleSystem.startColor = _color;
        //SetColorOverLifeTime(_psFlash, _color);
        _psFlash.startColor = _color;

        _particleSystem.Play();
        this.DelayCall(audioDelay, () =>
        {
            audioManager.PlayThisSoundEffect(_audioClips[Random.Range(0, _audioClips.Count)], true);
        });
    }

    void SetColorOverLifeTime(ParticleSystem ps, Color _color)
    {
        // Access and enable the Color over Lifetime module
        var col = ps.colorOverLifetime;
        col.enabled = true;

        // Initialize a new Gradient object
        Gradient grad = new Gradient();

        // Populate the color keys (Color, Time from 0.0f to 1.0f)
        GradientColorKey[] colorKeys = new GradientColorKey[2];
        colorKeys[0] = new GradientColorKey(_color, 0.0f); // Starts Blue
        colorKeys[1] = new GradientColorKey(_color, 1.0f);  // Ends Red

        // Populate the alpha keys (Alpha, Time from 0.0f to 1.0f)
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1.0f, 0.0f);       // Fully visible at start
        alphaKeys[1] = new GradientAlphaKey(0.0f, 1.0f);       // Fades to invisible at end

        // Apply keys to the gradient
        grad.SetKeys(colorKeys, alphaKeys);

        // Assign the gradient back to the module
        col.color = grad;
    }

    void OnParticleSystemStopped()
    {
        rtTools.poolManager.Destroy(gameObject);
    }
}
