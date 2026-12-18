using System.Collections.Generic;
using UnityEngine;

// Effets des objets bonus portés par un lutin, recalculés à chaque changement d'objets.
// Ajouté automatiquement par LutinsManager s'il n'est pas déjà dans le prefab du lutin.
//
// Ce qui est géré ici (le reste est lu directement par PlayerStats, LutinController et LutinAttack) :
//   - taille du lutin (jambonneau) : le lutin et sa hitbox grandissent ;
//   - bras d'attaque qui grossit (champignon du bras) ;
//   - palier de l'arme (marteaux) : couleur ou modèle de l'épée ;
//   - effets à l'impact : brûlure, magie astrale, gel ;
//   - bombe lâchée à chaque esquive (sacoche) ;
//   - joyau orbital, cochon (renaissance), hibou.
[RequireComponent(typeof(PlayerStats))]
public class LutinBonus : MonoBehaviour
{
    PlayerStats stats;
    LutinAttack attack;
    LutinController controller;
    ReglagesBonus R;

    Vector3 tailleBase;
    Transform epee;
    Vector3 tailleEpeeBase = Vector3.one;
    Renderer[] rendusEpee = new Renderer[0];
    GameObject modeleArme;
    int palierAffiche = -1;
    MaterialPropertyBlock bloc;
    static readonly int CouleurId = Shader.PropertyToID("_Color");
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    readonly List<JoyauOrbital> joyaux = new List<JoyauOrbital>();
    Cochon cochon;
    Hibou hibou;

