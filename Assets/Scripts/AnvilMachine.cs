using UnityEngine;
using UnityEngine.Events;

public class AnvilMachine : MonoBehaviour
{
    [Tooltip("Zona justo encima de la superficie plana del yunque.")]
    [SerializeField] ItemZone surfaceZone;
    [SerializeField] AudioClip strikeClip;
    [SerializeField] AudioSource audioSource;
    [Tooltip("Opcional: chispas en el punto del golpe.")]
    [SerializeField] ParticleSystem sparks;

    public UnityEvent<StressResult> onItemStruck;

    public void RegisterStrike(Item item, Vector3 point)
    {
        if (item == null || item.IsHeld) return;
        if (item.Data == null || !item.Data.isMetal) return;
        if (surfaceZone == null || !surfaceZone.Contains(item)) return;

        PlayStrike(point);
        if (sparks != null)
        {
            sparks.transform.position = point;
            sparks.Play();
        }

        var result = item.RegisterStress();
        onItemStruck?.Invoke(result);
    }

    void PlayStrike(Vector3 point)
    {
        if (strikeClip == null) return;
        if (audioSource != null) audioSource.PlayOneShot(strikeClip);
        else AudioSource.PlayClipAtPoint(strikeClip, point);
    }
}
