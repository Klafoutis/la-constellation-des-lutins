using UnityEngine;

// Zone astrale posée au sol par le mage à la baguette (étage 4).
// Elle apparaît (le disque s'étend, sans effet) puis reste active quelques secondes : tout lutin dedans
// est ralenti et prend des dégâts astraux réguliers (EtatsLutin), qui durent encore un court instant
// après en être sorti. L'esquive ne protège pas : il faut sortir de la zone.
public class ZoneAstrale : MonoBehaviour
{
    float rayon, dureeApparition, duree, ralentissement, parSeconde, age;
    bool peutTuer;
    Renderer rendu;
    Color couleur;

    public static ZoneAstrale Creer(Vector3 position, float rayon, float duree, float ralentissement, float degatsParSeconde,
        Color couleur, float dureeApparition = 0.5f, bool peutTuer = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Zone astrale";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position + Vector3.up * 0.03f;
        var z = go.AddComponent<ZoneAstrale>();
        z.rayon = rayon;
        z.duree = duree;
        z.dureeApparition = Mathf.Max(0f, dureeApparition);
        z.ralentissement = ralentissement;
        z.parSeconde = degatsParSeconde;
        z.peutTuer = peutTuer;
        z.couleur = couleur;
        z.rendu = go.GetComponent<Renderer>();
        z.rendu.material.color = couleur * 0.6f;
        z.rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        z.Mettre();
        return z;
    }

    bool Active => age >= dureeApparition;

    void Update()
    {
        age += Time.deltaTime;
        Mettre();
        if (Active) Affecter();
        if (age >= dureeApparition + duree) Destroy(gameObject);
    }

    void Affecter()
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 1.5f) continue;
            d.y = 0f;
            if (d.magnitude > rayon + 0.2f) continue;
            EtatsLutin.Ralentir(p, ralentissement, 0.3f);
            EtatsLutin.Astral(p, parSeconde, 1f, peutTuer);
        }
    }

    // Visuel provisoire : le disque s'étend pendant l'apparition, puis respire doucement et rétrécit à la fin.
    void Mettre()
    {
        float k = dureeApparition > 0f ? Mathf.Clamp01(age / dureeApparition) : 1f;
        float fin = Mathf.Clamp01((dureeApparition + duree - age) / 0.3f);
        float respire = Active ? 1f + Mathf.Sin(age * 4f) * 0.03f : 1f;
        float d = rayon * 2f * k * fin * respire;
        transform.localScale = new Vector3(d, 0.01f, d);
        if (rendu != null) rendu.material.color = Active ? couleur : couleur * 0.6f;
    }
}
