using UnityEngine;

// Banc d'essai du canon (étage 3) : bouclier de blindage derrière lequel on se met à couvert. Il arrête les balles,
// mais un boulet de canon le brise : il est remplacé par sa version cassée (plaques tordues au sol, sans collision)
// et un nuage de poussière. Les coups des lutins ne le cassent pas.
public class CouvertureBlindee : MonoBehaviour, IToucheParProjectile
{
    [SerializeField] GameObject cassee;
    [Tooltip("Seuls les projectiles dont le nom contient ce mot brisent la couverture")]
    [SerializeField] string projectileQuiCasse = "Boulet";

    bool casse;

    public void Definir(GameObject versionCassee) => cassee = versionCassee;

    public void ToucheParProjectile(Projectile p)
    {
        if (casse || p == null || !p.name.Contains(projectileQuiCasse)) return;
        casse = true;
        if (cassee != null)
        {
            var c = Instantiate(cassee, transform.parent);
            c.transform.localPosition = transform.localPosition;
            c.transform.localRotation = transform.localRotation;
            c.transform.localScale = transform.localScale;
            foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
        }
        var poussiere = DangersEtage3.Vapeur(transform.parent, transform.localPosition + Vector3.up * 0.6f, new Color(0.55f, 0.5f, 0.45f, 0.8f), 1.5f, 1.1f, 0.9f, 0.6f);
        var em = poussiere.emission;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
        var main = poussiere.main; main.loop = false;
        poussiere.Play();
        Destroy(poussiere.gameObject, 2f);
        Annonce.Afficher(transform.position + Vector3.up * 1.6f, "CRAC !", new Color(1f, 0.75f, 0.4f));
        Destroy(gameObject);
    }
}
