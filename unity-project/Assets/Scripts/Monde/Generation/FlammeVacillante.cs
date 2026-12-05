using UnityEngine;

// Flamme de torche : l'intensité de la lumière vacille doucement (bruit de Perlin, décalé par torche).
[RequireComponent(typeof(Light))]
public class FlammeVacillante : MonoBehaviour
{
    [Range(0f, 1f)] public float amplitude = 0.18f;
    public float vitesse = 3.5f;

    Light lumiere;
    float base_, decalage;

    void Awake()
    {
        lumiere = GetComponent<Light>();
        base_ = lumiere.intensity;
        decalage = (transform.position.x * 12.9898f + transform.position.z * 78.233f) % 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * vitesse + decalage, decalage * 0.37f);
        lumiere.intensity = base_ * (1f - amplitude + 2f * amplitude * n);
    }
}
