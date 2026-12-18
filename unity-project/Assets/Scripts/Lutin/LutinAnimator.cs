using System.Collections.Generic;
using UnityEngine;

// Pont entre le lutin et son Animator (animations de la créa, T53).
// Le code ne connaît pas les animations : il remplit seulement des paramètres.
// La créa peut donc changer les clips et les transitions sans toucher au code.
// Le contrôleur de la lutine (Assets/Animations/Lutin/Lutin.controller) est produit par
// LutinAnimatorTemplate (menu « Lutins > (Re)créer l'Animator Controller du lutin »).
//
// Paramètres lus dans l'Animator (tous facultatifs, un paramètre absent est ignoré) :
//   Vitesse       float   vitesse horizontale réelle, de 0 (arrêt) à 1 (vitesse max à vide)
//   Palier        int     0 = léger, 1 = normal, 2 = lourd (ex. démarche plus lourde)
//   Combo         int     rang du coup dans l'enchaînement : 0, 1, 2 (Coup1, Coup2, Coup3)
//   VitesseCoup   float   à brancher sur le « Speed Multiplier » des états de coup :
//                         le clip dure alors exactement le temps du coup (préparation + coup + récupération)
//   Attaque       trigger coup d'épée (Combo est rempli juste avant)
//   Interaction   trigger ramasser / parler au marchand / prendre l'étoile
//   Esquive       trigger début d'esquive
//   Roulade       bool    vrai = roulade, faux = pas de côté (selon le poids)
//   VitesseEsquive float  à brancher sur le « Speed Multiplier » de l'état d'esquive :
//                         l'animation dure alors exactement le temps de l'esquive
//   Degats        trigger le lutin est touché
//   Mort          bool    vrai tant que le lutin est mort (le réveil se joue quand il repasse à faux)
//   Boire         trigger objet consommable utilisé (potion)
//   Victoire      trigger la partie est gagnée
//
// Quand un Animator est assigné, les visuels provisoires faits par le code
// (balayage de l'épée, lutin couché) sont coupés.
[RequireComponent(typeof(PlayerStats), typeof(LutinController), typeof(LutinAttack))]
public class LutinAnimator : MonoBehaviour
{
    [Tooltip("Animator du modèle 3D du lutin (enfant du prefab). Vide = visuels provisoires.")]
    [SerializeField] Animator animator;
    [Tooltip("Durée du clip d'esquive à vitesse 1 (s), pour caler l'animation sur la durée réelle de l'esquive. " +
             "Remplacée par la durée du clip « Esquive » s'il est dans le contrôleur.")]
    [SerializeField] float dodgeClipLength = 0.5f;

    static readonly int Vitesse = Animator.StringToHash("Vitesse");
    static readonly int Palier = Animator.StringToHash("Palier");
    static readonly int Combo = Animator.StringToHash("Combo");
    static readonly int VitesseCoup = Animator.StringToHash("VitesseCoup");
    static readonly int Attaque = Animator.StringToHash("Attaque");
    static readonly int Interaction = Animator.StringToHash("Interaction");
    static readonly int Esquive = Animator.StringToHash("Esquive");
    static readonly int Roulade = Animator.StringToHash("Roulade");
    static readonly int VitesseEsquive = Animator.StringToHash("VitesseEsquive");
    static readonly int Degats = Animator.StringToHash("Degats");
    static readonly int Mort = Animator.StringToHash("Mort");
    static readonly int Boire = Animator.StringToHash("Boire");
    static readonly int Victoire = Animator.StringToHash("Victoire");

    PlayerStats stats;
    LutinController controller;
    LutinAttack attack;
    readonly HashSet<int> parameters = new HashSet<int>();
    // Durée des clips Coup1, Coup2, Coup3 (0 si absent : vitesse du coup laissée à 1).
    readonly float[] dureesCoups = new float[3];

    public Animator Animator => animator;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        controller = GetComponent<LutinController>();
        attack = GetComponent<LutinAttack>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            // C'est le CharacterController qui déplace le lutin, pas l'animation.
            animator.applyRootMotion = false;
            foreach (var p in animator.parameters) parameters.Add(p.nameHash);
            controller.ProceduralVisuals = false;
            attack.ProceduralVisuals = false;
            LireDureesClips();
        }
    }

    void LireDureesClips()
    {
        var ctrl = animator.runtimeAnimatorController;
        if (ctrl == null) return;
        foreach (var clip in ctrl.animationClips)
        {
            if (clip == null) continue;
            if (clip.name == "Esquive") dodgeClipLength = clip.length;
            else if (clip.name == "Coup1") dureesCoups[0] = clip.length;
            else if (clip.name == "Coup2") dureesCoups[1] = clip.length;
            else if (clip.name == "Coup3") dureesCoups[2] = clip.length;
        }
    }

    void OnEnable()
    {
        controller.Dodged += OnDodged;
        attack.Attacked += OnAttacked;
        attack.Interacted += OnInteracted;
        stats.Damaged += OnDamaged;
        stats.Died += OnDiedOrRevived;
        stats.Revived += OnDiedOrRevived;
        stats.ItemUsed += OnItemUsed;
        GameEvents.RunWon += OnRunWon;
    }

    void OnDisable()
    {
        controller.Dodged -= OnDodged;
        attack.Attacked -= OnAttacked;
        attack.Interacted -= OnInteracted;
        stats.Damaged -= OnDamaged;
        stats.Died -= OnDiedOrRevived;
        stats.Revived -= OnDiedOrRevived;
        stats.ItemUsed -= OnItemUsed;
        GameEvents.RunWon -= OnRunWon;
    }

    void Update()
    {
        if (animator == null) return;
        float max = Mathf.Max(0.01f, stats.Settings.baseSpeed);
        SetFloat(Vitesse, Mathf.Clamp01(controller.CurrentSpeed / max));
        SetInt(Palier, (int)stats.Tier);
    }

    void OnDodged(LutinController c, WeightTier tier)
    {
        SetBool(Roulade, c.DodgeIsRoll);
        if (c.DodgeDuration > 0f) SetFloat(VitesseEsquive, dodgeClipLength / c.DodgeDuration);
        SetTrigger(Esquive);
    }

    void OnAttacked(LutinAttack a)
    {
        int rang = Mathf.Clamp(a.Combo, 0, 2);
        SetInt(Combo, rang);
        float duree = a.DureeCoup;
        SetFloat(VitesseCoup, dureesCoups[rang] > 0f && duree > 0.01f ? dureesCoups[rang] / duree : 1f);
        SetTrigger(Attaque);
    }

    void OnInteracted(LutinAttack _) => SetTrigger(Interaction);
    void OnDamaged(PlayerStats _, float __) => SetTrigger(Degats);
    void OnDiedOrRevived(PlayerStats s) => SetBool(Mort, s.IsDead);
    void OnItemUsed(PlayerStats s, ItemData _) { if (!s.IsDead) SetTrigger(Boire); }
    void OnRunWon() { if (!stats.IsDead) SetTrigger(Victoire); }

    // Les paramètres absents de l'Animator sont ignorés (pas d'avertissement dans la console).
    void SetFloat(int id, float v) { if (animator != null && parameters.Contains(id)) animator.SetFloat(id, v); }
    void SetInt(int id, int v) { if (animator != null && parameters.Contains(id)) animator.SetInteger(id, v); }
    void SetBool(int id, bool v) { if (animator != null && parameters.Contains(id)) animator.SetBool(id, v); }
    void SetTrigger(int id) { if (animator != null && parameters.Contains(id)) animator.SetTrigger(id); }
}
