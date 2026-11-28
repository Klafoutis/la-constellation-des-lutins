using UnityEngine;

// Étage 3 — lutin avec un canon disproportionné.
// Il tire rarement, mais son boulet va beaucoup plus vite que les autres projectiles.
// Annonce longue : une ligne rouge au sol montre où il vise. Il suit le lutin, puis la visée
// se fige un court instant avant le tir (la ligne devient plus vive) : c'est le moment de
// sortir de la ligne ou d'esquiver. Le tir le fait reculer et secoue un peu la caméra.
public class LutinCanon : Ennemi
{
    [Header("Canon")]
    [SerializeField] Projectile boulet;
    [Tooltip("Bout du canon (enfant) : départ du boulet")]
    [SerializeField] Transform bouche;
    [SerializeField] float vitesseBoulet = 22f;
    [Tooltip("Fin de l'annonce pendant laquelle la visée ne bouge plus (s)")]
    [SerializeField] float visee = 0.35f;
    [Tooltip("Recul du lutin quand il tire (unités/s)")]
    [SerializeField] float reculTir = 6f;
    [Tooltip("En dessous de cette distance, il recule au lieu de tirer")]
    [SerializeField] float distanceMin = 4f;
    [SerializeField] float longueurLigne = 12f;

    static readonly Color Ligne = new Color(0.85f, 0.15f, 0.1f);
    static readonly Color LigneFigee = new Color(1f, 0.45f, 0.2f);

    float tAnnonce;
    Vector3 recul;
    Transform ligne;
    Renderer renduLigne;

    void Reset()
    {
        vieMax = 40f;
        degats = 16f;
        vitesse = 1.6f;
        portee = 10f;
        dureePreparation = 1.4f;
        dureeRecuperation = 2.4f;
    }

    protected override void Awake()
    {
        base.Awake();
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Visée";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        renduLigne = go.GetComponent<Renderer>();
        renduLigne.material.color = Ligne;
        renduLigne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(false);
        ligne = go.transform;
        MettreLigne();
    }

    // Ligne au sol devant le canon (compense l'échelle du prefab).
    void MettreLigne()
    {
        var s = transform.lossyScale;
        float sx = Mathf.Max(0.01f, s.x), sy = Mathf.Max(0.01f, s.y), sz = Mathf.Max(0.01f, s.z);
        ligne.localScale = new Vector3(0.25f / sx, 0.02f / sy, longueurLigne / sz);
        ligne.localPosition = new Vector3(0f, 0.04f / sy, (longueurLigne * 0.5f + 0.5f) / sz);
    }

    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    // Début de l'annonce.
    protected override bool PeutAttaquer(Vector3 versCible)
    {
        tAnnonce = 0f;
        return true;
    }

    protected override Vector3 Comportement()
    {
        Vector3 deplacement;
        bool annonce = phase == Phase.Preparation;
        if (annonce)
        {
            tAnnonce += Time.deltaTime;
            float total = dureePreparation * MultiplicateurDureeAttaque;
            bool figee = tAnnonce >= total - visee;
            renduLigne.material.color = figee ? LigneFigee : Ligne;
            if (figee)
            {
                // Visée figée : il ne tourne plus (la préparation de base le tournerait encore).
                if (Ecoule()) { Attaquer(); Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque); }
                deplacement = Vector3.zero;
            }
            else deplacement = base.Comportement();
        }
        else deplacement = base.Comportement();

        annonce = phase == Phase.Preparation;
        if (ligne.gameObject.activeSelf != annonce) ligne.gameObject.SetActive(annonce);

        recul = Vector3.MoveTowards(recul, Vector3.zero, 20f * Time.deltaTime);
        return deplacement + recul;
    }

    protected override void Attaquer()
    {
        recul = -transform.forward * reculTir;
        LutinCamera.Shake(0.25f);
        if (boulet == null) return;
        Vector3 depart = bouche != null ? bouche.position : transform.position + Vector3.up * 0.8f + transform.forward * 1f;
        var p = Instantiate(boulet, depart, transform.rotation);
        p.Lancer(Plat(transform.forward).normalized * vitesseBoulet, Degats);
        EclatImpact.Creer(depart, 0.35f, new Color(0.9f, 0.85f, 0.7f)); // fumée du tir
    }

    protected override void OnMort()
    {
        if (ligne != null) ligne.gameObject.SetActive(false);
    }
}
