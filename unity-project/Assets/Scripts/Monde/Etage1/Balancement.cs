using UnityEngine;

// Décor : fait osciller doucement un pivot (cloche sous son arche, enseigne…) autour d'un axe local.
public class Balancement : MonoBehaviour
{
    [SerializeField] Vector3 axe = Vector3.right;
    [Tooltip("Amplitude de l'oscillation (degrés)")]
    [SerializeField] float amplitude = 6f;
    [Tooltip("Durée d'un aller-retour (s)")]
    [SerializeField] float periode = 3.2f;

    Quaternion repos;
    float phase;

    void Awake()
    {
        repos = transform.localRotation;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        float a = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, periode) + phase) * amplitude;
        transform.localRotation = repos * Quaternion.AngleAxis(a, axe);
    }
}
