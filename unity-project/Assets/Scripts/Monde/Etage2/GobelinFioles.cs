using UnityEngine;

// Étage 2 — petit gobelin qui lance des fioles de poison.
// Comme le tireur de l'étage 1, il garde ses distances (il recule si on s'approche), s'arrête,
// clignote (annonce) puis lance une petite fiole en cloche vers le lutin. La fiole explose en
// retombant : petits dégâts dans la zone et poison (PoisonLutin) sur les lutins touchés.
// Un disque vert au sol montre où elle va exploser. L'esquive évite l'explosion et le poison.
public class GobelinFioles : Ennemi
{
    [Header("Fiole")]
    [SerializeField] ProjectileEnCloche fiole;
    [Tooltip("En dessous de cette distance, il recule au lieu de lancer")]
    [SerializeField] float distanceMin = 3.5f;
    [Tooltip("Temps de vol de la fiole : base + par unité de distance (s)")]
    [SerializeField] float dureeVolBase = 0.45f;
    [SerializeField] float dureeVolParUnite = 0.06f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = vise où il est, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.3f;

    void Reset()
    {
        vieMax = 22f;
        degats = 4f;       // dégâts de l'explosion (le poison est réglé sur la fiole)
        vitesse = 2.4f;
        portee = 6.5f;
        dureePreparation = 0.6f;
        dureeRecuperation = 1.5f;
    }

    // Trop loin : avance. Trop près : recule. Entre les deux : reste et lance.
    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    protected override void Attaquer()
    {
        if (fiole == null || cible == null) return;
        Vector3 depart = transform.position + Vector3.up * 1.1f + transform.forward * 0.4f;
        Vector3 vise = cible.transform.position;
        float duree = dureeVolBase + Plat(vise - depart).magnitude * dureeVolParUnite;
        var cc = cible.GetComponent<CharacterController>();
        if (cc != null) vise += Plat(cc.velocity) * duree * anticipation;

        var p = Instantiate(fiole, depart, Quaternion.identity);
        p.Lancer(vise, duree, Degats, FacteurDifficulte);
    }
}
