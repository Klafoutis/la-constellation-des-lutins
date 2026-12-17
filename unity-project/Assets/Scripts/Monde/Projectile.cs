using UnityEngine;

// Projectile des ennemis à distance : vole en ligne droite, blesse le premier lutin touché
// (sauf pendant les frames d'invincibilité de l'esquive) et disparaît contre un mur.
// Un composant IEffetLutin sur le même objet (sorts de l'étage 4) ajoute un effet au lutin touché,
// sauf si un point d'armure a bloqué le coup.
// Décor touché par un projectile ennemi (qui s'arrête dessus).
public interface IToucheParProjectile
{
    void ToucheParProjectile(Projectile p);
}

public class Projectile : MonoBehaviour
{
    // Projectiles en vol : le joyau orbital et le hibou s'en servent pour les détruire.
    static readonly System.Collections.Generic.List<Projectile> actifs = new System.Collections.Generic.List<Projectile>();
    public static System.Collections.Generic.IReadOnlyList<Projectile> Actifs => actifs;

    [SerializeField] float rayon = 0.25f;
    [SerializeField] float dureeDeVie = 4f;

    Vector3 vitesse;
    float degats;
    IEffetLutin effet;

    void Awake() => effet = GetComponent<IEffetLutin>();
    void OnEnable() => actifs.Add(this);
    void OnDisable() => actifs.Remove(this);

    // Détruit le projectile sans blesser personne (joyau orbital, ailes du hibou).
    public void Neutraliser()
    {
        vitesse = Vector3.zero;
        Destroy(gameObject);
    }

    public void Lancer(Vector3 vitesseInitiale, float degatsInfliges)
    {
        vitesse = vitesseInitiale;
        degats = degatsInfliges;
        Destroy(gameObject, dureeDeVie);
    }

    void Update()
    {
        Vector3 pas = vitesse * Time.deltaTime;
        float distance = pas.magnitude;
        if (distance <= 0f) return;

        // Lancer de sphère sur le trajet de cette image : rien ne passe à travers, même à grande vitesse.
        if (Physics.SphereCast(transform.position, rayon, pas / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            var lutin = hit.collider.GetComponentInParent<PlayerStats>();
            if (lutin != null)
            {
                if (lutin.IsInvincible) { transform.position += pas; return; } // esquivé : il passe à travers
                bool bloqueParArmure = lutin.Armor >= 1f;
                lutin.TakeDamage(degats, transform.position);
                if (effet != null && !bloqueParArmure) effet.Appliquer(lutin);
                Destroy(gameObject);
                return;
            }
            if (hit.collider.GetComponentInParent<Ennemi>() == null) // ne s'arrête pas sur les autres ennemis
            {
                // Décor qui réagit aux projectiles (couvertures brisées par les boulets, étage 3).
                hit.collider.GetComponentInParent<IToucheParProjectile>()?.ToucheParProjectile(this);
                Destroy(gameObject);
                return;
            }
        }
        transform.position += pas;
    }
}
