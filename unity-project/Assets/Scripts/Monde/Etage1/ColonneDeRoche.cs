using System.Collections.Generic;
using UnityEngine;

// Colonne de roche du magicien (étage 1) : partie de ses pieds, elle jaillit du sol et file en ligne droite
// jusqu'à l'endroit où se tenait le lutin. Des pics de roche sortent les uns après les autres sur le trajet, puis
// rentrent dans le sol. Le front de la colonne blesse chaque lutin une seule fois.
public class ColonneDeRoche : MonoBehaviour
{
    const float Pas = 0.9f, RayonFront = 1.0f;

    Vector3 depart, dir;
    float longueur, vitesse, degats, parcouru, prochainPic;
    GameObject modele;
    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();

    public static void Lancer(Vector3 depart, Vector3 arrivee, float vitesse, float degats, GameObject modelePic)
    {
        var go = new GameObject("Colonne de roche");
        var c = go.AddComponent<ColonneDeRoche>();
        Vector3 d = arrivee - depart; d.y = 0f;
        c.depart = depart;
        c.dir = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        c.longueur = Mathf.Max(2f, d.magnitude + 1f);   // un peu au-delà du point visé
        c.vitesse = vitesse;
        c.degats = degats;
        c.modele = modelePic;
        LutinCamera.Shake(0.2f);
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;
        parcouru += vitesse * Time.deltaTime;
        while (prochainPic <= Mathf.Min(parcouru, longueur))
        {
            Pic(depart + dir * prochainPic, prochainPic / longueur);
            prochainPic += Pas;
        }
        Vector3 front = depart + dir * Mathf.Min(parcouru, longueur);
        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
            {
                if (p == null || p.IsDead || p.IsInvincible || touches.Contains(p)) continue;
                Vector3 d = p.transform.position - front;
                if (Mathf.Abs(d.y) > 1.5f) continue;
                d.y = 0f;
                if (d.magnitude > RayonFront + 0.35f) continue;
                touches.Add(p);
                p.TakeDamage(degats, front);
            }
        if (parcouru >= longueur) Destroy(gameObject);
    }

    // Un pic : il sort du sol, tient un instant, puis rentre. Plus haut vers la fin du trajet.
    void Pic(Vector3 pos, float k)
    {
        GameObject go;
        if (modele != null) go = Instantiate(modele);
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().material.color = new Color(0.45f, 0.47f, 0.52f);
        }
        go.name = "Pic de roche";
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
        float h = Mathf.Lerp(1.3f, 2.2f, k) * Random.Range(0.85f, 1.15f);
        var p = go.AddComponent<PicDeRoche>();
        p.hauteur = h;
        p.largeur = modele != null ? 1f : 0.7f;
        if (Random.value < 0.5f) ImpactsGobelins.Pave(pos, 0.8f);
    }
}

public class PicDeRoche : MonoBehaviour
{
    public float hauteur = 1.5f, largeur = 1f;
    float age;
    Vector3 basePos;

    void Start() { basePos = transform.position; Poser(0f); }

    void Update()
    {
        age += Time.deltaTime;
        // Sort en 0,12 s, tient 0,5 s, rentre en 0,4 s.
        float k = age < 0.12f ? age / 0.12f : age < 0.62f ? 1f : 1f - (age - 0.62f) / 0.4f;
        Poser(Mathf.Clamp01(k));
        if (age >= 1.02f) Destroy(gameObject);
    }

    void Poser(float k)
    {
        float e = Mathf.SmoothStep(0f, 1f, k);
        transform.localScale = new Vector3(largeur, hauteur, largeur);
        transform.position = basePos + Vector3.down * hauteur * (1f - e);
    }
}
