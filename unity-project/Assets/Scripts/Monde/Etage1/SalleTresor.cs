using System.Collections;
using UnityEngine;

// Salle du trésor du dragon (étage 1, salle du boss ; retour de Roman du 14/12).
// - À l'arrivée la salle est plongée dans le noir (salle « sombre » : ni torches ni lumières d'habillage) ; seule
//   l'étoile dans le poitrail du dragon endormi éclaire un peu l'or autour de lui.
// - Allumer() (appelé par le boss à son réveil) : les chandeliers flottants s'allument un par un.
// - Les chandeliers sont imaginaires (Roman, 14/12) : on ne voit que leur lumière, qui oscille un peu.
// - Quand la barrière de l'escalier s'ouvre (étoile prise), les deux battants de la grande porte pivotent vers
//   la salle et découvrent l'immense escalier.
public class SalleTresor : MonoBehaviour
{
    [Tooltip("Chandeliers flottants : chacun a un enfant « Flammes » et une Light (éteints au départ)")]
    [SerializeField] Transform[] lustres = new Transform[0];
    [SerializeField] float ecartAllumage = 0.22f;
    [SerializeField] float flottement = 0.08f;
    [Tooltip("Lueur dorée de l'étoile du dragon endormi (seule lumière dans le noir), éteinte quand les chandeliers s'allument")]
    [SerializeField] Light lueur;

    [Header("Grande porte")]
    [SerializeField] Transform battantG, battantD;
    [Tooltip("Barrière (invisible) de l'escalier : la porte s'ouvre avec elle")]
    [SerializeField] Porte barriere;
    [SerializeField] float angleOuverture = 100f, dureeOuverture = 2.6f;

    Light[] lumieres;
    float[] intensites;
    GameObject[] flammes;
    Vector3[] positions;
    bool allumee;
    float ouverture;

    public bool Allumee => allumee;

    // Hauteur du lit d'or (pour poser les annonces d'attaque dessus) : grille de 0,5 m tirée du maillage du lit.
    [SerializeField] MeshFilter litOr;
    const float PasOr = 0.5f, DemiOr = 12f;
    float[,] grilleOr;
    static readonly System.Collections.Generic.List<SalleTresor> salles = new System.Collections.Generic.List<SalleTresor>();
    public static bool IlYADeLOr => salles.Count > 0;

    void OnEnable() { if (!salles.Contains(this)) salles.Add(this); }
    void OnDestroy() { salles.Remove(this); }

    void PreparerOr()
    {
        if (litOr == null || litOr.sharedMesh == null || !litOr.sharedMesh.isReadable) return;
        int n = Mathf.RoundToInt(DemiOr * 2f / PasOr) + 1;
        grilleOr = new float[n, n];
        foreach (var v in litOr.sharedMesh.vertices)
        {
            var l = transform.InverseTransformPoint(litOr.transform.TransformPoint(v));
            int i = Mathf.RoundToInt((l.x + DemiOr) / PasOr), k = Mathf.RoundToInt((l.z + DemiOr) / PasOr);
            if (i < 0 || k < 0 || i >= n || k >= n) continue;
            grilleOr[i, k] = Mathf.Max(grilleOr[i, k], l.y);
        }
    }

    // Hauteur (monde) de l'or au point donné, -infini hors de l'or.
    public static float HauteurOr(Vector3 monde)
    {
        foreach (var s in salles)
        {
            if (s == null || s.grilleOr == null) continue;
            var l = s.transform.InverseTransformPoint(monde);
            float fx = (l.x + DemiOr) / PasOr, fz = (l.z + DemiOr) / PasOr;
            int n = s.grilleOr.GetLength(0);
            if (fx < 0f || fz < 0f || fx > n - 1 || fz > n - 1) continue;
            int i = Mathf.Min((int)fx, n - 2), k = Mathf.Min((int)fz, n - 2);
            float u = fx - i, w = fz - k;
            float h = Mathf.Lerp(Mathf.Lerp(s.grilleOr[i, k], s.grilleOr[i + 1, k], u), Mathf.Lerp(s.grilleOr[i, k + 1], s.grilleOr[i + 1, k + 1], u), w);
            if (h <= 0.02f) return float.NegativeInfinity;
            return s.transform.position.y + h;
        }
        return float.NegativeInfinity;
    }

    // Obscurité : quand un lutin approche, la lumière d'ambiance et le soleil de la scène baissent (salle plongée
    // dans le noir) ; ils reviennent quand les chandeliers s'allument. Réglages d'origine rendus à la fin.
    [Header("Obscurité")]
    [SerializeField] float noirAmbiance = 0.18f;
    [SerializeField] float ambianceAllumee = 0.45f;
    [SerializeField] float approche = 5f;
    Color ciel0, horizon0, sol0;
    Light soleil;
    float soleil0, lumiere = 1f;
    bool memorise;
    ModeleSalle modele;

