using System.Collections.Generic;
using UnityEngine;

// Habillage d'un étage généré : modèles 3D posés par-dessus les cubes du générateur (sols, murs, linteaux).
// Les cubes restent (collisions, brouillard, murs qui s'abaissent) mais ne sont plus dessinés.
// Étage 1 : Assets/Data/Salles/Habillage_Etage1.asset (pack KayKit Dungeon, CC0), rempli par le menu
// « Monde > Créer l'habillage de l'étage 1 (KayKit) ». Sans habillage dans la banque : cubes provisoires.
// Chaque modèle est étiré pour remplir exactement sa case (sa taille vient de ses meshes), donc n'importe
// quel pack convient, quelle que soit son échelle.
[CreateAssetMenu(menuName = "Monde/Habillage d'étage", fileName = "Habillage")]
public class HabillageEtage : ScriptableObject
{
    [System.Serializable]
    public class Piece
    {
        public GameObject modele;
        [Min(0f)] public float poids = 1f;
        [Tooltip("Dalle avec des herbes : jamais sous un tapis, un obstacle ou contre un mur (elles traverseraient)")]
        public bool vegetal;
    }

    // Objet accroché contre un mur (bannière, bouclier, étagère, torche…) : face vers l'intérieur, dos contre le
    // mur. Il garde ses proportions ; son origine est posée à « hauteur » au-dessus du sol.
    [System.Serializable]
    public class DecorMural
    {
        public GameObject modele;
        [Min(0f)] public float poids = 1f;
        [Min(0.01f)] public float echelle = 1f;
        public float hauteur;
    }

    [Header("Sols (dalle carrée, répétée et ajustée à chaque rectangle de sol)")]
    public List<Piece> dalles = new List<Piece>();
    [Tooltip("Matériau du cube de sol sous les dalles (terre sombre, vue par les trous des dalles cassées)")]
    public Material sousSol;
    [Tooltip("Côté visé d'une dalle (m) : le nombre de dalles est arrondi pour remplir le sol")]
    [Min(0.5f)] public float coteDalle = 2f;

    [Header("Murs : modules répétés le long du mur (3 m de haut)")]
    public List<Piece> mursHauts = new List<Piece>();
    [Tooltip("Longueur visée d'un module de mur (m)")]
    [Min(0.5f)] public float longueurMurHaut = 4f;
    [Tooltip("Épaisseur dessinée des murs (m) ; le collider garde celle du générateur")]
    [Min(0.05f)] public float epaisseurVisuelle = 0.4f;

    [Header("Murs bas (1 m) : les mêmes murs, coupés net")]
    [Tooltip("Shader « Monde/Mur coupe » (Assets/Shaders/MurCoupe.shader) ; vide = anciens murs bas ci-dessous")]
    public Shader shaderCoupe;
    [Tooltip("Dessus de la coupe (pierre sombre vue d'en haut)")]
    public Material arase;
    [Tooltip("Seulement sans shader de coupe")]
    public List<Piece> mursBas = new List<Piece>();
    [Min(0.5f)] public float longueurMurBas = 4f;

    [Header("Murs hauts : une torche un module sur deux, des décors entre les torches")]
    public DecorMural torche = new DecorMural { echelle = 1f, hauteur = 1.6f };
    [Tooltip("Hauteur de la lumière (et de la flamme) au-dessus de torche.hauteur")]
    public float hauteurFlamme = 0.6f;
    public List<DecorMural> decorsMuraux = new List<DecorMural>();
    [Range(0f, 1f)] public float chanceDecor = 0.7f;

    [Header("Végétation (la tour est envahie par la mousse)")]
    [Tooltip("Herbes, mousses, fleurs semées sur les sols (loin des murs et de ce qui est posé au sol)")]
    public List<Piece> plantesSol = new List<Piece>();
    [Tooltip("Plantes par m² de sol")]
    [Min(0f)] public float densiteSol = 0.1f;
    [Tooltip("Fougères, champignons… au pied des murs (jamais devant une porte)")]
    public List<Piece> plantesPiedDeMur = new List<Piece>();
    [Range(0f, 1f)] public float chancePiedDeMur = 0.75f;
    [Tooltip("Lierre qui pend du haut des murs (coupé avec les murs bas)")]
    public List<Piece> lierres = new List<Piece>();
    [Range(0f, 1f)] public float chanceLierre = 0.4f;
    public Vector2 echellePlantes = new Vector2(0.8f, 1.35f);

    [Header("Abandon : racines, mousse sur les murs, herbes dans les joints des dalles")]
    [Tooltip("Racines qui sortent du mur et rampent sur le sol (origine au pied du mur, vers +z)")]
    public List<Piece> racines = new List<Piece>();
    [Range(0f, 1f)] public float chanceRacine = 0.25f;
    [Tooltip("Mousse plaquée au bas des murs (origine au pied du mur, face vers +z)")]
    public List<Piece> moussesMurales = new List<Piece>();
    [Range(0f, 1f)] public float chanceMousseMurale = 0.45f;
    [Tooltip("Mousse sur le dessus des murs, qui retombe sur les faces (murs bas surtout : vus d'en haut)")]
    public List<Piece> moussesCrete = new List<Piece>();
    [Range(0f, 1f)] public float chanceMousseCrete = 0.4f;
    [Tooltip("Herbes courtes le long d'un joint de dalles (modèle de 1 m le long de x)")]
    public List<Piece> herbesFissures = new List<Piece>();
    [Tooltip("Part des dalles dont les rainures ont des herbes")]
    [Range(0f, 1f)] public float densiteFissures = 0.35f;
    [Tooltip("Hauteur du fond des rainures dans le mesh des dalles : les herbes suivent les arêtes à cette hauteur")]
    public float hauteurJoints = 0.02f;

