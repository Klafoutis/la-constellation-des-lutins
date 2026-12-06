using System.Collections.Generic;
using UnityEngine;

// Étage 1 — statue de pierre : une femme armée de deux épées.
// Elle marche vers le lutin le plus proche ; à portée, elle s'arrête et écarte ses deux épées en
// arrière (annonce), puis enchaîne deux coups : épée droite, puis épée gauche, chacune balayant
// devant elle, avec un petit pas en avant à chaque coup. Plus rapide et plus fragile que l'homme au bouclier.
public class StatueDeuxEpees : Ennemi
{
    [Header("Épées")]
    [Tooltip("Pivots des épées (enfants) : la lame part vers l'avant (+Z)")]
    [SerializeField] Transform epeeGauche, epeeDroite;
    [Tooltip("Nombre de coups enchaînés (droite, gauche, droite…)")]
    [SerializeField, Range(1, 4)] int coupsParCombo = 2;
    [Tooltip("Durée du balayage d'une épée (s)")]
    [SerializeField] float dureeCoup = 0.18f;
    [Tooltip("Pause entre deux coups (s)")]
    [SerializeField] float pauseEntreCoups = 0.2f;
    [Tooltip("Distance du centre du coup devant la statue")]
    [SerializeField] float allonge = 0.9f;
    [Tooltip("Rayon de la zone touchée")]
    [SerializeField] float rayonCoup = 0.85f;
    [Tooltip("Petit pas en avant pendant chaque coup (unités/s)")]
    [SerializeField] float elan = 2.5f;

    static readonly Collider[] touches = new Collider[16];
    readonly HashSet<PlayerStats> dejaTouches = new HashSet<PlayerStats>();

    bool enCombo;
    int coup;
    float t;
    Quaternion reposGauche = Quaternion.identity, reposDroite = Quaternion.identity;
    MarcheStatue marche;
    float tPreparation;
    float tangage, hauteur, lacet; // pose du corps, lissée

    void Reset()
    {
        vieMax = 45f;
        degats = 8f;       // par coup d'épée
        vitesse = 3f;
        portee = 1.4f;
        dureePreparation = 0.5f;
        dureeRecuperation = 1f;
        forceRecul = 4f;
        dureeEtourdi = 0.2f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (epeeGauche != null) reposGauche = epeeGauche.localRotation;
        if (epeeDroite != null) reposDroite = epeeDroite.localRotation;
        marche = GetComponent<MarcheStatue>();
    }

    protected override void Attaquer()
    {
        enCombo = true;
        coup = 0;
        DebutCoup();
    }

    protected override Vector3 Comportement()
    {
        Vector3 deplacement;
        if (!enCombo) deplacement = base.Comportement();
        else deplacement = Combo();
        MettreAJourEpees();
        MettreAJourCorps();
        return deplacement;
    }