    public int PalierArme => palierAffiche < 0 ? 0 : palierAffiche;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        attack = GetComponent<LutinAttack>();
        controller = GetComponent<LutinController>();
        R = ReglagesBonus.Charger();
        tailleBase = transform.localScale;
        bloc = new MaterialPropertyBlock();
        if (attack != null && attack.Sword != null)
        {
            epee = attack.Sword;
            tailleEpeeBase = epee.localScale;
            rendusEpee = epee.GetComponentsInChildren<Renderer>();
        }
        TrouverArmesDuModele();
    }

    // Armes du modèle de la lutine (attachées à la main dans le FBX), une par palier.
    static readonly string[] NomsArmes = { "Arme_Club", "Arme_EpeeFer", "Arme_Acier", "Arme_Astrale" };
    GameObject[] armesModele;
    Vector3[] tailleArmesBase;

    void TrouverArmesDuModele()
    {
        var trouvees = new GameObject[NomsArmes.Length];
        int n = 0;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            int i = System.Array.IndexOf(NomsArmes, t.name);
            if (i >= 0 && trouvees[i] == null) { trouvees[i] = t.gameObject; n++; }
        }
        if (n == 0) return; // pas de modèle : épée provisoire
        armesModele = trouvees;
        tailleArmesBase = new Vector3[trouvees.Length];
        for (int i = 0; i < trouvees.Length; i++)
            if (trouvees[i] != null) tailleArmesBase[i] = trouvees[i].transform.localScale;
    }

    void OnEnable()
    {
        stats.StatsChanged += Synchroniser;
        stats.SaveFromDeath += SauverParLeCochon;
        if (attack != null) attack.HitLanded += OnCoup;
        if (controller != null) controller.Dodged += OnEsquive;
    }

    void OnDisable()
    {
        stats.StatsChanged -= Synchroniser;
        stats.SaveFromDeath -= SauverParLeCochon;
        if (attack != null) attack.HitLanded -= OnCoup;
        if (controller != null) controller.Dodged -= OnEsquive;
    }

    void Start() => Synchroniser(stats);

    void OnDestroy()
    {
        foreach (var j in joyaux) if (j != null) Destroy(j.gameObject);
        if (cochon != null) Destroy(cochon.gameObject);
        if (hibou != null) Destroy(hibou.gameObject);
    }

    // ---------- Objets portés ----------

    void Synchroniser(PlayerStats s)
    {
        // Jambonneau : le lutin grandit (le CharacterController suit l'échelle, la hitbox aussi).
        transform.localScale = tailleBase * (1f + Mathf.Max(0f, s.GetEffectTotal(ItemEffect.Growth)));

        // Champignon : le bras d'attaque grossit (les armes du modèle, sinon l'épée provisoire ;
        // l'os de la main est piloté par l'animation, on grossit donc les armes elles-mêmes).
        float bras = 1f + Mathf.Max(0f, s.GetEffectTotal(ItemEffect.ArmGrowth));
        if (armesModele != null)
        {
            for (int i = 0; i < armesModele.Length; i++)
                if (armesModele[i] != null) armesModele[i].transform.localScale = tailleArmesBase[i] * bras;
        }
        else if (epee != null) epee.localScale = tailleEpeeBase * bras;

        MettreAJourArme(Mathf.RoundToInt(s.GetEffectMax(ItemEffect.WeaponTier)));
        MettreAJourJoyaux(s);
        cochon = Compagnon(cochon, ItemEffect.CompanionPig);
        hibou = Compagnon(hibou, ItemEffect.CompanionOwl);
    }

    void MettreAJourArme(int palier)
    {
        if (palier == palierAffiche) return;
        palierAffiche = palier;
        if (modeleArme != null) Destroy(modeleArme);

        // Modèle de la lutine : seule l'arme du palier est visible (0 club, 1 épée en fer, 2 acier, 3 astrale).
        if (armesModele != null)
        {
            int visible = Mathf.Clamp(palier, 0, armesModele.Length - 1);
            while (visible > 0 && armesModele[visible] == null) visible--;
            for (int i = 0; i < armesModele.Length; i++)
                if (armesModele[i] != null) armesModele[i].SetActive(i == visible);
            return;
        }

        var modele = R.ModeleArme(palier);
        if (modele != null && epee != null)
        {
            // Vrai modèle fourni : il remplace l'épée provisoire.
            foreach (var r in rendusEpee) r.enabled = false;
            modeleArme = Instantiate(modele, epee, false);
            return;
        }
        // Sinon l'épée provisoire change de couleur : bois, fer, acier, astral.
        var couleur = R.CouleurArme(palier);
        foreach (var r in rendusEpee)
        {
            r.enabled = true;
            r.GetPropertyBlock(bloc);
            bloc.SetColor(CouleurId, couleur);
            bloc.SetColor(BaseColorId, couleur);
            r.SetPropertyBlock(bloc);
        }
    }

    void MettreAJourJoyaux(PlayerStats s)
    {
        var objets = ObjetsAvec(s, ItemEffect.Orbital);
        while (joyaux.Count > objets.Count)
        {
            var last = joyaux[joyaux.Count - 1];
            if (last != null) Destroy(last.gameObject);
            joyaux.RemoveAt(joyaux.Count - 1);
        }
        while (joyaux.Count < objets.Count)
        {
            var item = objets[joyaux.Count];
            var go = Creer(item.prefabEffet, "Joyau orbital", PrimitiveType.Sphere, new Color(0.4f, 0.9f, 1f), Vector3.one * 0.3f);
            var j = go.GetComponent<JoyauOrbital>();
            if (j == null) j = go.AddComponent<JoyauOrbital>();
            j.Initialiser(s, item.Valeur(ItemEffect.Orbital));
            joyaux.Add(j);
        }
        for (int i = 0; i < joyaux.Count; i++)
            if (joyaux[i] != null) joyaux[i].Placer(i, joyaux.Count, objets[i].Valeur(ItemEffect.Orbital));
    }

    // Crée ou retire le compagnon selon que l'objet est porté.
    T Compagnon<T>(T actuel, ItemEffect effet) where T : CompagnonSuiveur
    {
        var objets = ObjetsAvec(stats, effet);
        if (objets.Count == 0)
        {
            if (actuel != null)
            {
                if (actuel is Cochon c) c.Disparaitre();
                else Destroy(actuel.gameObject);
            }
            return null;
        }
        if (actuel != null) return actuel;

        bool estCochon = typeof(T) == typeof(Cochon);
        var go = Creer(objets[0].prefabEffet, estCochon ? "Cochon" : "Hibou",
            estCochon ? PrimitiveType.Capsule : PrimitiveType.Sphere,
            estCochon ? new Color(1f, 0.7f, 0.75f) : new Color(0.6f, 0.45f, 0.3f),
            estCochon ? new Vector3(0.45f, 0.3f, 0.45f) : Vector3.one * 0.35f);
        var comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        comp.Suivre(stats);
        return comp;
    }

    static List<ItemData> ObjetsAvec(PlayerStats s, ItemEffect effet)
    {
        var liste = new List<ItemData>();
        foreach (var item in s.Items) if (item != null && item.A(effet)) liste.Add(item);
        return liste;
    }

    // Instancie le prefab de l'objet, ou une forme provisoire s'il n'y en a pas.
    GameObject Creer(GameObject prefab, string nom, PrimitiveType forme, Color couleur, Vector3 taille)
    {
        GameObject go;
        if (prefab != null) go = Instantiate(prefab, transform.position, Quaternion.identity);
        else
        {
            go = GameObject.CreatePrimitive(forme);
            go.transform.position = transform.position;
            go.transform.localScale = taille;
            go.GetComponent<Renderer>().material.color = couleur;
        }
        go.name = nom + " P" + stats.PlayerIndex;
        return go;
    }

    // ---------- Effets à l'impact ----------

    void OnCoup(LutinAttack a, IDamageable cible, Collider col)
    {
        var e = cible as Ennemi;
        if (e == null || e.EstMort || e.Etats == null) return;

        // Sauce piquante : non cumulable (deux sauces = une seule brûlure).
        e.Etats.Bruler(stats.GetEffectMax(ItemEffect.FireDamage), stats);
        // Marteau astral : cumulable avec la brûlure.
        e.Etats.InfuserAstral(stats.GetEffectMax(ItemEffect.AstralDot), stats);
        // Couronnes de pierre de lune : cumulables, chaque couronne ralentit plus et ajoute un peu de glace.
        int couronnes = stats.CountItemsWith(ItemEffect.FrostSlow);
        if (couronnes > 0)
            e.Etats.Geler(stats.GetEffectTotal(ItemEffect.FrostSlow), R.degatsGel * couronnes, stats);
    }

    // ---------- Esquive ----------

    // Sacoche de bombes : une bombe à l'endroit où le lutin rapetisse.
    void OnEsquive(LutinController c, WeightTier palier)
    {
        float degats = stats.GetEffectTotal(ItemEffect.BombOnDodge);
        if (degats <= 0f) return;
        GameObject prefab = null;
        foreach (var item in ObjetsAvec(stats, ItemEffect.BombOnDodge))
            if (item.prefabEffet != null) { prefab = item.prefabEffet; break; }
        Bombe.Poser(prefab, transform.position, degats, stats);
    }

    // ---------- Cochon ----------

    // Appelé juste avant la mort : le lutin renaît du corps du cochon avec toute sa vie (1 utilisation).
    bool SauverParLeCochon(PlayerStats s)
    {
        if (cochon == null) return false;
        Vector3 position = cochon.transform.position;
        position.y = transform.position.y;

        // La carotte est consommée : son poids et le cochon disparaissent.
        var carottes = ObjetsAvec(s, ItemEffect.CompanionPig);
        if (carottes.Count > 0) s.RemoveItem(carottes[0]);
        if (cochon != null) { cochon.Disparaitre(); cochon = null; }

        if (controller != null) controller.Teleport(position);
        else transform.position = position;
        s.RestoreFullHealth();
        s.SetInvincible(R.invincibiliteRenaissance);
        Flash.Creer(position + Vector3.up * 0.6f, 2f, new Color(1f, 1f, 0.7f, 0.6f));
        return true;
    }
}