    [Header("Portes")]
    [Tooltip("Modèle de porte double : enfants « Battant G » (charnière à gauche) et « Battant D », pivots aux charnières, " +
             "fermés le long de x, s'ouvrant vers +z (menu « Monde > Créer ou compléter l'habillage de l'étage 1 »)")]
    public GameObject porteDouble;
    [Tooltip("Demi-largeur (m) des battants fermés (charnières à ± cette valeur) ; le reste de l'ouverture est en jambages")]
    public float demiLargeurBattants = 1.22f;
    [Tooltip("Hauteur (m) des jambages de pierre de part et d'autre de la porte")]
    public float hauteurJambages = 2.5f;

    [Header("Brouillard (salles hostiles pas encore découvertes)")]
    [Tooltip("Matériau des volutes de brume (particules) ; vide = ancien brouillard (zones cachées, taches d'aperçu)")]
    public Material materiauBrume;
    public Color couleurBrume = new Color(0.13f, 0.14f, 0.17f, 0.55f);

    [Header("Lumières : nuit bleutée, flaques chaudes des torches")]
    public Color couleurFlamme = new Color(1f, 0.58f, 0.26f);
    [Min(0f)] public float intensiteTorche = 2.4f;
    [Min(0f)] public float porteeTorche = 9f;
    [Tooltip("Matériau des flammes (particules additives) des torches ; vide = pas de flamme")]
    public Material materiauFlamme;
    [Tooltip("Lumière douce au plafond de chaque salle et couloir (0 = aucune)")]
    [Min(0f)] public float intensiteAmbianceSalle = 0.7f;
    public Color couleurAmbianceSalle = new Color(1f, 0.75f, 0.5f);
    [Tooltip("Lumière ambiante de l'étage quand un lutin y est : ciel (dessus), horizon, sol")]
    public Color ambiance = new Color(0.24f, 0.28f, 0.4f);
    public Color ambianceHorizon = new Color(0.16f, 0.17f, 0.24f);
    public Color ambianceSol = new Color(0.07f, 0.06f, 0.06f);
    [Tooltip("La lumière directionnelle devient une lueur froide (lune) : couleur et intensité")]
    public Color couleurLune = new Color(0.55f, 0.65f, 0.95f);
    [Min(0f)] public float intensiteLune = 0.35f;
    [Tooltip("Lumières par pixel (qualité) pendant cet étage : les torches proches sont bien rendues")]
    [Range(1, 8)] public int lumieresParPixel = 4;

    // ---------- Sols ----------

