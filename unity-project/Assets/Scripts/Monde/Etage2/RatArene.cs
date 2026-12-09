using UnityEngine;

// Rat de l'arène de paris (étage 2), gros comme un chien. États :
// - Combat : face à l'autre rat, animation de combat en boucle (avant l'arrivée des lutins) ;
// - Chasse : court vers le gobelin vivant le plus proche et le mord (Morsure) régulièrement ;
// - Fuite : file ventre à terre jusqu'au trou de souris et y disparaît ;
// - Mort : un coup de lutin suffit (pas de chiffre), il tombe sur le flanc puis s'efface.
// Il n'a pas de collision : il passe entre les gobelins et les lutins.
public class RatArene : MonoBehaviour, IDamageable
{
    enum Etat { Combat, Attente, Chasse, Morsure, Fuite, Mort }

    [SerializeField] float vitesse = 4.5f;
    [SerializeField] float vitesseFuite = 6f;
    [SerializeField] float degats = 8f;
    [SerializeField] float intervalleMorsure = 1.3f;

    Animator animator;
    Etat etat = Etat.Combat;
    AreneRats arene;
    Ennemi cible;
    Vector3 sortie;
    float minuteur;
    string clip;

    void Awake() => animator = GetComponentInChildren<Animator>();

    public void Combattre(RatArene adversaire)
    {
        if (adversaire != null && adversaire != this) Regarder(adversaire.transform.position);
        Jouer("Combat");
        etat = Etat.Combat;
    }

    public void Attaquer(AreneRats a)
    {
        if (etat == Etat.Mort) return;
        arene = a;
        etat = Etat.Chasse;
    }

    public void Fuir(Vector3 versTrou)
    {
        if (etat == Etat.Mort) return;
        sortie = versTrou;
        etat = Etat.Fuite;
        Jouer("Fuite");
    }

    public void TakeHit(float damage, PlayerStats attacker)
    {
        if (etat == Etat.Mort || damage <= 0f) return;
        etat = Etat.Mort;
        Jouer("Mort");
        minuteur = 1.8f;
    }

    void Update()
    {
        switch (etat)
        {
            case Etat.Chasse:
                cible = arene != null ? arene.GobelinProche(transform.position) : null;
                if (cible == null) { Jouer("Attente"); break; }
                var vers = Plat(cible.transform.position - transform.position);
                Regarder(cible.transform.position);
                if (vers.magnitude > 0.6f + cible.Rayon)
                {
                    Jouer("Course");
                    transform.position += vers.normalized * vitesse * Time.deltaTime;
                }
                else if (Time.time >= minuteur)
                {
                    Jouer("Morsure", true);
                    cible.TakeHit(degats, null);
                    minuteur = Time.time + intervalleMorsure;
                }
                break;

            case Etat.Fuite:
                var reste = Plat(sortie - transform.position);
                Regarder(sortie);
                transform.position += reste.normalized * Mathf.Min(reste.magnitude, vitesseFuite * Time.deltaTime);
                if (reste.magnitude < 0.3f) Destroy(gameObject);
                break;

            case Etat.Mort:
                minuteur -= Time.deltaTime;
                if (minuteur < 0.5f) transform.localScale = Vector3.one * Mathf.Max(0f, minuteur / 0.5f);
                if (minuteur <= 0f) Destroy(gameObject);
                break;
        }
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