    Vector3 Combo()
    {
        float m = MultiplicateurDureeAttaque;
        float actif = dureeCoup * m, pause = pauseEntreCoups * m;
        t += Time.deltaTime;

        Vector3 deplacement = Vector3.zero;
        if (t < actif)
        {
            Frapper();
            deplacement = transform.forward * elan * MultiplicateurVitesse;
        }
        else if (cible != null) Tourner(Plat(cible.transform.position - transform.position)); // se replace entre deux coups

        if (t >= actif + pause)
        {
            coup++;
            bool encorePres = cible != null && Plat(cible.transform.position - transform.position).magnitude < portee + 1.2f;
            if (coup < coupsParCombo && encorePres) DebutCoup();
            else
            {
                enCombo = false;
                Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque);
            }
        }
        return deplacement;
    }

    void DebutCoup()
    {
        t = 0f;
        dejaTouches.Clear();
    }

    // Touche pendant tout le balayage, une seule fois par lutin et par coup.
    void Frapper()
    {
        Vector3 centre = transform.position + Vector3.up * 0.8f + transform.forward * allonge;
        int n = Physics.OverlapSphereNonAlloc(centre, rayonCoup, touches, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var lutin = touches[i].GetComponentInParent<PlayerStats>();
            if (lutin == null || lutin.IsDead || !dejaTouches.Add(lutin)) continue;
            lutin.TakeDamage(Degats, transform.position); // ignoré pendant l'esquive
        }
    }

    // Visuel provisoire. Côté : +1 = droite, -1 = gauche.
    // k = 0 : épée écartée en arrière (garde), k = 1 : épée passée devant elle (fin du balayage).
    static Quaternion Balayage(float cote, float k) =>
        Quaternion.Euler(Mathf.Lerp(-30f, 15f, k), cote * Mathf.Lerp(110f, -50f, k), 0f);

    void MettreAJourEpees()
    {
        Quaternion voulueG, voulueD;
        bool direct = false;
        if (enCombo)
        {
            // Coups pairs : épée droite, coups impairs : épée gauche.
            bool droite = coup % 2 == 0;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, dureeCoup * MultiplicateurDureeAttaque));
            Quaternion active = Balayage(droite ? 1f : -1f, k);
            // L'autre épée reste en garde si elle n'a pas encore frappé, sinon reste au bout de son balayage.
            Quaternion autre = Balayage(droite ? -1f : 1f, coup == 0 ? 0f : 1f);
            voulueD = droite ? active : autre;
            voulueG = droite ? autre : active;
            direct = true;
        }
        else if (phase == Phase.Preparation)
        {
            voulueG = Balayage(-1f, 0f);
            voulueD = Balayage(1f, 0f);
        }
        else
        {
            voulueG = reposGauche;
            voulueD = reposDroite;
        }

        float lissage = 1f - Mathf.Exp(-12f * Time.deltaTime);
        if (epeeGauche != null) epeeGauche.localRotation = direct && coup % 2 == 1 ? voulueG : Quaternion.Slerp(epeeGauche.localRotation, voulueG, lissage);
        if (epeeDroite != null) epeeDroite.localRotation = direct && coup % 2 == 0 ? voulueD : Quaternion.Slerp(epeeDroite.localRotation, voulueD, lissage);
    }

    // Le corps porte le geste : en garde, elle se ramasse et tourne le buste du côté de l'épée qui va frapper ;
    // à chaque coup, le buste pivote d'un côté à l'autre en plongeant vers l'avant, puis se redresse pendant la pause.
    void MettreAJourCorps()
    {
        if (marche == null) return;
        float vT = 0f, vH = 0f, vL = 0f, vitesseLissage = 14f;
        tPreparation = phase == Phase.Preparation ? tPreparation + Time.deltaTime : 0f;
        if (enCombo)
        {
            float cote = coup % 2 == 0 ? 1f : -1f; // droite : armé à droite, finit à gauche
            float actif = dureeCoup * MultiplicateurDureeAttaque;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, actif));
            float e = 1f - (1f - k) * (1f - k);
            vL = cote * Mathf.Lerp(28f, -34f, e);
            vT = Mathf.Lerp(-4f, 14f, e);
            vH = -0.07f * Mathf.Sin(e * Mathf.PI * 0.5f);
            vitesseLissage = t < actif ? 40f : 10f;
        }
        else if (phase == Phase.Preparation)
        {
            float k = Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque));
            float e = k * k * (3f - 2f * k);
            vL = 28f * e;   // le premier coup part de la droite
            vT = -6f * e;   // se cambre un peu
            vH = -0.06f * e; // fléchit
            // tremblement de tension en fin d'annonce
            vL += Mathf.Sin(Time.time * 55f) * 1.5f * Mathf.Max(0f, k - 0.6f) / 0.4f;
        }
        float l = 1f - Mathf.Exp(-vitesseLissage * Time.deltaTime);
        tangage = Mathf.Lerp(tangage, vT, l);
        hauteur = Mathf.Lerp(hauteur, vH, l);
        lacet = Mathf.Lerp(lacet, vL, l);
        marche.Poser(tangage, hauteur, lacet);
    }

    protected override void OnMort()
    {
        enCombo = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.8f + transform.forward * allonge, rayonCoup);
    }
}
