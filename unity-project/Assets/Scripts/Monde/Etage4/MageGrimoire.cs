using UnityEngine;

// Étage 4 — petit mage en robe, capuchonné, avec un grimoire.
// Il garde ses distances (il recule si on s'approche), s'arrête et prépare un sort : une orbe de la
// couleur du sort grossit au-dessus du grimoire (annonce), puis il la lance en ligne droite vers le lutin.
// Chaque sort est tiré au hasard parmi trois (jamais deux fois le même de suite) :
//   - orange : enflamme (brûlure) ;
//   - bleu   : glace (ralentit le lutin) ;
//   - violet : astral (plus de dégâts).
// Les sorts sont des projectiles normaux (l'esquive passe à travers, le joyau orbital et le hibou les détruisent).
public class MageGrimoire : Ennemi
{
    [Header("Sorts")]
    [Tooltip("Projectiles possibles (avec un EffetMagique) : feu, glace, astral")]
    [SerializeField] Projectile[] sorts;
    [Tooltip("Orbe (enfant) au-dessus du grimoire : grossit pendant l'annonce, couleur du sort")]
    [SerializeField] Transform orbe;
    [SerializeField] float vitesseSort = 8f;
    [Tooltip("Part du déplacement du lutin anticipée (0 = vise où il est, 1 = où il sera)")]
    [SerializeField, Range(0f, 1f)] float anticipation = 0.3f;
    [Tooltip("En dessous de cette distance, il recule au lieu de lancer")]
    [SerializeField] float distanceMin = 3.5f;

    int choisi = -1;
    float tPreparation;
    Renderer renduOrbe;
    Vector3 tailleOrbe = Vector3.one;

    void Reset()
    {
        vieMax = 28f;
        degats = 8f;       // par sort (×1,5 pour l'astral, réglé sur le sort)
        vitesse = 2.4f;
        portee = 7f;
        dureePreparation = 0.7f;
        dureeRecuperation = 1.4f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (orbe != null)
        {
            tailleOrbe = orbe.localScale;
            renduOrbe = orbe.GetComponentInChildren<Renderer>();
            orbe.gameObject.SetActive(false);
        }
    }

    protected override Vector3 Direction(Vector3 versCible)
    {
        float d = versCible.magnitude;
        if (d > portee) return versCible.normalized;
        if (d < distanceMin) return -versCible.normalized;
        return Vector3.zero;
    }

    // Choisit le sort au début de l'annonce (l'orbe prend sa couleur).
    protected override bool PeutAttaquer(Vector3 versCible)
    {
        if (sorts == null || sorts.Length == 0) return true;
        int n = sorts.Length;
        int nouveau = Random.Range(0, n);
        if (n > 1 && nouveau == choisi) nouveau = (nouveau + Random.Range(1, n)) % n;
        choisi = nouveau;
        if (renduOrbe != null && sorts[choisi] != null)
        {
            var r = sorts[choisi].GetComponentInChildren<Renderer>();
            if (r != null) renduOrbe.sharedMaterial = r.sharedMaterial;
        }
        return true;
    }

    protected override Vector3 Comportement()
    {
        var deplacement = base.Comportement();
        MettreAJourOrbe();
        return deplacement;
    }

    protected override void Attaquer()
    {
        if (cible == null || sorts == null || choisi < 0 || choisi >= sorts.Length || sorts[choisi] == null) return;
        var sort = sorts[choisi];
        Vector3 depart = orbe != null ? orbe.position : transform.position + Vector3.up * 0.9f + transform.forward * 0.5f;
        Vector3 vise = cible.transform.position + Vector3.up * 0.6f;
        var cc = cible.GetComponent<CharacterController>();
        if (cc != null) vise += Plat(cc.velocity) * (Plat(vise - depart).magnitude / vitesseSort) * anticipation;
        Vector3 dir = Plat(vise - depart).normalized;
        if (dir == Vector3.zero) dir = transform.forward;

        var p = Instantiate(sort, depart, Quaternion.LookRotation(dir));
        var effet = p.GetComponent<EffetMagique>();
        float multiplicateur = effet != null ? effet.MultiplicateurDegats : 1f;
        if (effet != null) effet.Regler(FacteurDifficulte);
        p.Lancer(dir * vitesseSort, Degats * multiplicateur);
    }

    // Visuel provisoire : l'orbe apparaît au-dessus du grimoire et grossit pendant l'annonce.
    void MettreAJourOrbe()
    {
        bool prepare = phase == Phase.Preparation;
        tPreparation = prepare ? tPreparation + Time.deltaTime : 0f;
        if (orbe == null) return;
        if (orbe.gameObject.activeSelf != prepare) orbe.gameObject.SetActive(prepare);
        if (!prepare) return;
        float k = Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque));
        orbe.localScale = tailleOrbe * Mathf.Lerp(0.2f, 1f, k);
    }

    protected override void OnMort()
    {
        if (orbe != null) orbe.gameObject.SetActive(false);
    }
}
