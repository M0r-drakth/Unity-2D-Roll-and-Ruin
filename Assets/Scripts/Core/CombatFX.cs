using System.Collections;
using UnityEngine;

public class CombatFX : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource statusSfxSource;
    [SerializeField] private float defaultVfxLifetime = 2f;

    [Header("VFX Parent & Anchors (Canvas UI)")]
    [Tooltip("Parent Transform for UI projectiles/VFX. If empty, the first Canvas in the scene is used.")]
    [SerializeField] private Transform vfxParent;
    [Tooltip("Visual UI Transform of the player (e.g. PlayerVisual).")]
    [SerializeField] private Transform playerVisual;
    [Tooltip("Position offset (in Canvas pixels) from PlayerVisual where projectiles/VFX spawn or hit.")]
    [SerializeField] private Vector3 playerVfxOffset = new Vector3(0f, 120f, 0f);
    [Tooltip("Visual UI Transform of the enemy (e.g. EnemyVisual).")]
    [SerializeField] private Transform enemyVisual;
    [Tooltip("Position offset (in Canvas pixels) from EnemyVisual where projectiles/VFX spawn or hit.")]
    [SerializeField] private Vector3 enemyVfxOffset = new Vector3(0f, 120f, 0f);

    [Header("General Combat SFX")]
    [SerializeField] private AudioClip blockedSfx;
    [SerializeField] private AudioClip playerDeathSfx;
    [SerializeField] private AudioClip enemyDeathSfx;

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

        if (vfxParent == null)
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                vfxParent = canvas.transform;
            }
        }
    }

    public void ConfigureStatusAudio(float applyDuration, float triggerDuration, float fadeOutDuration)
    {
        defaultStatusApplyDuration = applyDuration;
        defaultStatusTriggerDuration = triggerDuration;
        defaultFadeOutDuration = fadeOutDuration;
    }

    public void PlayCast(AbilityDefinition ability, float maxDuration = 0f, float fadeOutDuration = 0f, Transform caster = null)
    {
        if (ability == null) return;

        if (ability.castSfx != null && sfxSource != null)
        {
            PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, ability.castSfx, maxDuration, fadeOutDuration);
        }

        if (ability.castVfxPrefab != null && caster != null)
        {
            Vector3 castPos = ResolveVisualPosition(caster);
            GameObject vfx = vfxParent != null
                ? Instantiate(ability.castVfxPrefab, vfxParent)
                : Instantiate(ability.castVfxPrefab, castPos, Quaternion.identity);

            vfx.transform.position = castPos;
            Destroy(vfx, defaultVfxLifetime);
        }
    }

    private Vector3 ResolveVisualPosition(Transform unitTransform)
    {
        if (unitTransform == null) return Vector3.zero;

        if (unitTransform.name.Contains("Player") && playerVisual != null)
            return playerVisual.position + playerVfxOffset;

        if (unitTransform.name.Contains("Enemy") && enemyVisual != null)
            return enemyVisual.position + enemyVfxOffset;

        return unitTransform.position;
    }

    public IEnumerator PlayProjectileRoutine(AbilityDefinition ability, Transform from, Transform to)
    {
        if (ability == null || ability.projectilePrefab == null || from == null || to == null)
            yield break;

        Vector3 startPos = ResolveVisualPosition(from);
        Vector3 endPos = ResolveVisualPosition(to);

        bool hit = false;
        ProjectileVFX instance = vfxParent != null
            ? Instantiate(ability.projectilePrefab, vfxParent)
            : Instantiate(ability.projectilePrefab, startPos, Quaternion.identity);

        instance.transform.position = startPos;
        instance.Launch(startPos, endPos, ability.projectileSpeed, ability.projectileArc, () => hit = true);

        while (!hit)
        {
            yield return null;
        }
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
            Vector3 hitPos = ResolveVisualPosition(target);
            GameObject vfx = vfxParent != null
                ? Instantiate(ability.hitVfxPrefab, vfxParent)
                : Instantiate(ability.hitVfxPrefab, hitPos, Quaternion.identity);

            vfx.transform.position = hitPos;
            Destroy(vfx, defaultVfxLifetime);
        }
    }

    public void PlayBlocked(float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        if (blockedSfx == null || sfxSource == null) return;
        PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, blockedSfx, maxDuration, fadeOutDuration);
    }

    public void PlayDeath(bool isPlayer, float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        AudioClip clip = isPlayer ? playerDeathSfx : enemyDeathSfx;
        if (clip == null || sfxSource == null) return;
        PlayClip(sfxSource, ref activeAudioRoutine, baseVolume, clip, maxDuration, fadeOutDuration);
    }

    public void PlayStatusApply(AudioClip clip, GameObject vfxPrefab = null, Transform target = null)
    {
        if (clip != null && statusSfxSource != null)
        {
            PlayClip(statusSfxSource, ref activeStatusAudioRoutine, statusBaseVolume, clip, defaultStatusApplyDuration, defaultFadeOutDuration);
        }

        SpawnStatusVfx(vfxPrefab, target);
    }

    public void PlayStatusTrigger(AudioClip clip, float maxDuration = -1f, float fadeOutDuration = -1f, GameObject vfxPrefab = null, Transform target = null)
    {
        if (clip != null && statusSfxSource != null)
        {
            float duration = maxDuration >= 0f ? maxDuration : defaultStatusTriggerDuration;
            float fade = fadeOutDuration >= 0f ? fadeOutDuration : defaultFadeOutDuration;
            PlayClip(statusSfxSource, ref activeStatusAudioRoutine, statusBaseVolume, clip, duration, fade);
        }

        SpawnStatusVfx(vfxPrefab, target);
    }

    private void SpawnStatusVfx(GameObject vfxPrefab, Transform target)
    {
        if (vfxPrefab == null || target == null) return;

        Vector3 pos = ResolveVisualPosition(target);
        GameObject vfx = vfxParent != null
            ? Instantiate(vfxPrefab, vfxParent)
            : Instantiate(vfxPrefab, pos, Quaternion.identity);

        vfx.transform.position = pos;
        Destroy(vfx, defaultVfxLifetime);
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
            activeRoutine = StartCoroutine(StopWithFadeRoutine(source, originalVolume, maxDuration, fadeOutDuration));
        }
    }

    private IEnumerator StopWithFadeRoutine(
        AudioSource source,
        float originalVolume,
        float maxDuration,
        float fadeOutDuration)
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