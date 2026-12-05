using UnityEngine;

public class BalanceScale : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform beam;
    [SerializeField] ScalePlate leftPlate;
    [SerializeField] ScalePlate rightPlate;

    [Header("Inclinación")]
    [SerializeField] float maxAngle = 25f;
    [Tooltip("Diferencia de masa (kg) a partir de la cual la viga llega al ángulo máximo.")]
    [SerializeField] float massForFullTilt = 5f;
    [Tooltip("Menor que 1 hace que diferencias pequeñas ya se noten.")]
    [SerializeField] float tiltExponent = 0.6f;
    [Tooltip("Eje local de la viga alrededor del que gira (normalmente el que mira de frente).")]
    [SerializeField] Vector3 tiltAxis = Vector3.forward;
    [Tooltip("Márcalo si la viga se inclina hacia el lado contrario.")]
    [SerializeField] bool invertTilt;

    [Header("Muelle: diferencia grande (rápido, firme)")]
    [SerializeField] float fastStiffness = 40f;
    [Range(0.1f, 1.5f)][SerializeField] float fastDamping = 1f;

    [Header("Muelle: pesos parecidos (lento, con balanceo)")]
    [SerializeField] float slowStiffness = 5f;
    [Range(0.05f, 1.5f)][SerializeField] float slowDamping = 0.15f;

    Quaternion baseRotation;
    float angle;
    float velocity;

    void Awake() => baseRotation = beam.localRotation;

    void Update()
    {
        float diff = rightPlate.Mass - leftPlate.Mass; // positivo: pesa más el derecho
        float norm = Mathf.Clamp01(Mathf.Abs(diff) / massForFullTilt);
        float sign = Mathf.Sign(diff) * (invertTilt ? -1f : 1f);
        float target = sign * Mathf.Pow(norm, tiltExponent) * maxAngle;

        float k = Mathf.Lerp(slowStiffness, fastStiffness, norm);
        float zeta = Mathf.Lerp(slowDamping, fastDamping, norm);
        float c = 2f * zeta * Mathf.Sqrt(k);

        float dt = Time.deltaTime;
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.01f));
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            float acc = k * (target - angle) - c * velocity;
            velocity += acc * h;
            angle += velocity * h;
        }

        beam.localRotation = baseRotation * Quaternion.AngleAxis(angle, tiltAxis);
    }
}
