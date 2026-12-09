using UnityEngine;

// Piège à loup (garde-manger, étage 2) : bien visible au sol. Un lutin qui marche dessus le fait claquer
// (animation « Fermeture » du modèle) et reste coincé un instant (presque immobile). Le piège reste ensuite
// fermé : il ne sert qu'une fois.
public class PiegeALoup : MonoBehaviour
{
    [Tooltip("Rayon de déclenchement autour des mâchoires")]
    [SerializeField] float rayon = 0.5f;
    [SerializeField] float dureeImmobile = 1.2f;
    [SerializeField] float degats = 0f;

    Animator animator;
    bool ferme;

    void Awake() => animator = GetComponentInChildren<Animator>();

    void Update()
    {
        if (ferme) return;
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            var d = p.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude > rayon) continue;
            Fermer(p);
            return;
        }
    }

    void Fermer(PlayerStats lutin)
    {
        ferme = true;
        if (animator != null) animator.Play("Fermeture", 0, 0f);
        EtatsLutin.Ralentir(lutin, 0.1f, dureeImmobile);
        if (degats > 0f) lutin.TakeDamage(degats, transform.position);
    }
}
