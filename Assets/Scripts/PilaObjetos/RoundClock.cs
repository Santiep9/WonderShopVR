using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Reloj antiguo de pared que marca el tiempo de la ronda. Una sola aguja apunta al número romano
/// de los minutos que quedan y va bajando hasta XII, que es el final de la ronda.
/// La aguja debe apuntar a XII con rotación local 0 y girar sobre su eje local Z.
/// </summary>
public class RoundClock : MonoBehaviour
{
    [SerializeField] Transform hand;
    [Tooltip("Duración de la ronda en minutos. La aguja empieza en ese número (máximo XII).")]
    [SerializeField, Range(0.1f, 12f)] float roundMinutes = 5f;
    [Tooltip("La aguja avanza a saltos de un segundo, como un reloj de péndulo. Desactivado = movimiento continuo.")]
    [SerializeField] bool tickEverySecond = true;

    [Header("Sonido (opcional)")]
    [SerializeField] AudioSource audioSource;
    [Tooltip("Suena fuerte cuando empieza la ronda.")]
    [SerializeField] AudioClip startClip;
    [Tooltip("Suena en cada segundo.")]
    [SerializeField] AudioClip tickClip;
    [Tooltip("Suena cuando la aguja llega a XII.")]
    [SerializeField] AudioClip endClip;

    [SerializeField] PileDropper pileDropper;
    bool fiebreLanzada = false;

    [Header("Eventos")]
    public UnityEvent onRoundStarted;
    [Tooltip("La aguja ha llegado a XII: fin de la ronda.")]
    public UnityEvent onRoundEnded;

    float timeLeft;
    int lastSecond;

    public bool IsRunning { get; private set; }
    public float SecondsLeft => timeLeft;
    public float RoundSeconds => roundMinutes * 60f;

    void Awake()
    {
        timeLeft = RoundSeconds;
        ShowSeconds(timeLeft);
    }

    [ContextMenu("Empezar ronda")]
    public void StartRound()
    {
        if (!Application.isPlaying || IsRunning) return;
        fiebreLanzada = false;
        timeLeft = RoundSeconds;
        lastSecond = Mathf.CeilToInt(timeLeft);
        IsRunning = true;
        ShowSeconds(timeLeft);
        Play(startClip);
        Debug.Log($"[Reloj] Empieza la ronda: {roundMinutes:0.#} min.", this);
        onRoundStarted?.Invoke();
    }

    /// <summary>Para el reloj y vuelve a poner la aguja al inicio, sin lanzar eventos.</summary>
    [ContextMenu("Reiniciar reloj")]
    public void ResetClock()
    {
        IsRunning = false;
        timeLeft = RoundSeconds;
        ShowSeconds(timeLeft);
    }

    void Update()
    {
        if (!IsRunning) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            IsRunning = false;
            ShowSeconds(0f);
            Play(endClip);
            Debug.Log("[Reloj] Se acabó el tiempo.", this);
            onRoundEnded?.Invoke();
            return;
        }

        if (!tickEverySecond)
        {
            ShowSeconds(timeLeft);
            return;
        }

        int second = Mathf.CeilToInt(timeLeft);
        if (second == lastSecond) return;
        lastSecond = second;
        ShowSeconds(second);
        Play(tickClip);

        if(!fiebreLanzada) FiebreDeOro();
    }

    // 1 minuto = 30° (un número). Ángulo positivo = sentido horario visto de frente.
    void ShowSeconds(float seconds)
    {
        if (hand != null)
            hand.localRotation = Quaternion.AngleAxis(seconds / 60f * 30f, Vector3.forward);
    }

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    void FiebreDeOro()
    {
        if(timeLeft < 10)
        {
            Debug.Log("reloj: fiebre de oro");
            pileDropper.fiebreDeOroObj = true;
            fiebreLanzada = true;
        }
    }
}
