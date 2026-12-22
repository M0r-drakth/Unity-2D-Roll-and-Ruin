using UnityEngine;

public class CombatFX : MonoBehaviour
{
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private float defaultVfxLifetime = 2f;

    private void Awake()
    {
        if (sfxSource == null)
        {
            sfxSource = GetComponent<AudioSource>();
        }
    }

    public void PlayCast(AbilityDefinition ability)
    {
        if (ability == null || ability.castSfx == null || sfxSource == null) return;
        sfxSource.PlayOneShot(ability.castSfx);
    }

    public void PlayHit(AbilityDefinition ability, Transform target)
    {
        if (ability == null) return;

        if (ability.hitSfx != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(ability.hitSfx);
        }

        if (ability.hitVfxPrefab != null && target != null)
        {
            GameObject vfx = Instantiate(ability.hitVfxPrefab, target.position, Quaternion.identity);
            Destroy(vfx, defaultVfxLifetime);
        }
    }
}