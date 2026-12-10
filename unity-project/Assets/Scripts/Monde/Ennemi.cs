using System;
using UnityEngine;

// Base des ennemis (T29) : points de vie, déplacement, attaque annoncée, mort.
// Cycle d'une attaque : Approche → Préparation (l'ennemi s'arrête et prend la pose de son coup : le joueur
// voit venir le coup et peut esquiver) → Attaque → Récupération → Approche…
// L'ennemi ne clignote plus avant de frapper : seule sa pose (bouclier levé, élastique tendu…) annonce le coup.
// Les ennemis des étages 1 à 3 (statues, gobelins, lutins steampunk) et le boss héritent de cette classe.
// La vie et les dégâts sont multipliés par GameSettings.Difficulty (back-office).
// Objets bonus : le gel (EtatsEnnemi) ralentit déplacement et attaques ; le pendentif à l'œil
// ralentit les attaques de tous les ennemis (EffetsBonus.RalentissementAttaquesEnnemis).
[RequireComponent(typeof(CharacterController))]
public abstract class Ennemi : MonoBehaviour, IDamageable, ICible
{
    // Ennemis présents dans la scène (ciblage automatique des lutins).
    static readonly System.Collections.Generic.List<Ennemi> tous = new System.Collections.Generic.List<Ennemi>();
    public static System.Collections.Generic.IReadOnlyList<Ennemi> Tous => tous;

    protected enum Phase { Endormi, Approche, Preparation, Attaque, Recuperation, Mort }

    [Header("Vie et dégâts")]
    [SerializeField] protected float vieMax = 40f;
    [SerializeField] protected float degats = 10f;

    [Header("Déplacement")]
    [SerializeField] protected float vitesse = 2.5f;
    [SerializeField] protected float vitesseRotation = 360f;

    [Header("Attaque")]
    [Tooltip("Distance à laquelle l'ennemi s'arrête pour préparer son attaque")]
    [SerializeField] protected float portee = 1.6f;
    [Tooltip("Temps d'annonce avant le coup : c'est le moment d'esquiver")]
    [SerializeField] protected float dureePreparation = 0.6f;
    [SerializeField] protected float dureeRecuperation = 0.8f;

    [Header("Visuel")]
    [Tooltip("Rendu qui flashe en blanc quand l'ennemi est touché")]
    [SerializeField] protected Renderer rendu;
    [SerializeField] float dureeMort = 0.6f;
    // Écrasement : l'ennemi s'aplatit au sol (par défaut). Brisure : statue qui éclate en morceaux de pierre
    // (BrisurePierre). Personnalisée : le script de l'ennemi anime sa propre mort (OnMort), rien n'est écrasé.
    protected enum StyleMort { Ecrasement, Brisure, Personnalisee }
    [SerializeField] StyleMort styleMort = StyleMort.Ecrasement;

    [Header("Coup reçu (repris d'ExemplePF)")]
    [Tooltip("Recul quand un lutin le frappe (unités/s). 0 = ne recule pas (boss)")]
    [SerializeField] protected float forceRecul = 7f;
    [Tooltip("Temps pendant lequel il est sonné après un coup (s). 0 = jamais sonné (boss)")]
    [SerializeField] protected float dureeEtourdi = 0.3f;

    protected CharacterController corps;
    protected PlayerStats cible;
    protected Phase phase = Phase.Endormi;
    protected float vie;
    float minuteur;
    float flashTouche;
    float vitesseVerticale;
    Vector3 recul;
    float etourdiJusqua;
    Vector3 tailleAvantMort;
    Color couleurBase;
    MaterialPropertyBlock bloc;
    protected EtatsEnnemi etats;
    static readonly int CouleurId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
    // Modèles texturés (palette) : le flash passe par l'émission de chaque rendu dont le matériau l'active.
    Renderer[] rendusEmissifs;
    Color[] emissionsBase;
    bool flashAffiche;

