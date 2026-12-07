using System.Collections;
using UnityEngine;

/// <summary>
/// Verja del techo por la que cae la pila. Gira sus hojas sobre las bisagras para abrirse hacia abajo.
/// </summary>
public class PileGrate : MonoBehaviour
{
    [Tooltip("Bisagra de cada hoja. La hoja va como hija de la bisagra.")]
    [SerializeField] Transform[] hinges = new Transform[0];
    [Tooltip("Eje local sobre el que gira cada bisagra.")]
    [SerializeField] Vector3 hingeAxis = Vector3.forward;
    [Tooltip("Grados que gira cada hoja al abrirse.")]
    [SerializeField] float openAngle = 100f;
    [Tooltip("Las hojas impares giran en sentido contrario (dos hojas que se abren desde el centro).")]
    [SerializeField] bool alternateDirection = true;
    [SerializeField, Min(0.01f)] float openDuration = 0.6f;
    [SerializeField, Min(0.01f)] float closeDuration = 1.2f;

    [Header("Sonido (opcional)")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip openClip;
    [SerializeField] AudioClip closeClip;

    Quaternion[] closedRotations;
    Coroutine anim;
    float openAmount; // 0 = cerrada, 1 = abierta

    public bool IsOpen => openAmount >= 1f;
    public bool IsMoving => anim != null;

    void Awake()
    {
        closedRotations = new Quaternion[hinges.Length];
        for (int i = 0; i < hinges.Length; i++)
            closedRotations[i] = hinges[i] != null ? hinges[i].localRotation : Quaternion.identity;
    }

    [ContextMenu("Abrir")]
    public void Open() => Play(1f, openDuration, openClip);

    [ContextMenu("Cerrar")]
    public void Close() => Play(0f, closeDuration, closeClip);

    /// <summary>Cierra sin animación (al reiniciar la ronda).</summary>
    public void CloseInstant()
    {
        if (anim != null) StopCoroutine(anim);
        anim = null;
        openAmount = 0f;
        Apply(0f);
    }

    void Play(float target, float duration, AudioClip clip)
    {
        if (!Application.isPlaying) return;
        if (anim != null) StopCoroutine(anim);
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        anim = StartCoroutine(Animate(target, 1f / duration));
    }

    IEnumerator Animate(float target, float speed)
    {
        while (!Mathf.Approximately(openAmount, target))
        {
            openAmount = Mathf.MoveTowards(openAmount, target, speed * Time.deltaTime);
            Apply(Mathf.SmoothStep(0f, 1f, openAmount));
            yield return null;
        }
        anim = null;
    }

    void Apply(float k)
    {
        for (int i = 0; i < hinges.Length; i++)
        {
            if (hinges[i] == null) continue;
            float sign = alternateDirection && i % 2 == 1 ? -1f : 1f;
            hinges[i].localRotation = closedRotations[i] * Quaternion.AngleAxis(openAngle * sign * k, hingeAxis);
        }
    }
}
