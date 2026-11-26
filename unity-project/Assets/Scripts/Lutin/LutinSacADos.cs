using UnityEngine;

// Sac à dos qui grossit avec le poids (T21). Le modèle définitif sera fourni par la créa :
// il suffit de le placer comme enfant et de l'assigner dans « backpack ».
[RequireComponent(typeof(PlayerStats))]
public class LutinSacADos : MonoBehaviour
{
    [SerializeField] Transform backpack;
    [Tooltip("Vitesse à laquelle le sac change de taille")]
    [SerializeField] float growSpeed = 6f;

    PlayerStats stats;
    Vector3 baseScale = Vector3.one;
    float targetFactor;
    float currentFactor;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        if (backpack != null) baseScale = backpack.localScale;
    }

    void OnEnable() => stats.StatsChanged += Refresh;
    void OnDisable() => stats.StatsChanged -= Refresh;

    void Start()
    {
        Refresh(stats);
        currentFactor = targetFactor;
        Apply();
    }

    void Refresh(PlayerStats s)
    {
        var settings = s.Settings;
        // Le sac est plein au poids maximum du back-office s'il existe, sinon au poids de référence.
        float full = GameSettings.MaxWeight > 0f ? GameSettings.MaxWeight : settings.backpackFullWeight;
        float t = full > 0f ? Mathf.Clamp01(s.TotalWeight / full) : 0f;
        targetFactor = Mathf.Lerp(settings.backpackMinScale, settings.backpackMaxScale, t);
    }

    void Update()
    {
        // Temps non mis à l'échelle : le sac grossit aussi pendant le menu de loot (pause).
        currentFactor = Mathf.MoveTowards(currentFactor, targetFactor, growSpeed * Time.unscaledDeltaTime);
        Apply();
    }

    void Apply()
    {
        if (backpack != null) backpack.localScale = baseScale * currentFactor;
    }
}
