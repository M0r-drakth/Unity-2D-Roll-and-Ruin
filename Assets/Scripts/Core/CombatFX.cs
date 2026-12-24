using System.Collections;
using UnityEngine;

public class CombatFX : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource statusSfxSource;
    [SerializeField] private float defaultVfxLifetime = 2f;

    [Header("General Combat SFX")]
    [SerializeField] private AudioClip blockedSfx;

    private Coroutine activeAudioRoutine;
    private Coroutine activeStatusAudioRoutine;
    private float baseVolume = 1f;
    private float statusBaseVolume = 1f;

    private float defaultStatusApplyDuration = 0.4f;
    private float defaultStatusTriggerDuration = 0.6f;
    private float defaultFadeOutDuration = 0.05f;

    private void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }

        if (sfxSource != null)
        {
            baseVolume = sfxSource.volume;
        }

        if (statusSfxSource == null)
        {
            statusSfxSource = gameObject.AddComponent<AudioSource>();
            if (sfxSource != null)
            {
                statusSfxSource.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;
                statusSfxSource.volume = sfxSource.volume;
                statusSfxSource.spatialBlend = sfxSource.spatialBlend;
            }
            statusSfxSource.playOnAwake = false;
        }

        statusBaseVolume = statusSfxSource.volume;
    }

    public void ConfigureStatusAudio(float applyDuration, float triggerDuration, float fadeOutDuration)
    {
        defaultStatusApplyDuration = applyDuration;
        defaultStatusTriggerDuration = triggerDuration;
        defaultFadeOutDuration = fadeOutDuration;
    }

    public void PlayCast(AbilityDefinition ability, float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        if (ability == null || ability.castSfx == null || sfxSource == null) return;
        PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, ability.castSfx, maxDuration, fadeOutDuration);
    }

    public void PlayHit(AbilityDefinition ability, Transform target, float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        if (ability == null) return;

        if (ability.hitSfx != null && sfxSource != null)
        {
            PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, ability.hitSfx, maxDuration, fadeOutDuration);
        }

        if (ability.hitVfxPrefab != null && target != null)
        {
            GameObject vfx = Instantiate(ability.hitVfxPrefab, target.position, Quaternion.identity);
            Destroy(vfx, defaultVfxLifetime);
        }
    }

    public void PlayBlocked(float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        if (blockedSfx == null || sfxSource == null) return;
        PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, blockedSfx, maxDuration, fadeOutDuration);
    }

    public void PlayStatusApply(AudioClip clip)
    {
        if (clip == null || statusSfxSource == null) return;
        PlayClip(statusSfxSource, ref activeStatusAudioRoutine, statusBaseVolume, clip, defaultStatusApplyDuration, defaultFadeOutDuration);
    }

    public void PlayStatusTrigger(AudioClip clip, float maxDuration = -1f, float fadeOutDuration = -1f)
    {
        if (clip == null || statusSfxSource == null) return;
        float duration = maxDuration >= 0f ? maxDuration : defaultStatusTriggerDuration;
        float fade = fadeOutDuration >= 0f ? fadeOutDuration : defaultFadeOutDuration;
        PlayClip(statusSfxSource, ref activeStatusAudioRoutine, statusBaseVolume, clip, duration, fade);
    }

    private void PlayClip(
        AudioSource source,
        ref Coroutine activeRoutine,
        float originalVolume,
        AudioClip clip,
        float maxDuration,
        float fadeOutDuration)
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        source.Stop();
        source.volume = originalVolume;
        source.clip = clip;
        source.Play();

        if (maxDuration > 0f && clip.length > maxDuration)
        {
            activeRoutine = StartCoroutine(StopWithFadeRoutine(source, originalVolume, maxDuration, fadeOutDuration, activeRoutine));
        }
    }

    private IEnumerator StopWithFadeRoutine(
        AudioSource source,
        float originalVolume,
        float maxDuration,
        float fadeOutDuration,
        Coroutine selfRef)
    {
        float clampedFade = Mathf.Clamp(fadeOutDuration, 0f, maxDuration);
        float waitBeforeFade = maxDuration - clampedFade;

        if (waitBeforeFade > 0f)
        {
            yield return new WaitForSeconds(waitBeforeFade);
        }

        if (clampedFade > 0f)
        {
            float elapsed = 0f;
            while (elapsed < clampedFade)
            {
                elapsed += Time.deltaTime;
                source.volume = Mathf.Lerp(originalVolume, 0f, elapsed / clampedFade);
                yield return null;
            }
        }

        source.Stop();
        source.volume = originalVolume;

        if (source == sfxSource) activeAudioRoutine = null;
        else if (source == statusSfxSource) activeStatusAudioRoutine = null;
    }
}