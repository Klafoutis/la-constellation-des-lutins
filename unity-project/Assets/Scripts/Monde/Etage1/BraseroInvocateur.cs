using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Étage 1 — salle des braseros : pendant le combat, chaque brasero allumé fait jaillir des élémentaires de feu
// à intervalle régulier. Les lutins doivent le détruire (coups) pour l'éteindre : la salle ne se termine que
// quand tous ses braseros invocateurs sont éteints et tous les ennemis morts.
public class BraseroInvocateur : MonoBehaviour, IDamageable, ICible
{
    [SerializeField] float vieMax = 60f;
    [SerializeField] Ennemi elementaire;
    [Tooltip("Temps entre deux apparitions (s)")]
    [SerializeField] float intervalle = 5f;
    [Tooltip("Premier jaillissement après le début du combat (s)")]
    [SerializeField] float premierDelai = 1.5f;
    [Tooltip("Élémentaires vivants au plus par brasero")]
    [SerializeField] int maxVivants = 2;
    [Tooltip("Modèle du brasero (sa flamme « Feu » s'éteint, il s'affaisse à la destruction)")]
    [SerializeField] Transform modele;
    [SerializeField] Light lumiere;

    Salle salle;
    float vie, prochain;
    bool eteint, demarre;
    readonly List<Ennemi> vivants = new List<Ennemi>();

    public bool Eteint => eteint;
    // Cible du lutin (ciblage automatique) pendant le combat, tant qu'il brûle.
    public bool EstMort => eteint;
    public float Rayon => 0.5f;
    public float Hauteur => 1.1f;
    static readonly Vector2Int[] CasesBrisure = { new Vector2Int(0, 0), new Vector2Int(0, 0), new Vector2Int(3, 0), new Vector2Int(3, 0), new Vector2Int(7, 2) };

    void OnDisable() => Cibles.Retirer(this);

    void Awake()
    {
        vie = vieMax;
    }

    // La salle est ajoutée par le générateur après la pose du décor : on s'y inscrit dès qu'elle existe.
    void Update()
    {
        if (salle == null && !eteint)
        {
            salle = GetComponentInParent<Salle>();
            if (salle != null) salle.AjouterObjectif();
        }
        if (eteint || salle == null || !salle.CombatEnCours || elementaire == null) return;
        if (!demarre) { demarre = true; prochain = Time.time + premierDelai; Cibles.Ajouter(this); }
        vivants.RemoveAll(e => e == null || e.EstMort);
        if (Time.time < prochain || vivants.Count >= maxVivants) return;
        prochain = Time.time + intervalle;
        Vector3 dehors = Random.insideUnitSphere; dehors.y = 0f;
        if (dehors.sqrMagnitude < 0.01f) dehors = Vector3.forward;
        var pos = new Vector3(transform.position.x, salle.transform.position.y, transform.position.z) + dehors.normalized * 1.1f;
        var e = Instantiate(elementaire, pos, Quaternion.LookRotation(dehors.normalized), salle.transform);
        vivants.Add(e);
        salle.AjouterEnnemi(e);
        StartCoroutine(Jaillir(e.transform));
    }

    // L'élémentaire grandit en sortant du feu.
    IEnumerator Jaillir(Transform t)
    {
        Vector3 taille = t.localScale;
        for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / 0.35f)
        {
            t.localScale = taille * Mathf.SmoothStep(0.2f, 1f, k);
            yield return null;
        }
        if (t != null) t.localScale = taille;
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (eteint || damage <= 0f) return;
        vie -= damage;
        NombreDeDegats.Afficher(transform.position + Vector3.up * 1.6f, damage, NombreDeDegats.CouleurCoup);
        if (vie <= 0f) Eteindre();
        else if (modele != null) StartCoroutine(Secousse());
    }

    IEnumerator Secousse()
    {
        Vector3 p = modele.localPosition;
        for (float t = 0f; t < 0.15f; t += Time.deltaTime)
        {
            modele.localPosition = p + Random.insideUnitSphere * 0.05f;
            yield return null;
        }
        modele.localPosition = p;
    }

    void Eteindre()
    {
        eteint = true;
        Cibles.Retirer(this);
        // Il se brise comme les statues, en éclats de fer, de charbon et de braises, et ne bloque plus le passage.
        if (modele != null)
        {
            BrisurePierre.Briser(modele.gameObject, CasesBrisure, 1.1f);
            foreach (var t in modele.GetComponentsInChildren<Transform>(true))
                if (t.name == "Feu") t.gameObject.SetActive(false);
            FumeeEteinte.Creer(modele.position + Vector3.up * 0.9f, 0.8f, 0f);
        }
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
        if (lumiere != null) StartCoroutine(Assombrir());
        if (salle != null) salle.ObjectifAtteint();
    }

    IEnumerator Assombrir()
    {
        var v = lumiere.GetComponent<FlammeVacillante>();
        if (v != null) v.enabled = false;
        float i0 = lumiere.intensity;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            lumiere.intensity = Mathf.Lerp(i0, 0f, t / 0.6f);
            yield return null;
        }
        lumiere.enabled = false;
    }
}
