using UnityEngine;

// Poison sur un lutin (fioles du petit gobelin de l'étage 2). Ajouté au lutin au premier empoisonnement.
// - Dégâts réguliers (toutes les 0,5 s) pendant la durée, en chiffres verts au-dessus du lutin.
// - Pas de recul, pas de clignotement, pas d'invincibilité : le lutin continue de jouer normalement.
// - Non cumulable : une nouvelle fiole relance la durée et garde le poison le plus fort.
// - Par défaut, le poison ne tue pas : il laisse au moins 1 PV (réglé sur la fiole).
// - Une bulle verte flotte au-dessus du lutin tant qu'il est empoisonné (visuel provisoire).
[DisallowMultipleComponent]
public class PoisonLutin : MonoBehaviour
{
    const float Intervalle = 0.5f;

    PlayerStats stats;
    float parSeconde, fin, prochain;
    bool peutTuer;
    Transform bulle;

    public bool Actif => Time.time < fin;

    public static void Appliquer(PlayerStats lutin, float degatsParSeconde, float duree, bool peutTuer)
    {
        if (lutin == null || lutin.IsDead || degatsParSeconde <= 0f || duree <= 0f) return;
        var poison = lutin.GetComponent<PoisonLutin>();
        if (poison == null) poison = lutin.gameObject.AddComponent<PoisonLutin>();
        poison.Empoisonner(degatsParSeconde, duree, peutTuer);
    }

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    void Empoisonner(float degatsParSeconde, float duree, bool tue)
    {
        if (!Actif)
        {
            prochain = Time.time + Intervalle;
            parSeconde = 0f;
        }
        parSeconde = Mathf.Max(parSeconde, degatsParSeconde);
        fin = Mathf.Max(fin, Time.time + duree);
        peutTuer = tue;
    }

    void Update()
    {
        if (stats == null || stats.IsDead) fin = 0f; // la mort (ou la résurrection) efface le poison

        while (Actif && Time.time >= prochain)
        {
            prochain += Intervalle;
            float d = parSeconde * Intervalle;
            float avant = stats.Health;
            stats.LoseHealth(d, peutTuer);
            float perdu = avant - stats.Health;
            if (perdu > 0f) NombreDeDegats.Afficher(transform.position + Vector3.up * 1.6f, perdu, NombreDeDegats.CouleurPoison);
        }
        MettreAJourBulle();
    }

    void MettreAJourBulle()
    {
        bool montrer = Actif;
        if (bulle == null)
        {
            if (!montrer) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Poison";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.22f;
            var r = go.GetComponent<Renderer>();
            r.material.color = NombreDeDegats.CouleurPoison;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bulle = go.transform;
        }
        if (bulle.gameObject.activeSelf != montrer) bulle.gameObject.SetActive(montrer);
        if (!montrer) return;
        float b = Mathf.Sin(Time.time * 6f) * 0.08f;
        bulle.position = transform.position + Vector3.up * (1.9f + b) + Vector3.right * 0.25f;
    }

    void OnDestroy()
    {
        if (bulle != null) Destroy(bulle.gameObject);
    }
}
