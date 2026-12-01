using UnityEngine;

// Zone astrale posée au sol par le mage à la baguette (étage 4).
// Annonce : dès qu'elle est lancée, un disque sombre montre toute la surface de la zone, et un disque
// clair grandit à l'intérieur ; tant qu'il n'a pas rempli le disque sombre, la zone ne fait rien
// (le temps de s'écarter). Ensuite elle reste active quelques secondes : tout lutin dedans est ralenti
// et prend des dégâts astraux réguliers (EtatsLutin), qui durent encore un court instant après en être
// sorti. L'esquive ne protège pas : il faut sortir de la zone.
public class ZoneAstrale : MonoBehaviour
{
    float rayon, dureeApparition, duree, ralentissement, parSeconde, age;
    bool peutTuer;
    Color couleur;
    Transform bord, remplissage;
    Renderer renduRemplissage;

    public static ZoneAstrale Creer(Vector3 position, float rayon, float duree, float ralentissement, float degatsParSeconde,
        Color couleur, float dureeApparition = 1.2f, bool peutTuer = true)
    {
        var go = new GameObject("Zone astrale");
        go.transform.position = position;
        var z = go.AddComponent<ZoneAstrale>();
        z.rayon = rayon;
        z.duree = duree;
        z.dureeApparition = Mathf.Max(0f, dureeApparition);
        z.ralentissement = ralentissement;
        z.parSeconde = degatsParSeconde;
        z.peutTuer = peutTuer;
        z.couleur = couleur;
        z.bord = Disque(go.transform, "Bord", 0.02f, new Color(couleur.r * 0.3f, couleur.g * 0.3f, couleur.b * 0.3f), out _);
        z.remplissage = Disque(go.transform, "Remplissage", 0.035f, couleur * 0.7f, out z.renduRemplissage);
        z.Mettre();
        return z;
    }

    static Transform Disque(Transform parent, string nom, float hauteur, Color c, out Renderer r)
    {
        var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        d.name = nom;
        Destroy(d.GetComponent<Collider>());
        d.transform.SetParent(parent, false);
        d.transform.localPosition = Vector3.up * hauteur;
        r = d.GetComponent<Renderer>();
        r.material.color = c;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return d.transform;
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

    // Visuel provisoire : le bord est à sa taille finale tout de suite, le disque clair le remplit
    // pendant l'annonce, puis la zone respire doucement et rétrécit à la fin.
    void Mettre()
    {
        float k = dureeApparition > 0f ? Mathf.Clamp01(age / dureeApparition) : 1f;
        float fin = Mathf.Clamp01((dureeApparition + duree - age) / 0.3f);
        float plein = rayon * 2f * fin;
        bord.localScale = new Vector3(plein, 0.01f, plein);
        float respire = Active ? 1f + Mathf.Sin(age * 4f) * 0.03f : 1f;
        float d = plein * k * respire;
        remplissage.localScale = new Vector3(d, 0.01f, d);
        renduRemplissage.material.color = Active ? couleur : couleur * 0.7f;
    }
}