    public Salle Salle { get; set; }
    public bool EstMort => phase == Phase.Mort;
    // Réveillé = en combat (les ennemis endormis d'une salle voisine ne sont pas ciblés).
    public bool EstReveille => phase != Phase.Endormi && phase != Phase.Mort;
    public float Rayon => corps != null ? corps.radius * transform.lossyScale.x : 0.5f;
    public float Hauteur => corps != null ? corps.height * transform.lossyScale.y : 1.4f;
    public float Vie => vie;
    public event Action<Ennemi> Mort;
    // Coup encaissé sans mourir (animations des modèles vivants).
    public event Action<Ennemi> Touche;
    // L'attaque part (fin de l'annonce) : animations de lancer des modèles vivants.
    public event Action<Ennemi> AttaqueLancee;
    // Annonce avant le coup (pose d'animation).
    public bool EnAnnonce => phase == Phase.Preparation;
    // Sommeil profond (dortoir de l'étage 2) : le début du combat ne le réveille pas, seul un coup le réveille.
    public bool Dort { get; set; }

    // Difficulté = réglage du back-office × difficulté de l'étage (les étages hauts sont plus durs).
    float facteurDifficulte = 1f;
    protected float Degats => degats * facteurDifficulte;
    // Pour les dégâts propres à un ennemi (contact, poison…) : même difficulté que Degats.
    protected float FacteurDifficulte => facteurDifficulte;
    public EtatsEnnemi Etats => etats;

    // Gel : l'ennemi se déplace moins vite. Pendentif et gel : ses attaques durent plus longtemps.
    protected float MultiplicateurVitesse => etats != null ? etats.MultiplicateurVitesse : 1f;
    protected float MultiplicateurDureeAttaque => (1f + EffetsBonus.RalentissementAttaquesEnnemis) / Mathf.Max(0.1f, MultiplicateurVitesse);

