using System;
using UnityEngine;

// Base des ennemis (T29) : points de vie, déplacement, attaque annoncée, mort.
// Cycle d'une attaque : Approche → Préparation (l'ennemi s'arrête et clignote : le joueur voit
// venir le coup et peut esquiver) → Attaque → Récupération → Approche…
// Les deux types de l'étage 1 (corps à corps, à distance) héritent de cette classe.
// La vie et les dégâts sont multipliés par GameSettings.Difficulty (back-office).
[RequireComponent(typeof(CharacterController))]
public abstract class Ennemi : MonoBehaviour, IDamageable
{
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
    [Tooltip("Rendu qui clignote pendant la préparation et quand l'ennemi est touché")]
    [SerializeField] protected Renderer rendu;
    [SerializeField] Color couleurPreparation = new Color(1f, 0.85f, 0.2f);
    [SerializeField] float dureeMort = 0.6f;

    protected CharacterController corps;
    protected PlayerStats cible;
    protected Phase phase = Phase.Endormi;
    protected float vie;
    float minuteur;
    float flashTouche;
    float vitesseVerticale;
    Color couleurBase;
    MaterialPropertyBlock bloc;
    static readonly int CouleurId = Shader.PropertyToID("_Color");

    public Salle Salle { get; set; }
    public bool EstMort => phase == Phase.Mort;
    public float Vie => vie;
    public event Action<Ennemi> Mort;

    // Difficulté = réglage du back-office × difficulté de l'étage (les étages hauts sont plus durs).
    float facteurDifficulte = 1f;
    protected float Degats => degats * facteurDifficulte;

    protected virtual void Awake()
    {
        corps = GetComponent<CharacterController>();
        var etage = GetComponentInParent<Etage>();
        facteurDifficulte = Mathf.Max(0.1f, GameSettings.Difficulty) * (etage != null ? etage.Difficulte : 1f);
        vie = vieMax * facteurDifficulte;
        if (rendu == null) rendu = GetComponentInChildren<Renderer>();
        if (rendu != null) couleurBase = rendu.sharedMaterial.color;
        bloc = new MaterialPropertyBlock();
    }

    // Appelé par la salle quand le combat commence.
    public void Reveiller()
    {
        if (phase == Phase.Endormi) phase = Phase.Approche;
    }

    void Update()
    {
        if (phase == Phase.Mort)
        {
            minuteur -= Time.deltaTime;
            if (minuteur <= 0f) Destroy(gameObject);
            return;
        }

        MettreAJourCouleur();
        if (phase == Phase.Endormi || Time.deltaTime <= 0f) return;

        cible = PlusProcheVivant();
        Vector3 deplacement = Vector3.zero;

        switch (phase)
        {
            case Phase.Approche:
                if (cible == null) break;
                Vector3 vers = Plat(cible.transform.position - transform.position);
                Tourner(vers);
                Vector3 dir = Direction(vers);
                if (dir != Vector3.zero) deplacement = dir * vitesse;
                else if (PeutAttaquer(vers)) Changer(Phase.Preparation, dureePreparation);
                break;

            case Phase.Preparation:
                if (cible != null) Tourner(Plat(cible.transform.position - transform.position));
                if (Ecoule()) { Attaquer(); Changer(Phase.Recuperation, dureeRecuperation); }
                break;

            case Phase.Recuperation:
                if (Ecoule()) Changer(Phase.Approche, 0f);
                break;
        }

        // Gravité, pour suivre le sol et les marches.
        if (corps.isGrounded && vitesseVerticale < 0f) vitesseVerticale = -2f;
        vitesseVerticale += -25f * Time.deltaTime;
        deplacement.y = vitesseVerticale;
        corps.Move(deplacement * Time.deltaTime);
    }

    // Chaque type d'ennemi définit son vrai coup (corps à corps, projectile…).
    protected abstract void Attaquer();

    // Par défaut : attaque dès qu'il est à portée. Le tireur ajoute ses propres conditions.
    protected virtual bool PeutAttaquer(Vector3 versCible) => true;

    // Où aller pendant l'approche. Vecteur nul = rester sur place et préparer l'attaque.
    // Par défaut : avancer vers la cible jusqu'à être à portée.
    protected virtual Vector3 Direction(Vector3 versCible) =>
        versCible.magnitude > portee ? versCible.normalized : Vector3.zero;

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (phase == Phase.Mort) return;
        vie -= damage;
        flashTouche = 0.1f;
        if (phase == Phase.Endormi) phase = Phase.Approche; // frappé avant le début : il se réveille
        if (vie <= 0f) Mourir();
    }

    void Mourir()
    {
        phase = Phase.Mort;
        minuteur = dureeMort;
        corps.enabled = false;                 // les lutins passent à travers le corps
        transform.localScale *= 0.8f;          // visuel provisoire : l'ennemi s'affaisse
        Mort?.Invoke(this);
    }

    PlayerStats PlusProcheVivant()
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

    void Changer(Phase nouvelle, float duree)
    {
        phase = nouvelle;
        minuteur = duree;
    }

    bool Ecoule()
    {
        minuteur -= Time.deltaTime;
        return minuteur <= 0f;
    }

    protected static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

    // Clignote en jaune pendant la préparation, en blanc quand il est touché.
    void MettreAJourCouleur()
    {
        if (rendu == null) return;
        flashTouche -= Time.deltaTime;
        Color c = couleurBase;
        if (flashTouche > 0f) c = Color.white;
        else if (phase == Phase.Preparation && Mathf.Repeat(Time.time * 10f, 1f) < 0.5f) c = couleurPreparation;
        rendu.GetPropertyBlock(bloc);
        bloc.SetColor(CouleurId, c);
        rendu.SetPropertyBlock(bloc);
    }
}
