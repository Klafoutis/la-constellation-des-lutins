using UnityEngine;

// Gardien de l'étage (repris du prototype ExemplePF). Trois attaques annoncées :
//   - écrasement : un disque grandit au sol autour de lui, puis il retombe (dégâts dans le disque) ;
//   - charge : une ligne au sol montre la direction, puis il fonce ; contre un mur, il reste sonné (moment pour taper) ;
//   - anneau : il lance des projectiles tout autour de lui.
// Sous 50 % de vie, il accélère et enchaîne deux anneaux. Plus de vie à deux joueurs.
// À sa mort, l'étoile de l'étage descend (Etoile.Liberer).
public class Boss : Ennemi
{
    enum Etat { Attente, Ecrasement, PrepCharge, Charge, Anneau, Repos }

    [Header("Boss")]
    [SerializeField] Etoile etoile;
    [Tooltip("Où l'étoile descend à la mort du boss (coordonnées monde)")]
    [SerializeField] Vector3 pointEtoile;
    [SerializeField] float rayonEcrasement = 4.5f;
    [SerializeField] float vitesseCharge = 15f;
    [SerializeField] float degatsEcrasement = 20f;
    [SerializeField] float degatsCharge = 20f;
    [SerializeField] float degatsProjectile = 10f;
    [SerializeField] Projectile projectile;
    [Tooltip("Vie multipliée par cette valeur quand deux lutins jouent")]
    [SerializeField] float bonusVieDuo = 1.4f;
    [Tooltip("Visuel qui saute pendant l'écrasement (enfant)")]
    [SerializeField] Transform visuel;

    Etat etat = Etat.Attente;
    float t, dureeRepos;
    Vector3 dirCharge;
    bool chargeTouche;
    int anneauxRestants;
    Transform disque, ligne;
    float vieDepart;

    public static Boss Actuel { get; private set; }
    public float Vie01 => vieDepart > 0f ? Mathf.Clamp01(vie / vieDepart) : 0f;
    bool Phase2 => vie <= vieDepart * 0.5f;
    float Acceleration => Phase2 ? 1.3f : 1f;
    protected override bool EnAlerte => etat == Etat.Ecrasement || etat == Etat.PrepCharge || etat == Etat.Anneau;

    void Reset()
    {
        vieMax = 400f;
        degats = 20f;
        vitesse = 2.5f;
        forceRecul = 0.5f;
        dureeEtourdi = 0f;
    }

    protected override void Awake()
    {
        base.Awake();
        vieDepart = vie;
        disque = Marqueur(PrimitiveType.Cylinder, "Annonce écrasement");
        ligne = Marqueur(PrimitiveType.Cube, "Annonce charge");
        ligne.localScale = new Vector3(1.6f, 0.02f, 9f);
        ligne.localPosition = new Vector3(0f, 0.03f, 4.5f);
    }

