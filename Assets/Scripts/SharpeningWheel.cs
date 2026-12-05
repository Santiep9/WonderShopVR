using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class SharpeningWheel : MonoBehaviour
{
    [Tooltip("Zona fina pegada al borde de la piedra: el arma cuenta como 'apoyada' cuando entra aquí.")]
    [SerializeField] ItemZone stoneZone;
    [SerializeField] float upgradeTime = 10f;
    [Tooltip("Si es true, al apartar el arma se pierde el progreso. Si es false, se pausa y continúa al volver.")]
    [SerializeField] bool resetProgressWhenLeaving = false;

    [Header("Visual y sonido (todo opcional)")]
    [SerializeField] Transform stone;
    [SerializeField] Vector3 spinAxis = Vector3.right;
    [SerializeField] float spinSpeed = 360f;
    [SerializeField] ParticleSystem sparks;
    [SerializeField] AudioSource grindLoop;
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip doneClip;

    public UnityEvent onUpgradeFinished;

    readonly List<Item> found = new List<Item>();
    Item owner;
    float timer;
    bool finishing;

    public float Progress01 => Mathf.Clamp01(timer / upgradeTime);

    void Update()
    {
        if (finishing || stoneZone == null) return;
        stoneZone.Query(found);

        Item target = null;
        foreach (var it in found)
        {
            if (it.IsHeld && it.Data != null && it.Data.IsEdged && it.Data.CanBeUpgraded)
            {
                target = it;
                break;
            }
        }

        bool active = target != null;
        if (active)
        {
            if (owner != target) { owner = target; timer = 0f; }
            timer += Time.deltaTime;
        }
        else if (resetProgressWhenLeaving)
        {
            timer = 0f;
        }

        SetWorking(active);

        if (active && timer >= upgradeTime)
            StartCoroutine(FinishRoutine(target));
    }

    void SetWorking(bool on)
    {
        if (stone != null && on)
            stone.Rotate(spinAxis, spinSpeed * Time.deltaTime, Space.Self);

        if (sparks != null)
        {
            if (on && !sparks.isPlaying) sparks.Play();
            else if (!on && sparks.isPlaying) sparks.Stop();
        }

        if (grindLoop != null)
        {
            if (on && !grindLoop.isPlaying) grindLoop.Play();
            else if (!on && grindLoop.isPlaying) grindLoop.Stop();
        }
    }

    IEnumerator FinishRoutine(Item old)
    {
        finishing = true;
        SetWorking(false);

        var grab = old.Grab;
        var interactor = grab.firstInteractorSelecting;
        var manager = grab.interactionManager;
        if (interactor != null) manager.SelectExit(interactor, grab);
        yield return null;

        var upgraded = ItemUpgrader.Upgrade(old);
        Physics.SyncTransforms();
        yield return null;

        if (upgraded != null && interactor != null)
            manager.SelectEnter(interactor, upgraded.Grab);

        if (doneClip != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(doneClip);
            else AudioSource.PlayClipAtPoint(doneClip, transform.position);
        }

        owner = null;
        timer = 0f;
        finishing = false;
        onUpgradeFinished?.Invoke();
    }
}