    // Remplace le dessin d'un cube « Sol » (cube unité étiré, sans rotation propre autre que celle de la salle).
    public void HabillerSol(Transform cube)
    {
        if (dalles.Count == 0) return;
        var r = cube.GetComponent<Renderer>();
        if (r == null) return;
        // Le cube reste dessiné sous les dalles, en terre sombre : les dalles cassées laissent voir la terre
        // (et non le vide noir sous l'étage).
        bool deja = DejaHabille(cube);
        if (sousSol != null) { r.enabled = true; r.sharedMaterial = sousSol; } else r.enabled = false;
        if (deja) return;
        var t = new GameObject("Dalles").transform;
        t.SetParent(cube.parent, false);
        t.localPosition = cube.localPosition + new Vector3(0f, cube.localScale.y * 0.5f, 0f); // dessus du sol
        t.localRotation = cube.localRotation;
        float w = cube.localScale.x, h = cube.localScale.z;
        int nx = Mathf.Max(1, Mathf.RoundToInt(w / coteDalle)), nz = Mathf.Max(1, Mathf.RoundToInt(h / coteDalle));
        float dx = w / nx, dz = h / nz;
        var obstacles = ObstaclesAuSol(cube.parent, cube);
        var piecesNettes = new List<Piece>();
        foreach (var d in dalles) if (d.modele != null && !Vegetal(d)) piecesNettes.Add(d);
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                var centre = new Vector3(-w * 0.5f + dx * (i + 0.5f), 0f, -h * 0.5f + dz * (k + 0.5f));
                var monde = t.TransformPoint(centre);
                float u = Hasard(Mathf.RoundToInt(monde.x * 2f), Mathf.RoundToInt(monde.z * 2f), 1);
                var p = Tirer(dalles, u);
                if (p == null) continue;
                // Herbes : seulement en plein sol, loin des murs et de tout ce qui est posé dessus.
                bool bord = i == 0 || k == 0 || i == nx - 1 || k == nz - 1;
                if (Vegetal(p) && piecesNettes.Count > 0 && (bord || Gene(obstacles, monde, dx, dz)))
                    p = Tirer(piecesNettes, u);
                Poser(p, t, "Dalle", centre, new Vector3(dx, 0f, dz), Quaternion.Euler(0f, 90f * (int)(Hasard((int)monde.x, (int)monde.z, 7) * 4f), 0f), true);
            }
    }

    // Des dalles sont déjà posées sur ce cube (objet « Dalles » voisin, au même endroit).
    static bool DejaHabille(Transform cube)
    {
        if (cube.parent == null) return false;
        foreach (Transform t in cube.parent)
            if (t.name == "Dalles" && Mathf.Abs(t.localPosition.x - cube.localPosition.x) < 0.01f && Mathf.Abs(t.localPosition.z - cube.localPosition.z) < 0.01f)
                return true;
        return false;
    }

    public static bool Vegetal(Piece p) => p.vegetal || (p.modele != null && p.modele.name.ToLower().Contains("weed"));

    // Boîtes de ce qui est posé au sol dans un espace (tapis, statues, obstacles…), hors sols et dalles.
    static List<Bounds> ObstaclesAuSol(Transform espace, Transform sol)
    {
        var l = new List<Bounds>();
        float y0 = sol.position.y + sol.lossyScale.y * 0.5f;
        foreach (var r in espace.GetComponentsInChildren<Renderer>(true))
        {
            if (r.transform == sol || r.name == "Sol" || r is ParticleSystemRenderer) continue;
            if (SousDalles(r.transform)) continue;
            var b = r.bounds;
            if (b.min.y > y0 + 0.6f) continue; // accroché en hauteur
            l.Add(b);
        }
        return l;
    }

    static bool SousDalles(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Dalles" || t.name == "Vegetation" || t.name == "Plante" || t.name == "Lierre") return true;
        return false;
    }

    static bool Gene(List<Bounds> obstacles, Vector3 centre, float dx, float dz)
    {
        var b = new Bounds(centre + Vector3.up * 0.15f, new Vector3(Mathf.Max(dx, dz) + 0.3f, 0.4f, Mathf.Max(dx, dz) + 0.3f));
        foreach (var o in obstacles) if (o.Intersects(b)) return true;
        return false;
    }

    // Retire les herbes mal placées (contre un mur, sous un tapis ou un obstacle) des dalles déjà posées
    // dans un espace (prefab de salle) : la dalle est remplacée par une dalle nette. Renvoie le nombre changé.
    public int NettoyerHerbes(Transform espace, System.Func<Vector3, bool> presDuMur)
    {
        var nettes = new List<Piece>();
        foreach (var d in dalles) if (d.modele != null && !Vegetal(d)) nettes.Add(d);
        if (nettes.Count == 0) return 0;
        int n = 0;
        foreach (var conteneur in espace.GetComponentsInChildren<Transform>(true))
        {
            if (conteneur == null || conteneur.name != "Dalles") continue; // null : dalle remplacée juste avant
            var sol = conteneur.parent;
            var obstacles = new List<Bounds>();
            foreach (var r in espace.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "Sol" || SousDalles(r.transform) || r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.min.y > conteneur.position.y + 0.6f) continue;
                obstacles.Add(b);
            }
            var dallesAChanger = new List<Transform>();
            foreach (Transform d in conteneur)
            {
                bool herbe = false;
                foreach (var mf in d.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.name.ToLower().Contains("weed")) herbe = true;
                if (!herbe) foreach (Transform c in d) if (c.name.ToLower().Contains("weed")) herbe = true;
                if (!herbe) continue;
                var rb = new Bounds(d.position, Vector3.zero);
                bool premier = true;
                foreach (var r in d.GetComponentsInChildren<Renderer>(true)) { if (premier) { rb = r.bounds; premier = false; } else rb.Encapsulate(r.bounds); }
                var centre = new Vector3(rb.center.x, conteneur.position.y, rb.center.z);
                if (presDuMur(centre) || Gene(obstacles, centre, rb.size.x * 0.8f, rb.size.z * 0.8f)) dallesAChanger.Add(d);
            }
            foreach (var d in dallesAChanger)
            {
                var rb = new Bounds(d.position, Vector3.zero);
                bool premier = true;
                foreach (var r in d.GetComponentsInChildren<Renderer>(true)) { if (premier) { rb = r.bounds; premier = false; } else rb.Encapsulate(r.bounds); }
                var centreLocal = conteneur.InverseTransformPoint(new Vector3(rb.center.x, conteneur.position.y, rb.center.z));
                var taille = conteneur.InverseTransformVector(new Vector3(rb.size.x, 0f, rb.size.z));
                var p = Tirer(nettes, Hasard(Mathf.RoundToInt(rb.center.x * 2f), Mathf.RoundToInt(rb.center.z * 2f), 9));
                Poser(p, conteneur, "Dalle", new Vector3(centreLocal.x, 0f, centreLocal.z), new Vector3(Mathf.Abs(taille.x), 0f, Mathf.Abs(taille.z)), d.localRotation, true);
                if (Application.isPlaying) Destroy(d.gameObject); else DestroyImmediate(d.gameObject);
                n++;
            }
        }
        return n;
    }

    // Les tapis (cubes plats « Tapis ») passent au-dessus des dalles, une seule fois.
    // Les anciens décors plats du sol (dallages, marches peintes, tablier de pont : cubes de 2 cm posés à
    // 1 cm) sont au niveau des joints des dalles et se mélangent avec elles (facettes qui se chevauchent) :
    // ils ne sont plus dessinés. Les ombres des fausses portes passent au-dessus des dalles.
    public static void PoserTapisSurDalles(Transform racine)
    {
        foreach (var r in racine.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "Tapis")
            {
                r.transform.localPosition += new Vector3(0f, 0.07f, 0f);
                r.name = "Tapis (sur dalles)";
                continue;
            }
            if (r.name == "Ombre" && r.transform.localPosition.y < 0.05f)
            {
                r.transform.localPosition += new Vector3(0f, 0.06f, 0f);
                continue;
            }
            if (r.name == "Sol" || r.name.StartsWith("Tapis") || r is ParticleSystemRenderer || SousDalles(r.transform)) continue;
            if (!(r is MeshRenderer) || !r.enabled) continue;
            var b = r.bounds;
            float sol = racine.position.y;
            if (b.size.y < 0.05f && b.max.y < sol + 0.06f && b.min.y > sol - 0.05f) r.enabled = false;
        }
    }

    // ---------- Murs ----------

    // Dessin d'un mur (centre au sol du mur, repère du parent) : longueur le long de x local (z si longZ).
    // Mur bas avec shader de coupe : le même mur que les autres (3 m), coupé net à « hauteur ».
    public GameObject Mur(Transform parent, string nom, Vector3 centreAuSol, float longueur, float hauteur, bool longZ, bool bas, Vector3 interieur, bool torches = true)
    {
        bool coupe = bas && shaderCoupe != null;
        var liste = bas && !coupe ? mursBas : mursHauts;
        if (liste.Count == 0) return null;
        var go = new GameObject(nom).transform;
        go.SetParent(parent, false);
        go.localPosition = centreAuSol;
        go.localRotation = longZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        float module = bas && !coupe ? longueurMurBas : longueurMurHaut;
        float hDessin = coupe ? GenerateurEtage.MurHaut : hauteur;
        int n = Mathf.Max(1, Mathf.RoundToInt(longueur / module));
        float seg = longueur / n;
        var origine = parent.TransformPoint(centreAuSol);
        var dedans = go.InverseTransformDirection(parent.TransformDirection(interieur)).normalized;
        for (int i = 0; i < n; i++)
        {
            float x = -longueur * 0.5f + seg * (i + 0.5f);
            // Même tirage pour un mur et son double coupé : ils se ressemblent.
            var p = Tirer(liste, Hasard(Mathf.RoundToInt(origine.x) + i * 7, Mathf.RoundToInt(origine.z) - i * 3, bas && !coupe ? 3 : 2));
            if (p != null) Poser(p, go, "Module", new Vector3(x, hDessin * 0.5f, 0f), new Vector3(seg, hDessin, epaisseurVisuelle), Quaternion.identity, false);
            if (!torches) continue;
            PiedDeMur(go, origine, i, x, seg, dedans);
            Racine(go, origine, i, x, seg, dedans);
            bool decorIci = false;
            // Mur coupé (côté caméra) : la torche existe toujours, seule sa lumière reste (le mur est coupé pour
            // qu'on voie le jeu, pas parce qu'il n'y a rien dessus).
            if (coupe)
            {
                if (i % 2 == 0 && torche.modele != null) LumiereTorche(go, x, dedans);
                else Lierre(go, origine, i, x, seg, dedans); // coupé avec le mur, comme le reste
                MousseMurale(go, origine, i, x, seg, dedans);
                continue;
            }
            if (bas || hauteur < GenerateurEtage.MurHaut - 0.01f) { MousseMurale(go, origine, i, x, seg, dedans); continue; }
            // Une torche un module sur deux (en commençant par le premier), sinon peut-être un décor.
            DecorMural decor = null;
            if (i % 2 == 0 && torche.modele != null) PoserTorche(go, x, dedans);
            else if (decorsMuraux.Count > 0 && Hasard(Mathf.RoundToInt(origine.x) + i, Mathf.RoundToInt(origine.z) + i, 5) < chanceDecor)
            {
                decor = TirerDecor(Hasard(Mathf.RoundToInt(origine.x) - i, Mathf.RoundToInt(origine.z) + 3 * i, 6));
                if (decor != null) { ContreLeMur(decor, go, "Decor mural", x, dedans); decorIci = true; }
            }
            if (!decorIci && i % 2 == 1) Lierre(go, origine, i, x, seg, dedans);
            // Pas de mousse derrière un meuble posé au sol contre le mur (étagère) : elle le traverserait.
            if (decor == null || decor.hauteur > 0.5f) MousseMurale(go, origine, i, x, seg, dedans);
        }
        if (coupe) Couper(go.gameObject, hauteur, longueur);
        // Mousse sur le dessus du mur, posée après la coupe (sinon coupée avec lui) : sur l'arase des murs bas.
        if (torches && moussesCrete.Count > 0)
            for (int i = 0; i < n; i++)
                MousseCrete(go, origine, i, -longueur * 0.5f + seg * (i + 0.5f), seg, hauteur + (coupe && arase != null ? 0.02f : 0f), dedans);
        return go.gameObject;
    }

    // ---------- Végétation ----------

    void PiedDeMur(Transform mur, Vector3 origine, int i, float x, float seg, Vector3 dedans)
    {
        if (plantesPiedDeMur.Count == 0) return;
        int ox = Mathf.RoundToInt(origine.x), oz = Mathf.RoundToInt(origine.z);
        for (int k = 0; k < 2; k++)
        {
            if (Hasard(ox + i * 13 + k, oz - i * 5, 20 + k) >= chancePiedDeMur * (k == 0 ? 1f : 0.5f)) continue;
            var p = Tirer(plantesPiedDeMur, Hasard(ox - i, oz + i * 11 + k, 22));
            if (p == null) continue;
            float dx = (Hasard(ox + i, oz + k, 23) - 0.5f) * seg * 0.8f;
            float recul = epaisseurVisuelle * 0.5f + 0.2f + Hasard(ox, oz + i + k, 24) * 0.25f;
            Plante(p, mur, new Vector3(x + dx, 0f, 0f) + dedans * recul, Hasard(ox + k, oz - i, 25), "Plante");
        }
    }

    void Lierre(Transform mur, Vector3 origine, int i, float x, float seg, Vector3 dedans)
    {
        if (lierres.Count == 0) return;
        int ox = Mathf.RoundToInt(origine.x), oz = Mathf.RoundToInt(origine.z);
        if (Hasard(ox + i * 3, oz + i * 7, 30) >= chanceLierre) return;
        var p = Tirer(lierres, Hasard(ox - i * 3, oz, 31));
        if (p == null) return;
        float dx = (Hasard(ox, oz - i, 32) - 0.5f) * seg * 0.5f;
        var env = Envelopper(p.modele, mur, "Lierre");
        env.localRotation = Quaternion.LookRotation(dedans);
        float e = Mathf.Lerp(echellePlantes.x, echellePlantes.y, Hasard(ox + 1, oz + i, 33));
        env.localScale = new Vector3(e, e, 1f);
        env.localPosition = new Vector3(x + dx, GenerateurEtage.MurHaut - 0.02f, 0f) + dedans * (epaisseurVisuelle * 0.5f);
    }

    // Racines qui sortent du mur et rampent vers l'intérieur.
    void Racine(Transform mur, Vector3 origine, int i, float x, float seg, Vector3 dedans)
    {
        if (racines.Count == 0) return;
        int ox = Mathf.RoundToInt(origine.x), oz = Mathf.RoundToInt(origine.z);
        if (Hasard(ox + i * 5, oz - i * 9, 50) >= chanceRacine) return;
        var p = Tirer(racines, Hasard(ox - i * 7, oz + i, 51));
        if (p == null) return;
        float dx = (Hasard(ox + i, oz - i * 3, 52) - 0.5f) * seg * 0.6f;
        var env = Envelopper(p.modele, mur, "Racine");
        env.localRotation = Quaternion.LookRotation(dedans);
        float e = Mathf.Lerp(0.85f, 1.2f, Hasard(ox - 2, oz + i, 53));
        env.localScale = Vector3.one * e;
        env.localPosition = new Vector3(x + dx, 0f, 0f) + dedans * (epaisseurVisuelle * 0.5f);
    }

    // Mousse humide plaquée au bas du mur.
    void MousseMurale(Transform mur, Vector3 origine, int i, float x, float seg, Vector3 dedans)
    {
        if (moussesMurales.Count == 0) return;
        int ox = Mathf.RoundToInt(origine.x), oz = Mathf.RoundToInt(origine.z);
        if (Hasard(ox - i * 11, oz + i * 3, 55) >= chanceMousseMurale) return;
        var p = Tirer(moussesMurales, Hasard(ox + i * 2, oz - i, 56));
        if (p == null) return;
        float dx = (Hasard(ox - i, oz + i * 5, 57) - 0.5f) * seg * 0.5f;
        var env = Envelopper(p.modele, mur, "Mousse murale");
        env.localRotation = Quaternion.LookRotation(dedans);
        float e = Mathf.Lerp(0.8f, 1.25f, Hasard(ox + 3, oz - i, 58));
        env.localScale = new Vector3(e * Mathf.Min(1.4f, seg / 1.6f), e, 1f);
        env.localPosition = new Vector3(x + dx, 0f, 0f) + dedans * (epaisseurVisuelle * 0.5f);
    }

    // Mousse sur le dessus du mur (y : dessus du mur dans le repère du mur). Même tirage pour un mur haut et son
    // double bas (mur qui s'abaisse) : la mousse descend avec lui.
    void MousseCrete(Transform mur, Vector3 origine, int i, float x, float seg, float y, Vector3 dedans)
    {
        int ox = Mathf.RoundToInt(origine.x), oz = Mathf.RoundToInt(origine.z);
        if (Hasard(ox + i * 17, oz + i * 13, 60) >= chanceMousseCrete) return;
        var p = Tirer(moussesCrete, Hasard(ox - i * 5, oz - i * 7, 61));
        if (p == null) return;
        float dx = (Hasard(ox + i * 3, oz + i, 62) - 0.5f) * seg * 0.4f;
        var env = Envelopper(p.modele, mur, "Mousse de crete");
        env.localRotation = Quaternion.LookRotation(dedans);
        float e = Mathf.Lerp(0.85f, 1.3f, Hasard(ox - 5, oz + i, 63));
        // Le modèle est fait pour un mur de 0,4 m d'épaisseur (le long de z).
        env.localScale = new Vector3(e * Mathf.Min(1f, seg / 1.8f), e, epaisseurVisuelle / 0.4f);
        env.localPosition = new Vector3(x + dx, y, 0f);
    }

    void Plante(Piece p, Transform parent, Vector3 pos, float u, string nom)
    {
        var env = Envelopper(p.modele, parent, nom);
        env.localRotation = Quaternion.Euler(0f, u * 360f, 0f);
        env.localScale = Vector3.one * Mathf.Lerp(echellePlantes.x, echellePlantes.y, Mathf.Repeat(u * 7.3f, 1f));
        env.localPosition = pos;
    }

    // Sème herbes, mousses et fleurs sur un sol (cube « Sol », dessiné ou non) : loin de ses bords et de tout
    // ce qui est posé au sol. Rangées dans « Vegetation », à côté du sol.
    public void SemerSol(Transform cube)
    {
        float w = cube.localScale.x, h = cube.localScale.z;
        int n = plantesSol.Count > 0 && w >= 2.5f && h >= 2.5f ? Mathf.RoundToInt(w * h * densiteSol) : 0;
        bool fissures = herbesFissures.Count > 0 && densiteFissures > 0f && dalles.Count > 0;
        if (n <= 0 && !fissures) return;
        var t = new GameObject("Vegetation").transform;
        t.SetParent(cube.parent, false);
        t.localPosition = cube.localPosition + new Vector3(0f, cube.localScale.y * 0.5f, 0f);
        t.localRotation = cube.localRotation;
        var obstacles = ObstaclesAuSol(cube.parent, cube);
        var o = cube.position;
        int ox = Mathf.RoundToInt(o.x * 3f), oz = Mathf.RoundToInt(o.z * 3f);
        for (int k = 0; k < n; k++)
        {
            float u = Hasard(ox + k * 17, oz - k * 29, 40), v = Hasard(ox - k * 31, oz + k * 13, 41);
            var pos = new Vector3((u - 0.5f) * (w - 1.6f), 0.01f, (v - 0.5f) * (h - 1.6f));
            var monde = t.TransformPoint(pos);
            if (Gene(obstacles, monde, 0.5f, 0.5f)) continue;
            var p = Tirer(plantesSol, Hasard(ox + k, oz + k * 3, 42));
            if (p == null) continue;
            // Herbes, fleurs : elles sortent d'une rainure entre deux pierres (la plus proche), pas du milieu d'une
            // pierre. Les plaques de mousse restent où elles tombent.
            if (!p.modele.name.StartsWith("Mousse") && DansUneRainure(cube, t, ref pos) && Gene(obstacles, t.TransformPoint(pos), 0.5f, 0.5f)) continue;
            Plante(p, t, pos, Hasard(ox - k, oz - k, 43), "Plante");
        }
        if (fissures) SemerFissures(cube, t, obstacles);
    }

    // Herbes dans les vraies rainures des dalles (lues dans le mesh de chaque modèle de dalle, cassées comprises) :
    // sur une partie des dalles, une à trois rainures qui se touchent (l'herbe suit le réseau de fissures), loin
    // de ce qui est posé au sol. Les dalles qui ont déjà des herbes (modèle « weeds ») restent telles quelles.
    void SemerFissures(Transform cube, Transform t, List<Bounds> obstacles)
    {
        foreach (Transform conteneur in cube.parent)
        {
            if (conteneur.name != "Dalles" || Mathf.Abs(conteneur.localPosition.x - cube.localPosition.x) > 0.01f || Mathf.Abs(conteneur.localPosition.z - cube.localPosition.z) > 0.01f) continue;
            foreach (Transform dalle in conteneur)
            {
                var mf = dalle.GetComponentInChildren<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name.ToLower().Contains("weed")) continue;
                var joints = Rainures(mf.sharedMesh);
                if (joints.Count == 0) continue;
                var c = dalle.position;
                int hx = Mathf.RoundToInt(c.x * 4f), hz = Mathf.RoundToInt(c.z * 4f);
                if (Hasard(hx, hz, 70) >= densiteFissures) continue;
                var choisis = new List<int> { (int)(Hasard(hx, hz, 71) * joints.Count) % joints.Count };
                int nombre = 1 + (int)(Hasard(hx, hz, 72) * 3f);
                // Rainures voisines : celles qui touchent une rainure déjà choisie.
                for (int essai = 0; choisis.Count < nombre && essai < joints.Count; essai++)
                {
                    int i = (choisis[0] + 1 + (int)(Hasard(hx + essai, hz, 78) * joints.Count)) % joints.Count;
                    if (choisis.Contains(i)) continue;
                    foreach (int ch in choisis)
                        if (Touche(joints[i], joints[ch])) { choisis.Add(i); break; }
                }
                for (int k = 0; k < choisis.Count; k++)
                {
                    var j = joints[choisis[k]];
                    var a = t.InverseTransformPoint(mf.transform.TransformPoint(j.a));
                    var b = t.InverseTransformPoint(mf.transform.TransformPoint(j.b));
                    var d = b - a; d.y = 0f;
                    float longueur = d.magnitude;
                    if (longueur < 0.05f) continue;
                    int s = hx * 7 + k, s2 = hz * 3 - k;
                    float part = Mathf.Lerp(0.55f, 1f, Hasard(s, s2, 73)), glisse = (Hasard(s, s2, 74) - 0.5f) * (1f - part);
                    var pos = (a + b) * 0.5f + d * glisse;
                    if (Gene(obstacles, t.TransformPoint(pos), 0.3f, 0.3f)) continue;
                    var p = Tirer(herbesFissures, Hasard(s, s2, 75));
                    if (p == null) continue;
                    var env = Envelopper(p.modele, t, "Fissure");
                    // Dans un sens ou dans l'autre le long de la rainure (le modèle n'est pas symétrique).
                    env.localRotation = Quaternion.FromToRotation(Vector3.right, (Hasard(s, s2, 76) < 0.5f ? -d : d) / longueur);
                    float e = Mathf.Lerp(0.85f, 1.2f, Hasard(s, s2, 77));
                    env.localScale = new Vector3(longueur * part, e, e);
                    env.localPosition = pos;
                }
            }
        }
    }

    // Ramène pos (repère de t) au point le plus proche d'une rainure des dalles de ce sol, à moins de 0,8 m.
    bool DansUneRainure(Transform cube, Transform t, ref Vector3 pos)
    {
        var monde = t.TransformPoint(pos);
        float meilleur = 0.8f * 0.8f;
        Vector3 trouve = Vector3.zero;
        bool ok = false;
        foreach (Transform conteneur in cube.parent)
        {
            if (conteneur.name != "Dalles" || Mathf.Abs(conteneur.localPosition.x - cube.localPosition.x) > 0.01f || Mathf.Abs(conteneur.localPosition.z - cube.localPosition.z) > 0.01f) continue;
            foreach (Transform dalle in conteneur)
            {
                if ((dalle.position - monde).sqrMagnitude > 9f) continue; // dalles de 2 m : seulement les voisines
                var mf = dalle.GetComponentInChildren<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                foreach (var r in Rainures(mf.sharedMesh))
                {
                    var a = mf.transform.TransformPoint(r.a);
                    var b = mf.transform.TransformPoint(r.b);
                    var ab = b - a;
                    var q = a + ab * Mathf.Clamp01(Vector3.Dot(monde - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    var dq = q - monde; dq.y = 0f;
                    if (dq.sqrMagnitude < meilleur) { meilleur = dq.sqrMagnitude; trouve = q; ok = true; }
                }
            }
        }
        if (ok) pos = t.InverseTransformPoint(trouve);
        return ok;
    }

    struct Rainure { public Vector3 a, b; }

    static bool Touche(Rainure r, Rainure s)
    {
        const float e = 0.03f;
        return (r.a - s.a).sqrMagnitude < e * e || (r.a - s.b).sqrMagnitude < e * e || (r.b - s.a).sqrMagnitude < e * e || (r.b - s.b).sqrMagnitude < e * e;
    }

    static readonly Dictionary<Mesh, List<Rainure>> rainures = new Dictionary<Mesh, List<Rainure>>();

    // Fond des rainures d'un modèle de dalle (repère du mesh) : arêtes dont les deux bouts sont au fond d'une
    // rainure (hauteurJoints, à 8 mm près) et assez longues. Mesh en Read/Write (sinon : aucune).
    List<Rainure> Rainures(Mesh m)
    {
        if (rainures.TryGetValue(m, out var l)) return l;
        l = new List<Rainure>();
        rainures[m] = l;
        if (!m.isReadable) return l;
        var v = m.vertices;
        var tri = m.triangles;
        bool Fond(Vector3 p) => Mathf.Abs(p.y - hauteurJoints) < 0.008f;
        for (int i = 0; i < tri.Length; i += 3)
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = v[tri[i + k]], b = v[tri[i + (k + 1) % 3]];
                if (!Fond(a) || !Fond(b)) continue;
                if (new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude < 0.15f * 0.15f) continue;
                var r = new Rainure { a = a, b = b };
                bool deja = false;
                foreach (var o in l)
                    if (((o.a - a).sqrMagnitude < 1e-4f && (o.b - b).sqrMagnitude < 1e-4f) || ((o.a - b).sqrMagnitude < 1e-4f && (o.b - a).sqrMagnitude < 1e-4f)) { deja = true; break; }
                if (!deja) l.Add(r);
            }
        return l;
    }

    Transform ContreLeMur(DecorMural d, Transform mur, string nom, float x, Vector3 dedans)
    {
        var b = Bornes(d.modele);
        var rot = Quaternion.LookRotation(dedans);
        var env = Envelopper(d.modele, mur, nom);
        env.localRotation = rot;
        env.localScale = Vector3.one * d.echelle;
        var face = new Vector3(x, d.hauteur, 0f) + dedans * (epaisseurVisuelle * 0.5f);
        env.localPosition = face - rot * new Vector3(b.center.x, 0f, b.min.z) * d.echelle;
        return env;
    }

    void PoserTorche(Transform mur, float x, Vector3 dedans)
    {
        ContreLeMur(torche, mur, "Torche", x, dedans);
        var l = LumiereTorche(mur, x, dedans);
        if (materiauFlamme != null) Flamme(mur, l.transform.localPosition - dedans * 0.3f - Vector3.up * 0.25f);
    }

    Light LumiereTorche(Transform mur, float x, Vector3 dedans)
    {
        var l = new GameObject("Flamme").AddComponent<Light>();
        l.transform.SetParent(mur, false);
        l.transform.localPosition = new Vector3(x, torche.hauteur + hauteurFlamme, 0f) + dedans * (epaisseurVisuelle * 0.5f + 0.45f);
        l.type = LightType.Point;
        l.color = couleurFlamme;
        l.intensity = intensiteTorche;
        l.range = porteeTorche * ReglagesPerf.Portee;
        l.shadows = LightShadows.None;
        // Toujours par pixel : avec un nombre limité de lumières par objet, chaque dalle gardait les plus
        // fortes à cet instant, et le vacillement les faisait changer d'une image à l'autre (sol en damier).
        l.renderMode = LightRenderMode.ForcePixel;
        l.gameObject.AddComponent<FlammeVacillante>();
        return l;
    }

    // Petite flamme vive (particules additives) au bout de la torche.
    void Flamme(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Feu");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f, 0.9f), new Color(1f, 0.45f, 0.12f, 0.8f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 24;
        var em = ps.emission;
        em.rateOverTime = 30f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 8f;
        sh.radius = 0.04f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var taille = ps.sizeOverLifetime;
        taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rd = go.GetComponent<ParticleSystemRenderer>();
        rd.sharedMaterial = materiauFlamme;
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rd.receiveShadows = false;
        ps.Play(true);
    }

    // Coupe net un mur à « hauteur » (au-dessus de son pied) : matériaux « Mur coupe » et arase sur le dessus.
    void Couper(GameObject mur, float hauteur, float longueur)
    {
        float y = mur.transform.position.y + hauteur;
        var bloc = new MaterialPropertyBlock();
        foreach (var r in mur.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = MateriauCoupe(mats[i]);
            r.sharedMaterials = mats;
            r.GetPropertyBlock(bloc);
            bloc.SetFloat("_CoupeY", y);
            r.SetPropertyBlock(bloc);
        }
        if (arase == null) return;
        var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
        a.name = "Arase";
        if (Application.isPlaying) Destroy(a.GetComponent<Collider>()); else DestroyImmediate(a.GetComponent<Collider>());
        a.transform.SetParent(mur.transform, false);
        a.transform.localPosition = new Vector3(0f, hauteur - 0.02f, 0f);
        a.transform.localScale = new Vector3(longueur, 0.04f, epaisseurVisuelle + 0.04f);
        var ra = a.GetComponent<Renderer>();
        ra.sharedMaterial = arase;
        ra.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Un objet (porte, battant…) coupé à la hauteur monde y ; y très haut = entier.
    public void CouperA(GameObject objet, float yMonde)
    {
        if (shaderCoupe == null) return;
        var bloc = new MaterialPropertyBlock();
        foreach (var r in objet.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = MateriauCoupe(mats[i]);
            r.sharedMaterials = mats;
            r.GetPropertyBlock(bloc);
            bloc.SetFloat("_CoupeY", yMonde);
            r.SetPropertyBlock(bloc);
        }
    }

    static readonly Dictionary<Material, Material> coupes = new Dictionary<Material, Material>();

    Material MateriauCoupe(Material m)
    {
        if (m == null || m.shader == shaderCoupe) return m;
        if (coupes.TryGetValue(m, out var c) && c != null) return c;
        c = new Material(shaderCoupe) { name = m.name + " (coupe)" };
        if (m.HasProperty("_MainTex")) { c.mainTexture = m.mainTexture; c.mainTextureScale = m.mainTextureScale; c.mainTextureOffset = m.mainTextureOffset; }
        if (m.HasProperty("_Color")) c.color = m.color;
        if (m.HasProperty("_Glossiness")) c.SetFloat("_Glossiness", m.GetFloat("_Glossiness"));
        if (m.HasProperty("_Metallic")) c.SetFloat("_Metallic", m.GetFloat("_Metallic"));
        coupes[m] = c;
        return c;
    }

    // ---------- Portes ----------

    // Pose le modèle de porte double et ses jambages (repère de la porte : +z vers l'extérieur, x le long du mur).
    // bas : porte dans un mur bas (côté caméra) ; les jambages s'arrêtent alors à la hauteur du mur.
    public void PorteDouble(Transform porte, float largeurOuverture, bool bas, out Transform gauche, out Transform droite)
    {
        var go = Instantiate(porteDouble, porte);
        go.name = "Porte double";
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        gauche = go.transform.Find("Battant G");
        droite = go.transform.Find("Battant D");
        float l = largeurOuverture * 0.5f - demiLargeurBattants;
        if (l <= 0.01f || mursHauts.Count == 0) return;
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * (demiLargeurBattants + l * 0.5f);
            float hj = bas ? GenerateurEtage.MurBas : hauteurJambages;
            var p = Tirer(mursHauts, 0f);
            if (p != null) Poser(p, porte, "Jambage", new Vector3(x, hj * 0.5f, 0f), new Vector3(l, hj, epaisseurVisuelle + 0.1f), Quaternion.identity, false);
            // Collider du jambage (le passage se resserre un peu entre les deux).
            var c = new GameObject("Jambage (collider)").AddComponent<BoxCollider>();
            c.transform.SetParent(porte, false);
            c.center = new Vector3(x, hj * 0.5f, 0f);
            c.size = new Vector3(l, hj, 0.3f);
        }
    }

    // ---------- Lumière d'ambiance d'une zone ----------

    // Une lumière douce au-dessus de chaque rectangle de la zone (repère de l'étage), rangée sous la zone.
    public void Eclairer(Transform zone, Transform repere, IEnumerable<RectInt> rects)
    {
        if (intensiteAmbianceSalle <= 0f) return;
        foreach (var r in rects)
        {
            float cote = Mathf.Max(r.width, r.height);
            var l = new GameObject("Lumiere de salle").AddComponent<Light>();
            l.transform.position = repere.TransformPoint(new Vector3(r.center.x, 2.5f + cote * 0.15f, r.center.y));
            l.transform.SetParent(zone, true);
            l.type = LightType.Point;
            l.color = couleurAmbianceSalle;
            l.intensity = intensiteAmbianceSalle;
            l.range = (cote * 0.75f + 3f) * ReglagesPerf.Portee;
            l.shadows = LightShadows.None;
            // Toujours par pixel : sinon chaque dalle choisit ses lumières à part (taches, clignotements).
            l.renderMode = LightRenderMode.ForcePixel;
        }
    }

    // Pose le modèle pour qu'il remplisse la boîte (centre, taille) ; taille.y = 0 : garde ses proportions en
    // hauteur (sols) et met son origine (dessus d'une dalle) à centre.y.
    static void Poser(Piece p, Transform parent, string nom, Vector3 centre, Vector3 taille, Quaternion rot, bool dessus)
    {
        var b = Bornes(p.modele);
        // Rotation d'un quart de tour : on échange x et z de la taille visée.
        bool quart = Mathf.Abs(Vector3.Dot(rot * Vector3.right, Vector3.forward)) > 0.5f;
        var t = quart ? new Vector3(taille.z, taille.y, taille.x) : taille;
        float sx = t.x / Mathf.Max(0.01f, b.size.x), sz = t.z / Mathf.Max(0.01f, b.size.z);
        float sy = taille.y > 0f ? taille.y / Mathf.Max(0.01f, b.size.y) : (sx + sz) * 0.5f;
        var s = new Vector3(sx, sy, sz);
        var go = Envelopper(p.modele, parent, nom);
        go.localRotation = rot;
        go.localScale = s;
        // Sol : l'origine du modèle (dessus de la dalle) au niveau du sol, les herbes peuvent dépasser.
        var ancre = dessus ? new Vector3(b.center.x, 0f, b.center.z) : b.center;
        go.localPosition = centre - rot * Vector3.Scale(ancre, s);
    }

    // Une enveloppe (vide) porte la rotation et l'échelle voulues ; le modèle y garde sa rotation et son
    // échelle d'import. Les colliders du modèle sont retirés (ceux du générateur restent).
    static Transform Envelopper(GameObject modele, Transform parent, string nom)
    {
        var env = new GameObject(nom).transform;
        env.SetParent(parent, false);
        GameObject go = null;
#if UNITY_EDITOR
        // Dans l'éditeur (dalles posées dans les prefabs) : on garde le lien avec le modèle du pack.
        if (!Application.isPlaying) go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(modele, env);
#endif
        if (go == null) go = Instantiate(modele, env);
        go.transform.localPosition = Vector3.zero;
        foreach (var c in go.GetComponentsInChildren<Collider>())
        {
            if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        }
        return env;
    }

    static readonly Dictionary<GameObject, Bounds> bornes = new Dictionary<GameObject, Bounds>();

    // Boîte des meshes du modèle dans le repère de l'enveloppe (rotation et échelle d'import comprises).
    static Bounds Bornes(GameObject modele)
    {
        if (bornes.TryGetValue(modele, out var b)) return b;
        bool vide = true;
        var r = modele.transform;
        var racine = Matrix4x4.TRS(Vector3.zero, r.localRotation, r.localScale) * r.worldToLocalMatrix;
        foreach (var mf in modele.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var m = racine * mf.transform.localToWorldMatrix;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = m.MultiplyPoint3x4(c);
                if (vide) { b = new Bounds(w, Vector3.zero); vide = false; } else b.Encapsulate(w);
            }
        }
        if (vide) b = new Bounds(Vector3.zero, Vector3.one);
        bornes[modele] = b;
        return b;
    }

    DecorMural TirerDecor(float u)
    {
        float total = 0f;
        foreach (var d in decorsMuraux) if (d.modele != null) total += d.poids;
        if (total <= 0f) return null;
        u *= total;
        foreach (var d in decorsMuraux)
        {
            if (d.modele == null) continue;
            if (u < d.poids) return d;
            u -= d.poids;
        }
        return null;
    }

    static Piece Tirer(List<Piece> liste, float u)
    {
        float total = 0f;
        foreach (var p in liste) if (p.modele != null) total += p.poids;
        if (total <= 0f) return null;
        u *= total;
        foreach (var p in liste)
        {
            if (p.modele == null) continue;
            if (u < p.poids) return p;
            u -= p.poids;
        }
        return liste[liste.Count - 1].modele != null ? liste[liste.Count - 1] : null;
    }

    // Hasard reproductible (même salle, même seed : même dessin).
    static float Hasard(int x, int y, int sel)
    {
        unchecked
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(sel * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (h & 0xFFFFFF) / 16777216f;
        }
    }
}
