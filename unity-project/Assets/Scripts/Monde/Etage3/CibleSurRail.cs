using UnityEngine;

// Stand de tir (étage 3) : cible blindée qui coulisse sur son rail, d'un bout à l'autre. Sa boîte de collision
// arrête les balles des deux camps (Projectile s'arrête sur tout ce qui n'est ni un lutin ni un ennemi) : on s'en
// sert comme d'un bouclier mobile, les fusiliers aussi.
public class CibleSurRail : MonoBehaviour
{
    [Tooltip("Direction du rail dans le repère du parent")]
    [SerializeField] Vector3 axe = Vector3.right;
    [Tooltip("Demi-course (m) de part et d'autre de la position de départ")]
    [SerializeField] float amplitude = 1.6f;
    [Tooltip("Vitesse moyenne (m/s)")]
    [SerializeField] float vitesse = 1.3f;
    [SerializeField] float decalage;

    Vector3 depart;

    public void Definir(Vector3 axeRail, float demiCourse, float v, float phase)
    {
        axe = axeRail; amplitude = demiCourse; vitesse = v; decalage = phase;
    }

    void Start() => depart = transform.localPosition;

    void Update()
    {
        if (amplitude <= 0f) return;
        float w = vitesse / amplitude;
        transform.localPosition = depart + axe.normalized * Mathf.Sin(Time.time * w + decalage) * amplitude;
    }
}