    bool LutinProche()
    {
        var m = LutinsManager.Instance;
        if (m == null || modele == null || modele.Rectangles.Length == 0) return false;
        var r = modele.Rectangles[0];
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            var l = transform.InverseTransformPoint(p.transform.position);
            if (l.x > r.xMin - approche && l.x < r.xMax + approche && l.z > r.yMin - approche && l.z < r.yMax + approche) return true;
        }
        return false;
    }

    void Obscurite()
    {
        // Allumée : l'ambiance reste basse pour que la lumière vienne surtout des chandeliers.
        float cible = !LutinProche() ? 1f : allumee ? ambianceAllumee : noirAmbiance;
        if (Mathf.Approximately(lumiere, cible)) return;
        if (!memorise)
        {
            memorise = true;
            ciel0 = RenderSettings.ambientSkyColor; horizon0 = RenderSettings.ambientEquatorColor; sol0 = RenderSettings.ambientGroundColor;
            soleil = RenderSettings.sun;
            if (soleil == null) foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { soleil = l; break; }
            if (soleil != null) soleil0 = soleil.intensity;
        }
        lumiere = Mathf.MoveTowards(lumiere, cible, Time.deltaTime / (allumee ? 2.2f : 1.2f));
        Appliquer(lumiere);
    }

    void Appliquer(float k)
    {
        RenderSettings.ambientSkyColor = ciel0 * k; RenderSettings.ambientEquatorColor = horizon0 * k; RenderSettings.ambientGroundColor = sol0 * k;
        RenderSettings.ambientLight = ciel0 * k;
        if (soleil != null) soleil.intensity = soleil0 * k;
    }

    void OnDisable() { if (memorise && lumiere < 1f) { lumiere = 1f; Appliquer(1f); } }

    void Awake()
    {
        modele = GetComponent<ModeleSalle>();
        PreparerOr();
        int n = lustres.Length;
        lumieres = new Light[n]; intensites = new float[n]; flammes = new GameObject[n]; positions = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (lustres[i] == null) continue;
            positions[i] = lustres[i].localPosition;
            lumieres[i] = lustres[i].GetComponentInChildren<Light>(true);
            if (lumieres[i] != null) { intensites[i] = lumieres[i].intensity; lumieres[i].enabled = false; }
            var f = lustres[i].Find("Flammes") ?? Chercher(lustres[i], "Flammes");
            if (f != null) { flammes[i] = f.gameObject; f.gameObject.SetActive(false); }
        }
    }

    static Transform Chercher(Transform t, string nom)
    {
        foreach (var e in t.GetComponentsInChildren<Transform>(true)) if (e.name == nom) return e;
        return null;
    }

    // Le dragon se réveille : les chandeliers s'allument un par un, du plus proche de lui au plus loin.
    public void Allumer(Vector3 depuis)
    {
        if (allumee) return;
        allumee = true;
        StartCoroutine(Allumage(depuis));
    }

    IEnumerator Allumage(Vector3 depuis)
    {
        var ordre = new int[lustres.Length];
        for (int i = 0; i < ordre.Length; i++) ordre[i] = i;
        System.Array.Sort(ordre, (a, b) => Distance(a, depuis).CompareTo(Distance(b, depuis)));
        if (lueur != null) StartCoroutine(Eteindre(lueur, 1.5f));
        foreach (int i in ordre)
        {
            if (lustres[i] == null) continue;
            if (flammes[i] != null) flammes[i].SetActive(true);
            if (lumieres[i] != null) StartCoroutine(Monter(lumieres[i], intensites[i]));
            yield return new WaitForSeconds(ecartAllumage);
        }
    }

    float Distance(int i, Vector3 p) => lustres[i] != null ? (lustres[i].position - p).sqrMagnitude : float.MaxValue;

    static IEnumerator Eteindre(Light l, float duree)
    {
        float depart = l.intensity;
        for (float k = 0f; k < 1f; k += Time.deltaTime / duree) { l.intensity = depart * (1f - k); yield return null; }
        l.enabled = false;
    }

    static IEnumerator Monter(Light l, float cible)
    {
        l.enabled = true;
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.5f)
        {
            // petite flamme qui prend : un éclat, puis l'intensité voulue
            l.intensity = cible * (k < 0.3f ? k / 0.3f * 1.4f : Mathf.Lerp(1.4f, 1f, (k - 0.3f) / 0.7f));
            yield return null;
        }
        l.intensity = cible;
    }

    void Update()
    {
        Obscurite();
        float t = Time.time;
        for (int i = 0; i < lustres.Length; i++)
        {
            if (lustres[i] == null) continue;
            lustres[i].localPosition = positions[i] + Vector3.up * (Mathf.Sin(t * 0.7f + i * 1.7f) * flottement);
            lustres[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.5f + i) * 2f, t * 4f + i * 40f, Mathf.Cos(t * 0.6f + i) * 2f);
            // les flammes vacillent
            if (allumee && lumieres[i] != null && lumieres[i].enabled)
                lumieres[i].intensity = intensites[i] * (0.92f + 0.08f * Mathf.PerlinNoise(t * 3f, i * 3.3f));
        }

        // Grande porte : suit la barrière de l'escalier.
        float cible = barriere != null && barriere.EstOuverte ? 1f : 0f;
        if (Mathf.Approximately(ouverture, cible)) return;
        if (cible > ouverture && ouverture == 0f) LutinCamera.Shake(0.35f);
        ouverture = Mathf.MoveTowards(ouverture, cible, Time.deltaTime / dureeOuverture);
        float o = Mathf.SmoothStep(0f, 1f, ouverture);
        // Roman (14/12) : les battants s'ouvrent vers la salle (pas sur l'escalier), le long des montagnes d'or.
        if (battantG != null) battantG.localRotation = Quaternion.Euler(0f, angleOuverture * o, 0f);
        if (battantD != null) battantD.localRotation = Quaternion.Euler(0f, -angleOuverture * o, 0f);
    }
}
