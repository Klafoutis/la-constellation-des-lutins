using UnityEngine;

// Base commune des boss : barre de vie en bas de l'écran (HudJeu), nom affiché au-dessus, plus de vie à deux.
// Boss (gardien générique) et BossEtage1 (dragon de pierre puis magicien) en héritent.
public abstract class BossBase : Ennemi
{
    [Header("Boss")]
    [Tooltip("Vie multipliée par cette valeur quand deux lutins jouent")]
    [SerializeField] protected float bonusVieDuo = 1.4f;
    [Tooltip("Nom affiché au-dessus de la barre de vie")]
    [SerializeField] protected string nomAffiche = "Gardien de l'étoile";

    protected float vieDepart;

    public static BossBase Actuel { get; private set; }
    public float Vie01 => vieDepart > 0f ? Mathf.Clamp01(vie / vieDepart) : 0f;
    public virtual string NomAffiche => nomAffiche;
    // Vrai : les lutins le visent toujours, sauf si un autre ennemi est à leur portée (LutinAttack).
    public virtual bool CiblePrioritaire => false;

    protected override void Awake()
    {
        base.Awake();
        vieDepart = vie;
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

    protected virtual void OnDestroy()
    {
        if (Actuel == this) Actuel = null;
    }
}