    protected virtual void Awake()
    {
        corps = GetComponent<CharacterController>();
        facteurDifficulte = CalculerDifficulte();
        vie = vieMax * facteurDifficulte;
        if (rendu == null) rendu = GetComponentInChildren<Renderer>();
        if (rendu != null) couleurBase = rendu.sharedMaterial.color;
        bloc = new MaterialPropertyBlock();
        var emissifs = new System.Collections.Generic.List<Renderer>();
        var bases = new System.Collections.Generic.List<Color>();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty(EmissionId) || !m.IsKeywordEnabled("_EMISSION")) continue;
            emissifs.Add(r);
            bases.Add(m.GetColor(EmissionId));
        }
        rendusEmissifs = emissifs.ToArray();
        emissionsBase = bases.ToArray();
        etats = GetComponent<EtatsEnnemi>();
        if (etats == null) etats = gameObject.AddComponent<EtatsEnnemi>();
    }

    protected virtual void OnEnable() => tous.Add(this);
    protected virtual void OnDisable() => tous.Remove(this);

    // Appelé par la salle quand le combat commence.
    public virtual void Reveiller()
    {
        if (Dort) return;
        if (phase == Phase.Endormi) phase = Phase.Approche;
    }

    // La difficulté du back-office arrive du site après le chargement de la scène (ServeurDuJeu) :
    // les ennemis encore endormis la reprennent, leur vie suit le nouveau facteur.
    public static void AppliquerDifficulte()
    {
        foreach (var e in FindObjectsByType<Ennemi>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (e.phase != Phase.Endormi || e.vieMax <= 0f) continue;
            float nouveau = e.CalculerDifficulte();
            if (Mathf.Approximately(nouveau, e.facteurDifficulte)) continue;
            e.vie *= nouveau / e.facteurDifficulte;
            e.facteurDifficulte = nouveau;
        }
    }

    float CalculerDifficulte()
    {
        var etage = GetComponentInParent<Etage>();
        return Mathf.Max(0.1f, GameSettings.Difficulty) * (etage != null ? etage.Difficulte : 1f);
    }

    void Update()
    {
        if (phase == Phase.Mort)
        {
            // L'ennemi s'écrase au sol avant de disparaître.
            minuteur -= Time.deltaTime;
            float k = 1f - Mathf.Clamp01(minuteur / Mathf.Max(0.01f, dureeMort));
            if (styleMort == StyleMort.Ecrasement) transform.localScale = Vector3.Lerp(tailleAvantMort, new Vector3(tailleAvantMort.x * 1.3f, tailleAvantMort.y * 0.05f, tailleAvantMort.z * 1.3f), Mathf.Clamp01(k * 2.5f));
            if (minuteur <= 0f) Destroy(gameObject);
            return;
        }

        MettreAJourCouleur();
        if (phase == Phase.Endormi || Time.deltaTime <= 0f) return;

        cible = PlusProcheVivant();
        Vector3 deplacement = Vector3.zero;

        // Sonné par un coup : il ne fait rien d'autre que reculer.
        if (Time.time >= etourdiJusqua) deplacement = Comportement();

        recul = Vector3.MoveTowards(recul, Vector3.zero, 30f * Time.deltaTime);
        deplacement += recul;

        // Gravité, pour suivre le sol et les marches.
        if (corps.isGrounded && vitesseVerticale < 0f) vitesseVerticale = -2f;
        vitesseVerticale += -25f * Time.deltaTime;
        deplacement.y = vitesseVerticale;
        dernieresCollisions = corps.Move(deplacement * Time.deltaTime);
    }

    // Collisions du dernier déplacement (ex. le boss qui charge s'arrête contre un mur).
    protected CollisionFlags dernieresCollisions;

    // Comportement par défaut : approche → préparation (annonce) → attaque → récupération.
    // Renvoie le déplacement voulu (unités/s). Le boss a son propre comportement.
    protected virtual Vector3 Comportement()
    {
        Vector3 deplacement = Vector3.zero;
        switch (phase)
        {
            case Phase.Approche:
                if (cible == null) break;
                Vector3 vers = Plat(cible.transform.position - transform.position);
                Tourner(vers);
                Vector3 dir = Direction(vers);
                if (dir != Vector3.zero) deplacement = dir * vitesse * MultiplicateurVitesse;
                else if (PeutAttaquer(vers)) Changer(Phase.Preparation, dureePreparation * MultiplicateurDureeAttaque);
                break;

            case Phase.Preparation:
                if (cible != null) Tourner(Plat(cible.transform.position - transform.position));
                if (Ecoule()) { Attaquer(); AttaqueLancee?.Invoke(this); Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque); }
                break;

            case Phase.Recuperation:
                if (Ecoule()) Changer(Phase.Approche, 0f);
                break;
        }
        return deplacement;
    }

    // Coup d'épée d'un lutin : l'ennemi est repoussé et sonné un court instant.
    public void Repousser(Vector3 depuis)
    {
        if (phase == Phase.Mort) return;
        Vector3 away = transform.position - depuis;
        away.y = 0f;
        if (away.sqrMagnitude > 0.001f && forceRecul > 0f) recul = away.normalized * forceRecul;
        if (dureeEtourdi > 0f) etourdiJusqua = Time.time + dureeEtourdi;
    }

    // Chaque type d'ennemi définit son vrai coup (corps à corps, projectile…).
    protected abstract void Attaquer();

    // Par défaut : attaque dès qu'il est à portée. Le tireur ajoute ses propres conditions.
    protected virtual bool PeutAttaquer(Vector3 versCible) => true;

    // Où aller pendant l'approche. Vecteur nul = rester sur place et préparer l'attaque.
    // Par défaut : avancer vers la cible jusqu'à être à portée.
    protected virtual Vector3 Direction(Vector3 versCible) =>
        versCible.magnitude > portee ? versCible.normalized : Vector3.zero;

    public void TakeHit(float damage, PlayerStats attacker) => TakeHit(damage, attacker, NombreDeDegats.CouleurCoup);

    // Boss à plusieurs phases : intouchable pendant une transition, et sa vie ne descend pas sous le seuil
    // de la phase en cours (le coup qui l'y amène déclenche la transition).
    protected virtual bool Invulnerable => false;
    protected virtual float PlancherVie => float.MinValue;

    // Dégâts avec la couleur du chiffre affiché (brûlure orange, astral violet, glace bleue…).
    public void TakeHit(float damage, PlayerStats attacker, Color couleur)
    {
        if (phase == Phase.Mort || damage <= 0f || Invulnerable) return;
        vie = Mathf.Max(vie - damage, PlancherVie);
        NombreDeDegats.Afficher(transform.position + Vector3.up * 1.6f, damage, couleur);
        flashTouche = 0.1f;
        if (phase == Phase.Endormi) phase = Phase.Approche; // frappé avant le début : il se réveille
        if (vie <= 0f) Mourir();
        else Touche?.Invoke(this);
    }

    void Mourir()
    {
        phase = Phase.Mort;
        minuteur = dureeMort;
        OnMort();
        corps.enabled = false;                 // les lutins passent à travers le corps
        tailleAvantMort = transform.localScale; // écrasement (voir Update)
        if (styleMort == StyleMort.Brisure)
        {
            BrisurePierre.Briser(gameObject);
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            minuteur = Mathf.Min(minuteur, 0.1f);
        }
        Mort?.Invoke(this);
    }

    // Appelé au moment de la mort (le boss libère l'étoile).
    protected virtual void OnMort() { }

    protected PlayerStats PlusProcheVivant()
    {
        var m = LutinsManager.Instance;
        if (m == null) return null;
        PlayerStats meilleur = null;
        float d2Min = float.MaxValue;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            float d2 = (p.transform.position - transform.position).sqrMagnitude;
            if (d2 < d2Min) { d2Min = d2; meilleur = p; }
        }
        return meilleur;
    }

    protected void Tourner(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        var voulu = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, voulu, vitesseRotation * Time.deltaTime);
    }

    protected void Changer(Phase nouvelle, float duree)
    {
        phase = nouvelle;
        minuteur = duree;
    }

    protected bool Ecoule()
    {
        minuteur -= Time.deltaTime;
        return minuteur <= 0f;
    }

    protected static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

    // Blesse les lutins vivants dans un disque autour de centre (sauf pendant l'esquive ou juste après un coup).
    // dejaTouches (facultatif) : un lutin déjà dedans n'est pas touché une 2e fois. Vrai si quelqu'un est touché.
    protected bool BlesserLutinsAutour(Vector3 centre, float rayon, float degatsCoup, System.Collections.Generic.HashSet<PlayerStats> dejaTouches = null)
    {
        var m = LutinsManager.Instance;
        if (m == null) return false;
        bool touche = false;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || p.IsInvincible) continue;
            Vector3 d = p.transform.position - centre;
            if (Mathf.Abs(d.y) > Hauteur) continue;
            if (Plat(d).magnitude > rayon + 0.35f) continue; // 0,35 ≈ rayon d'un lutin
            if (dejaTouches != null && !dejaTouches.Add(p)) continue;
            p.TakeDamage(degatsCoup, transform.position);
            touche = true;
        }
        return touche;
    }

    // Flash blanc quand il est touché (plus de clignotement jaune avant ses attaques).
    Color couleurAffichee;
    bool couleurPosee;

    void MettreAJourCouleur()
    {
        flashTouche -= Time.deltaTime;
        bool flash = flashTouche > 0f;
        if (rendusEmissifs != null && flash != flashAffiche)
        {
            flashAffiche = flash;
            for (int i = 0; i < rendusEmissifs.Length; i++)
            {
                var r = rendusEmissifs[i];
                if (r == null) continue;
                r.GetPropertyBlock(bloc);
                bloc.SetColor(EmissionId, flash ? emissionsBase[i] + new Color(0.7f, 0.7f, 0.7f) : emissionsBase[i]);
                r.SetPropertyBlock(bloc);
            }
        }
        if (rendu == null) return;
        Color c = couleurBase;
        if (flashTouche > 0f) c = Color.white;
        // Seulement quand la couleur change (et non à chaque image, pour chaque ennemi même endormi).
        if (couleurPosee && c == couleurAffichee) return;
        couleurPosee = true;
        couleurAffichee = c;
        rendu.GetPropertyBlock(bloc);
        bloc.SetColor(CouleurId, c);
        rendu.SetPropertyBlock(bloc);
    }
}
