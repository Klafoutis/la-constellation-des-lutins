using UnityEngine;

// Sac à dos qui grossit avec le poids total porté (T21), de façon très exagérée (retour de Roman, 18/12) :
//   - déjà gros à vide, énorme au poids maximum (plus gros que la lutine) ;
//   - courbe en puissance (exposant < 1) : on voit le sac grossir dès les premiers kilos ;
//   - à chaque objet qui alourdit le sac, petit gonflement élastique (« pop ») ;
//   - le sac grossit depuis le dos : le bas de sa face collée au dos reste en place (sa face avant reste
//     collée au dos à toutes les tailles, il pousse vers le haut et vers l'arrière) et penche un peu en arrière en grossissant pour ne pas traverser la tête (retour de Roman : le sac ne
//     doit pas s'écarter du dos).
// Le sac est un objet du modèle accroché à l'os du buste : il suit les animations et le rapetissement de l'esquive.
[RequireComponent(typeof(PlayerStats))]
public class LutinSacADos : MonoBehaviour
{
    [SerializeField] Transform backpack;
    [Tooltip("Vitesse à laquelle le sac change de taille")]
    [SerializeField] float growSpeed = 6f;
    [Tooltip("Durée du gonflement à chaque objet ramassé (temps réel)")]
    [SerializeField] float popDuration = 0.3f;
    [Tooltip("Au poids maximum, le sac penche en arrière de cet angle autour de son appui sur le dos : le bas reste collé, le haut évite la tête (quelques degrés : au-delà, le haut du sac quitte le dos)")]
    [SerializeField] float inclinaisonMax = 8f;

    PlayerStats stats;
    Vector3 baseScale = Vector3.one;
    Vector3 basePosition;
    Quaternion baseRotation;
    Vector3 pointDAppui;        // bas de la face du sac collée au dos, dans le repère du sac
    Vector3 axeLocal = Vector3.right; // axe gauche-droite de la lutine, dans le repère du sac (le Visuel tourne, pas la racine)
    float targetFactor;
    float currentFactor;
    float minFactor, maxFactor;
    float popDepart = -1f;
    bool pret;

    public float Facteur => currentFactor;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        if (backpack == null) return;
        baseScale = backpack.localScale;
        basePosition = backpack.localPosition;
        baseRotation = backpack.localRotation;
        // Point d'appui : milieu du bas de la face avant du sac (côté dos de la lutine).
        var r = backpack.GetComponent<Renderer>();
        if (r != null)
        {
            var b = r.bounds;
            var avant = transform.forward;
            var p = new Vector3(b.center.x, b.min.y, b.center.z) + avant * Vector3.Dot(b.extents, new Vector3(Mathf.Abs(avant.x), Mathf.Abs(avant.y), Mathf.Abs(avant.z)));
            pointDAppui = backpack.InverseTransformPoint(p);
        }
        axeLocal = backpack.InverseTransformDirection(transform.right).normalized;
    }

    void OnEnable() => stats.StatsChanged += Refresh;
    void OnDisable() => stats.StatsChanged -= Refresh;

    void Start()
    {
        Refresh(stats);
        currentFactor = targetFactor;
        pret = true;
        Apply();
    }

    void Refresh(PlayerStats s)
    {
        var settings = s.Settings;
        // Le sac est plein au poids maximum du back-office s'il existe, sinon au poids de référence.
        float full = GameSettings.MaxWeight > 0f ? GameSettings.MaxWeight : settings.backpackFullWeight;
        float t = full > 0f ? Mathf.Clamp01(s.TotalWeight / full) : 0f;
        minFactor = settings.backpackMinScale;
        maxFactor = settings.backpackMaxScale;
        float nouveau = Mathf.Lerp(minFactor, maxFactor, Mathf.Pow(t, Mathf.Max(0.05f, settings.backpackExponent)));
        // Un objet de plus dans le sac : il gonfle (pas au démarrage, ni quand il s'allège).
        if (pret && nouveau > targetFactor + 0.001f) popDepart = Time.unscaledTime;
        targetFactor = nouveau;
    }

    void Update()
    {
        // Temps non mis à l'échelle : le sac grossit aussi pendant le menu de loot (pause).
        currentFactor = Mathf.MoveTowards(currentFactor, targetFactor, growSpeed * Time.unscaledDeltaTime);
    }

    // Après l'animation (le sac est sur l'os du buste).
    void LateUpdate() => Apply();

    float Pop()
    {
        if (popDepart < 0f || stats == null) return 0f;
        float u = (Time.unscaledTime - popDepart) / Mathf.Max(0.01f, popDuration);
        if (u >= 1f) { popDepart = -1f; return 0f; }
        float amplitude = stats.Settings.backpackPop;
        // Gonfle de « amplitude », puis revient en passant un peu en dessous (effet élastique).
        return u < 0.5f ? amplitude * Mathf.Sin(Mathf.PI * u / 0.5f)
                        : -amplitude * 0.25f * Mathf.Sin(Mathf.PI * (u - 0.5f) / 0.5f);
    }

    void Apply()
    {
        if (backpack == null) return;
        float facteur = currentFactor * (1f + Pop());

        // Repère de départ, puis mise à l'échelle autour du point d'appui (qui reste collé au dos).
        backpack.localPosition = basePosition;
        backpack.localRotation = baseRotation;
        backpack.localScale = baseScale;
        Vector3 appui = backpack.TransformPoint(pointDAppui);
        Vector3 axe = backpack.TransformDirection(axeLocal);
        backpack.localScale = baseScale * facteur;
        Vector3 decalage = appui - backpack.TransformPoint(pointDAppui);

        float g = maxFactor > minFactor ? Mathf.Clamp01((currentFactor - minFactor) / (maxFactor - minFactor)) : 0f;

        backpack.position += decalage;

        // Le sac lourd penche en arrière autour de son appui (le bas reste collé au dos, le haut évite la tête).
        if (inclinaisonMax != 0f && g > 0f)
            backpack.RotateAround(appui, axe, -inclinaisonMax * g);
    }
}
