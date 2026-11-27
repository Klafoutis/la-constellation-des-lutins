using UnityEngine;

// Hibou (cage) : reste près du lutin et, de temps en temps, bat des ailes pour neutraliser les projectiles proches.
public class Hibou : CompagnonSuiveur
{
    float prochainBattement;
    float battement;
    Vector3 tailleBase;

    void Reset() => decalage = new Vector3(0.8f, 1.6f, -0.6f);

    public override void Suivre(PlayerStats p)
    {
        if (decalage.y < 0.5f) decalage = new Vector3(0.8f, 1.6f, -0.6f);
        base.Suivre(p);
        tailleBase = transform.localScale;
    }

    protected override void Update()
    {
        base.Update();
        if (maitre == null) return;

        if (battement > 0f)
        {
            battement -= Time.deltaTime;
            float k = Mathf.Sin((1f - battement / 0.3f) * Mathf.PI);
            transform.localScale = Vector3.Scale(tailleBase, new Vector3(1f + 0.8f * k, 1f, 1f)); // ailes déployées
        }
        else transform.localScale = tailleBase;

        if (Time.time < prochainBattement || maitre.IsDead) return;
        float r2 = R.rayonHibou * R.rayonHibou;
        bool menace = false;
        foreach (var pr in Projectile.Actifs)
            if (pr != null && (pr.transform.position - transform.position).sqrMagnitude < r2) { menace = true; break; }
        if (!menace) return;

        var projectiles = Projectile.Actifs;
        for (int i = projectiles.Count - 1; i >= 0; i--)
            if (projectiles[i] != null && (projectiles[i].transform.position - transform.position).sqrMagnitude < r2)
                projectiles[i].Neutraliser();
        prochainBattement = Time.time + R.rechargeHibou;
        battement = 0.3f;
        Flash.Creer(transform.position, R.rayonHibou * 2f, new Color(0.9f, 0.9f, 1f, 0.25f));
    }
}
