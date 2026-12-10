using UnityEngine;

// Rat de l'arène de paris et de l'élevage (étage 2), gros comme un chien. Immortel : les coups des lutins ne le
// touchent pas (ce n'est pas une cible). États :
// - Combat : face à l'autre rat, animation de combat en boucle (arène, avant l'arrivée des lutins) ;
// - Attente : immobile dans son enclos (élevage) ;
// - Sortie : court jusqu'au trou par lequel il quitte la fosse, y disparaît un instant et ressort par le trou de la
//   salle (AreneRats) ;
// - Chasse : court vers le gobelin vivant le plus proche et le mord régulièrement ;
// - Fuite : quand il n'y a plus de gobelin (salle finie), il retourne au trou par lequel il est entré et disparaît.
// Il n'a pas de collision : il passe entre les gobelins et les lutins. Sa hauteur suit le sol sous lui
// (AreneRats.SolSous) : il bondit pour sortir de la fosse ou y redescendre.
public class RatArene : MonoBehaviour
{
    enum Etat { Combat, Attente, Sortie, Cache, Chasse, Fuite }

    [SerializeField] float vitesse = 4.5f;
    [SerializeField] float vitesseFuite = 6f;
    [SerializeField] float degats = 8f;
    [SerializeField] float intervalleMorsure = 1.3f;
    [Tooltip("Vitesse verticale du bond hors de la fosse (m/s)")]
    [SerializeField] float vitesseBond = 5f;

    Animator animator;
    Renderer[] rendus;
    Etat etat = Etat.Combat;
    AreneRats arene;
    Ennemi cible;
    Vector3 but;
    float minuteur;
    string clip;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        rendus = GetComponentsInChildren<Renderer>();
    }

    public void Combattre(RatArene adversaire)
    {
        if (adversaire != null && adversaire != this) Regarder(adversaire.transform.position);
        Jouer("Combat");
        etat = Etat.Combat;
    }

    public void Attendre()
    {
        Jouer("Attente");
        etat = Etat.Attente;
    }

    // Lâché sur les gobelins : d'abord par le trou de sortie s'il y en a un (fosse de l'arène), sinon directement.
    public void Attaquer(AreneRats a, Vector3? sortie)
    {
        arene = a;
        if (sortie.HasValue)
        {
            but = sortie.Value;
            etat = Etat.Sortie;
            Jouer("Course");
        }
        else etat = Etat.Chasse;
    }

    void Update()
    {
        switch (etat)
        {
            case Etat.Sortie:
                if (Courir(but, vitesse))
                {
                    Montrer(false);
                    etat = Etat.Cache;
                    minuteur = Time.time + Random.Range(0.6f, 1.4f);
                }
                break;

            case Etat.Cache:
                if (Time.time < minuteur) break;
                transform.position = arene.EntreeSalle;
                transform.rotation = arene.SortieTrouSalle;
                Montrer(true);
                etat = Etat.Chasse;
                break;

            case Etat.Chasse:
                cible = arene != null ? arene.GobelinProche(transform.position) : null;
                if (cible == null)
                {
                    if (arene != null) { but = arene.TrouDeDepart; etat = Etat.Fuite; Jouer("Fuite"); }
                    else Jouer("Attente");
                    break;
                }
                var vers = Plat(cible.transform.position - transform.position);
                Regarder(cible.transform.position);
                if (vers.magnitude > 0.6f + cible.Rayon)
                {
                    Jouer("Course");
                    Avancer(vers.normalized * vitesse * Time.deltaTime);
                }
                else if (Time.time >= minuteur)
                {
                    Jouer("Morsure", true);
                    cible.TakeHit(degats, null);
                    minuteur = Time.time + intervalleMorsure;
                }
                break;

            case Etat.Fuite:
                if (Courir(but, vitesseFuite)) Destroy(gameObject);
                break;
        }
    }

    // Court vers un point ; vrai une fois arrivé.
    bool Courir(Vector3 point, float v)
    {
        var reste = Plat(point - transform.position);
        Regarder(point);
        Avancer(reste.normalized * Mathf.Min(reste.magnitude, v * Time.deltaTime));
        return reste.magnitude < 0.3f;
    }

    // Pas horizontal, puis la hauteur rejoint le sol sous le rat : il bondit pour sortir de la fosse ou y sauter.
    // Tant qu'il n'a pas fini de monter, il n'avance presque pas (il ne traverse pas la paroi).
    void Avancer(Vector3 pas)
    {
        var p = transform.position;
        float solApres = arene != null ? arene.SolSous(p + pas * 4f) : p.y;
        if (solApres > p.y + 0.05f) pas *= 0.15f;
        p += pas;
        float sol = arene != null ? arene.SolSous(p) : p.y;
        p.y = Mathf.MoveTowards(p.y, Mathf.Max(sol, solApres), vitesseBond * Time.deltaTime);
        transform.position = p;
    }

    void Montrer(bool oui)
    {
        foreach (var r in rendus) if (r != null) r.enabled = oui;
    }

    void Jouer(string nom, bool relancer = false)
    {
        if (animator == null || (clip == nom && !relancer)) return;
        clip = nom;
        animator.CrossFadeInFixedTime(nom, 0.12f, 0, 0f);
    }

    void Regarder(Vector3 point)
    {
        var d = Plat(point - transform.position);
        if (d.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 540f * Time.deltaTime + (etat == Etat.Combat ? 360f : 0f));
    }

    static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }
}
