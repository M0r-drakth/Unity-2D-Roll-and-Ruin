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

    private void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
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
        // Kept for compatibility with BattleManager; sounds now play to completion without cutoff.
    }

    public void PlayCast(AbilityDefinition ability, float maxDuration = 0f, float fadeOutDuration = 0f, Transform caster = null)
    {
        if (ability == null) return;

        if (ability.castSfx != null && sfxSource != null)
        {
            PlayClip(sfxSource, ability.castSfx);
        }

        if (ability.castVfxPrefab != null && caster != null)
        {
            Vector3 castPos = ResolveVisualPosition(caster);
            GameObject vfx = vfxParent != null
                ? Instantiate(ability.castVfxPrefab, vfxParent)
                : Instantiate(ability.castVfxPrefab, castPos, Quaternion.identity);

            ApplyPrefabOffset(vfx, castPos);
            DestroyAfterAnimation(vfx);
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

    private void ApplyPrefabOffset(GameObject vfxInstance, Vector3 basePos)
    {
        if (vfxInstance == null) return;

        VfxOffset customOffset = vfxInstance.GetComponent<VfxOffset>();
        vfxInstance.transform.position = customOffset != null
            ? basePos + customOffset.offset
            : basePos;
    }

    private void DestroyAfterAnimation(GameObject vfxInstance)
    {
        if (vfxInstance == null) return;

        Animator animator = vfxInstance.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Update(0f);
            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            if (stateInfo.length > 0f)
            {
                Destroy(vfxInstance, stateInfo.length);
                return;
            }
        }

        Destroy(vfxInstance, defaultVfxLifetime);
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

        VfxOffset customOffset = instance.GetComponent<VfxOffset>();
        Vector3 offset = customOffset != null ? customOffset.offset : Vector3.zero;

        Vector3 finalStart = startPos + offset;
        Vector3 finalEnd = endPos + offset;

        instance.transform.position = finalStart;
        instance.Launch(finalStart, finalEnd, ability.projectileSpeed, ability.projectileArc, () => hit = true);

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
            PlayClip(sfxSource, ability.hitSfx);
        }

        if (ability.hitVfxPrefab != null && target != null)
        {
            Vector3 hitPos = ResolveVisualPosition(target);
            GameObject vfx = vfxParent != null
                ? Instantiate(ability.hitVfxPrefab, vfxParent)
                : Instantiate(ability.hitVfxPrefab, hitPos, Quaternion.identity);

            ApplyPrefabOffset(vfx, hitPos);
            DestroyAfterAnimation(vfx);
        }
    }

    public void PlayBlocked(float maxDuration = 0f, float fadeOutDuration = 0f)
    {
        if (blockedSfx == null || sfxSource == null) return;
        PlayClip(sfxSource, blockedSfx);
    }

    public void PlayDeath(bool isPlayer, AudioClip overrideClip = null)
    {
        AudioClip clip = overrideClip != null
            ? overrideClip
            : (isPlayer ? playerDeathSfx : enemyDeathSfx);

        if (clip == null || sfxSource == null) return;
        PlayClip(sfxSource, clip);
    }

    public void PlayStatusApply(AudioClip clip, GameObject vfxPrefab = null, Transform target = null)
    {
        if (clip != null && statusSfxSource != null)
        {
            PlayClip(statusSfxSource, clip);
        }

        SpawnStatusVfx(vfxPrefab, target);
    }

    public void PlayStatusTrigger(AudioClip clip, float maxDuration = -1f, float fadeOutDuration = -1f, GameObject vfxPrefab = null, Transform target = null)
    {
        if (clip != null && statusSfxSource != null)
        {
            PlayClip(statusSfxSource, clip);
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

        ApplyPrefabOffset(vfx, pos);
        DestroyAfterAnimation(vfx);
    }

    private void PlayClip(AudioSource source, AudioClip clip)
    {
        if (source == null || clip == null) return;
        source.PlayOneShot(clip);
    }
}