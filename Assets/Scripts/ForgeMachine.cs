using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class ForgeMachine : MonoBehaviour
{
    [Tooltip("Zona encima de la rejilla.")]
    [SerializeField] ItemZone grateZone;
    [SerializeField] float upgradeTime = 30f;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip doneClip;
    [Tooltip("Opcional: se reproduce mientras hay un objeto calentándose (p. ej. brillo o humo).")]
    [SerializeField] ParticleSystem workingFx;

    public UnityEvent onUpgradeStarted;
    public UnityEvent onUpgradeFinished;

    readonly List<Item> found = new List<Item>();
    Item current;
    Item lastUpgraded;
    float timer;
    float lastUpgradedMissingTime;

    public float Progress01 => current != null ? Mathf.Clamp01(timer / upgradeTime) : 0f;

    void Update()
    {
        if (grateZone == null) return;
        grateZone.Query(found);

        if (lastUpgraded != null)
        {
            if (found.Contains(lastUpgraded)) lastUpgradedMissingTime = 0f;
            else
            {
                lastUpgradedMissingTime += Time.deltaTime;
                if (lastUpgradedMissingTime > 0.5f) lastUpgraded = null;
            }
        }

        if (current != null && (!found.Contains(current) || current.IsHeld))
        {
            current = null;
            timer = 0f;
            SetFx(false);
        }

        if (current == null)
        {
            foreach (var it in found)
            {
                if (it.IsHeld || it == lastUpgraded) continue;
                if (it.Data == null || !it.Data.CanBeUpgraded) continue;
                current = it;
                timer = 0f;
                SetFx(true);
                onUpgradeStarted?.Invoke();
                break;
            }
            if (current == null) return;
        }

        timer += Time.deltaTime;
        if (timer >= upgradeTime) Finish();
    }

    void Finish()
    {
        var upgraded = ItemUpgrader.Upgrade(current);
        Physics.SyncTransforms();
        lastUpgraded = upgraded;
        lastUpgradedMissingTime = 0f;
        current = null;
        timer = 0f;
        SetFx(false);

        if (doneClip != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(doneClip);
            else AudioSource.PlayClipAtPoint(doneClip, transform.position);
        }
        onUpgradeFinished?.Invoke();
    }

    void SetFx(bool on)
    {
        if (workingFx == null) return;
        if (on && !workingFx.isPlaying) workingFx.Play();
        else if (!on && workingFx.isPlaying) workingFx.Stop();
    }
}