    Transform Marqueur(PrimitiveType forme, string nom)
    {
        var go = GameObject.CreatePrimitive(forme);
        go.name = nom;
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        var r = go.GetComponent<Renderer>();
        r.material.color = new Color(0.75f, 0.15f, 0.12f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.SetActive(false);
        return go.transform;
    }

    public override void Reveiller()
    {
        if (EstReveille) return;
        var m = LutinsManager.Instance;
        if (m != null && m.IsDuo) vie *= bonusVieDuo;
        vieDepart = vie;
        Actuel = this;
        base.Reveiller();
    }

    void OnDestroy()
    {
        if (Actuel == this) Actuel = null;
    }

    protected override void OnMort()
    {
        disque.gameObject.SetActive(false);
        ligne.gameObject.SetActive(false);
        LutinCamera.Shake(0.8f);
        if (etoile != null) etoile.Liberer(pointEtoile);
    }

    // Le pendentif à l'œil ralentit aussi le boss ; le gel ralentit ses déplacements.
    float Ralenti => (1f + EffetsBonus.RalentissementAttaquesEnnemis) / Mathf.Max(0.1f, MultiplicateurVitesse);

    protected override Vector3 Comportement()
    {
        if (cible == null) return Vector3.zero;
        Vector3 vers = Plat(cible.transform.position - transform.position);
        float dist = vers.magnitude;
        t += Time.deltaTime / Ralenti;

        switch (etat)
        {
            case Etat.Attente:
                Tourner(vers);
                if (t > (Phase2 ? 0.7f : 1.2f))
                {
                    t = 0f;
                    float r = Random.value;
                    if (dist < rayonEcrasement + 0.5f) Debut(Etat.Ecrasement);
                    else if (r < (Phase2 ? 0.45f : 0.6f)) Debut(Etat.PrepCharge);
                    else { anneauxRestants = Phase2 ? 2 : 1; Debut(Etat.Anneau); }
                    return Vector3.zero;
                }
                return dist > 3.5f ? vers.normalized * vitesse * Acceleration * MultiplicateurVitesse : Vector3.zero;

            case Etat.Ecrasement:
            {
                float d = Phase2 ? 0.75f : 0.95f;
                float k = Mathf.Clamp01(t / d);
                disque.localScale = new Vector3(2f * rayonEcrasement * k, 0.01f, 2f * rayonEcrasement * k);
                if (visuel != null) visuel.localPosition = Vector3.up * Mathf.Sin(k * Mathf.PI * 0.5f) * 1.3f;
                if (t >= d)
                {
                    ToucherLutins(transform.position, rayonEcrasement, degatsEcrasement);
                    LutinCamera.Shake(0.6f);
                    HitStop.Declencher(0.08f);
                    Repos(0.9f);
                }
                return Vector3.zero;
            }

            case Etat.PrepCharge:
                Tourner(vers);
                if (t >= 0.8f / Acceleration)
                {
                    dirCharge = transform.forward;
                    chargeTouche = false;
                    ligne.gameObject.SetActive(false);
                    etat = Etat.Charge;
                    t = 0f;
                }
                return Vector3.zero;

            case Etat.Charge:
            {
                if (!chargeTouche) chargeTouche = ToucherLutins(transform.position + dirCharge, 1.8f, degatsCharge);
                bool mur = (dernieresCollisions & CollisionFlags.Sides) != 0 && t > 0.12f;
                if (mur) { LutinCamera.Shake(0.5f); Repos(1.4f); return Vector3.zero; } // fenêtre pour taper
                if (t > 1.1f) { Repos(0.8f); return Vector3.zero; }
                return dirCharge * vitesseCharge * Acceleration / Ralenti;
            }

            case Etat.Anneau:
                if (t >= 0.6f)
                {
                    TirerAnneau(Phase2 ? 16 : 12, anneauxRestants % 2 == 0 ? 0f : 11f);
                    anneauxRestants--;
                    if (anneauxRestants > 0) t = 0.3f;
                    else Repos(0.9f);
                }
                return Vector3.zero;

            default:
                if (t >= dureeRepos) { etat = Etat.Attente; t = 0f; }
                return Vector3.zero;
        }
    }

    // Le boss n'utilise pas l'attaque de base (voir Comportement).
    protected override void Attaquer() { }

    void Debut(Etat e)
    {
        etat = e;
        t = 0f;
        if (e == Etat.Ecrasement)
        {
            disque.localScale = new Vector3(0.1f, 0.01f, 0.1f);
            disque.gameObject.SetActive(true);
        }
        if (e == Etat.PrepCharge) ligne.gameObject.SetActive(true);
    }

    void Repos(float duree)
    {
        etat = Etat.Repos;
        t = 0f;
        dureeRepos = duree;
        disque.gameObject.SetActive(false);
        ligne.gameObject.SetActive(false);
        if (visuel != null) visuel.localPosition = Vector3.zero;
    }

    bool ToucherLutins(Vector3 centre, float rayon, float degatsCoup)
    {
        var m = LutinsManager.Instance;
        if (m == null) return false;
        bool touche = false;
        float d = degatsCoup * Mathf.Max(0.1f, GameSettings.Difficulty);
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            if (Plat(p.transform.position - centre).magnitude > rayon + 0.35f) continue;
            if (p.IsInvincible) continue; // esquivé
            p.TakeDamage(d, transform.position);
            touche = true;
        }
        return touche;
    }

    void TirerAnneau(int nombre, float decalage)
    {
        if (projectile == null) return;
        float d = degatsProjectile * Mathf.Max(0.1f, GameSettings.Difficulty);
        for (int i = 0; i < nombre; i++)
        {
            float a = (i * 360f / nombre + decalage) * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var p = Instantiate(projectile, transform.position + Vector3.up * 1.2f + dir * 1.9f, Quaternion.identity);
            p.Lancer(dir * 6f * Acceleration / Ralenti, d);
        }
    }
}
