using UnityEngine;

// États magiques sur un lutin (mages de l'étage 4). Ajouté au lutin au premier sort subi.
// - Brûlure (orange) et astral (violet) : dégâts réguliers (toutes les 0,5 s) pendant la durée,
//   comme le poison : ni recul, ni invincibilité. Contrairement au poison, ils peuvent tuer.
// - Ralentissement (gel, zone astrale) : multiplie la vitesse de marche (pas l'esquive), lu par LutinController.
// - Non cumulables : un nouveau sort relance la durée et garde l'effet le plus fort.
// - Une bulle de la couleur de l'effet flotte au-dessus du lutin (visuel provisoire).
[DisallowMultipleComponent]
public class EtatsLutin : MonoBehaviour
{
    const float Intervalle = 0.5f;

    class Degats
    {
        public float parSeconde, fin, prochain;
        public bool peutTuer;
        public Color couleur;
        public bool Actif => Time.time < fin;
    }

    readonly Degats brulure = new Degats { couleur = NombreDeDegats.CouleurFeu };
    readonly Degats astral = new Degats { couleur = NombreDeDegats.CouleurAstral };
    float ralentissement = 1f, finRalenti;

    PlayerStats stats;
    Transform bulle;
    Renderer renduBulle;

    public bool Ralenti => Time.time < finRalenti;
    public float MultiplicateurVitesse => Ralenti ? ralentissement : 1f;

    // Pour LutinController : 1 si le lutin n'a aucun état.
    public static float Vitesse(PlayerStats lutin)
    {
        var e = lutin != null ? lutin.GetComponent<EtatsLutin>() : null;
        return e != null ? e.MultiplicateurVitesse : 1f;
    }

    public static EtatsLutin De(PlayerStats lutin)
    {
        if (lutin == null || lutin.IsDead) return null;
        var e = lutin.GetComponent<EtatsLutin>();
        return e != null ? e : lutin.gameObject.AddComponent<EtatsLutin>();
    }

    public static void Bruler(PlayerStats lutin, float parSeconde, float duree, bool peutTuer = true) =>
        De(lutin)?.Appliquer(De(lutin).brulure, parSeconde, duree, peutTuer);

    public static void Astral(PlayerStats lutin, float parSeconde, float duree, bool peutTuer = true) =>
        De(lutin)?.Appliquer(De(lutin).astral, parSeconde, duree, peutTuer);

    // facteur : 0,5 = moitié moins vite.
    public static void Ralentir(PlayerStats lutin, float facteur, float duree)
    {
        var e = De(lutin);
        if (e == null || duree <= 0f) return;
        facteur = Mathf.Clamp(facteur, 0.1f, 1f);
        e.ralentissement = e.Ralenti ? Mathf.Min(e.ralentissement, facteur) : facteur;
        e.finRalenti = Mathf.Max(e.finRalenti, Time.time + duree);
    }

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    void Appliquer(Degats d, float parSeconde, float duree, bool peutTuer)
    {
        if (parSeconde <= 0f || duree <= 0f) return;
        if (!d.Actif)
        {
            d.prochain = Time.time + Intervalle;
            d.parSeconde = 0f;
        }
        d.parSeconde = Mathf.Max(d.parSeconde, parSeconde);
        d.fin = Mathf.Max(d.fin, Time.time + duree);
        d.peutTuer = peutTuer;
    }

    void Update()
    {
        if (stats == null || stats.IsDead)
        {
            // La mort (ou la résurrection) efface tout.
            brulure.fin = astral.fin = finRalenti = 0f;
        }
        Tic(brulure);
        Tic(astral);
        MettreAJourBulle();
    }

    void Tic(Degats d)
    {
        while (d.Actif && Time.time >= d.prochain)
        {
            d.prochain += Intervalle;
            float avant = stats.Health;
            stats.LoseHealth(d.parSeconde * Intervalle, d.peutTuer);
            float perdu = avant - stats.Health;
            if (perdu > 0f) NombreDeDegats.Afficher(transform.position + Vector3.up * 1.6f, perdu, d.couleur);
        }
    }

    // Bulle au-dessus du lutin : bleue s'il est ralenti, sinon orange (brûlure) ou violette (astral).
    void MettreAJourBulle()
    {
        bool montrer = Ralenti || brulure.Actif || astral.Actif;
        if (bulle == null)
        {
            if (!montrer) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Etat magique";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.22f;
            renduBulle = go.GetComponent<Renderer>();
            renduBulle.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bulle = go.transform;
        }
        if (bulle.gameObject.activeSelf != montrer) bulle.gameObject.SetActive(montrer);
        if (!montrer) return;
        renduBulle.material.color = Ralenti ? NombreDeDegats.CouleurGlace : brulure.Actif ? NombreDeDegats.CouleurFeu : NombreDeDegats.CouleurAstral;
        float b = Mathf.Sin(Time.time * 6f) * 0.08f;
        bulle.position = transform.position + Vector3.up * (1.9f + b) + Vector3.left * 0.25f; // à gauche : la bulle du poison est à droite
    }

    void OnDestroy()
    {
        if (bulle != null) Destroy(bulle.gameObject);
    }
}
