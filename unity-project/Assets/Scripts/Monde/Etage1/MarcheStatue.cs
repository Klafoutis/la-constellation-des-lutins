using UnityEngine;

// Étage 1 — démarche des statues ennemies (visuel seulement, posé à côté du script d'ennemi).
// Selon la vitesse au sol : les jambes (pivots à la hanche) balancent en alternance, ou les pieds glissent sous
// la jupe ; le corps monte et descend à chaque pas, se balance d'un pied sur l'autre, se penche en avant et pivote
// un peu des épaules. À l'arrêt, une respiration lente : la statue n'est jamais tout à fait figée.
public class MarcheStatue : MonoBehaviour
{
    public enum Mode { Jambes, PiedsSousJupe }

    [SerializeField] Mode mode = Mode.Jambes;
    [SerializeField] Transform jambeGauche, jambeDroite;
    [Tooltip("Modèle entier (enfant) : rebond, balancement, inclinaison")]
    [SerializeField] Transform corps;

    [Header("Pas")]
    [Tooltip("Longueur d'un pas (m) : fixe la cadence selon la vitesse")]
    [SerializeField] float longueurPas = 0.7f;
    [Tooltip("Balancement des jambes (degrés)")]
    [SerializeField] float amplitudeJambes = 30f;
    [Tooltip("Glissement des pieds sous la jupe (m)")]
    [SerializeField] float glissementPieds = 0.16f;

    [Header("Corps")]
    [SerializeField] float rebond = 0.06f;
    [Tooltip("Balancement d'un pied sur l'autre (degrés)")]
    [SerializeField] float roulis = 4f;
    [Tooltip("Inclinaison vers l'avant en pleine marche (degrés)")]
    [SerializeField] float penche = 6f;
    [Tooltip("Rotation des épaules à chaque pas (degrés)")]
    [SerializeField] float torsion = 5f;
    [Tooltip("Vitesse de pleine marche (unités/s)")]
    [SerializeField] float vitesseMarche = 2.5f;

    // Pose imposée par l'attaque (penché en arrière pour armer, plongé en avant à l'impact), ajoutée à la marche.
    // lacet : rotation du buste autour de la verticale (armer un coup de côté, le suivre).
    float tangagePose, hauteurPose, lacetPose;
    public void Poser(float tangage, float hauteur, float lacet = 0f) { tangagePose = tangage; hauteurPose = hauteur; lacetPose = lacet; }

    CharacterController controleur;
    Quaternion reposG, reposD, reposCorps;
    Vector3 posG, posD, posCorps;
    float phase, allure, graine;

    void Awake()
    {
        controleur = GetComponent<CharacterController>();
        graine = Random.Range(0f, 10f);
        if (jambeGauche != null) { reposG = jambeGauche.localRotation; posG = jambeGauche.localPosition; }
        if (jambeDroite != null) { reposD = jambeDroite.localRotation; posD = jambeDroite.localPosition; }
        if (corps != null) { reposCorps = corps.localRotation; posCorps = corps.localPosition; }
    }

    void LateUpdate()
    {
        Vector3 v = controleur != null && controleur.enabled ? controleur.velocity : Vector3.zero;
        v.y = 0f;
        float vitesse = v.magnitude;
        // Allure lissée : départs et arrêts en douceur, pas d'à-coups de pose.
        allure = Mathf.Lerp(allure, Mathf.Clamp01(vitesse / Mathf.Max(0.1f, vitesseMarche)), 1f - Mathf.Exp(-8f * Time.deltaTime));
        phase += Time.deltaTime * Mathf.Max(vitesse, 0.3f * allure) / Mathf.Max(0.1f, longueurPas) * Mathf.PI;
        float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
        // Avance ou recule par rapport à son regard (le lance-pierre recule en visant).
        float sens = vitesse > 0.05f && Vector3.Dot(v, transform.forward) < -0.2f * vitesse ? -1f : 1f;

        if (mode == Mode.Jambes)
        {
            float a = s * amplitudeJambes * allure * sens;
            if (jambeGauche != null) jambeGauche.localRotation = reposG * Quaternion.Euler(-a, 0f, 0f);
            if (jambeDroite != null) jambeDroite.localRotation = reposD * Quaternion.Euler(a, 0f, 0f);
        }
        else
        {
            float d = s * glissementPieds * allure * sens;
            float levee = 0.035f * allure;
            if (jambeGauche != null) jambeGauche.localPosition = posG + new Vector3(0f, Mathf.Max(0f, c) * levee, d);
            if (jambeDroite != null) jambeDroite.localPosition = posD + new Vector3(0f, Mathf.Max(0f, -c) * levee, -d);
        }

        if (corps == null) return;
        float souffle = Mathf.Sin((Time.time + graine) * 1.6f) * (1f - allure);
        corps.localPosition = posCorps + Vector3.up * (Mathf.Abs(s) * rebond * allure + souffle * 0.012f + hauteurPose);
        corps.localRotation = reposCorps * Quaternion.Euler(penche * allure * sens + souffle * 0.8f + tangagePose, s * torsion * allure + lacetPose, s * roulis * allure);
    }
}
