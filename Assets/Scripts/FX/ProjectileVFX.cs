using System;
using System.Collections;
using UnityEngine;

public class ProjectileVFX : MonoBehaviour
{
    public void Launch(Vector3 startPos, Vector3 targetPos, float speed, float arcHeight, Action onHit)
    {
        StartCoroutine(MoveRoutine(startPos, targetPos, speed, arcHeight, onHit));
    }

    private IEnumerator MoveRoutine(Vector3 start, Vector3 target, float speed, float arcHeight, Action onHit)
    {
        float distance = Vector3.Distance(start, target);
        float duration = distance / Mathf.Max(speed, 0.1f);
        float elapsed = 0f;

        transform.position = start;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Pozycja liniowa + lekki łuk w górę
            Vector3 currentPos = Vector3.Lerp(start, target, t);
            currentPos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            // Obracanie pocisku w stronę lotu (dla 2D)
            Vector3 dir = currentPos - transform.position;
            if (dir.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            transform.position = currentPos;
            yield return null;
        }

        transform.position = target;
        onHit?.Invoke();
        Destroy(gameObject);
    }
}