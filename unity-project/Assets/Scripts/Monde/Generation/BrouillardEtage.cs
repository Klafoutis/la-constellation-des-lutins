using System.Collections.Generic;
using UnityEngine;

// Brouillard de l'étage généré, façon Project Zomboid (posé par GenerateurEtage sur l'objet Etage).
// - Une zone (salle, couloir…) non découverte est cachée : ses Renderers et ses lumières sont coupés.
//   Elle est découverte dès qu'un lutin y entre et reste visible ensuite (en duo : ce qu'a vu l'un ou l'autre).
//   Le palier de départ est découvert d'office ; le petit décor d'une fausse porte l'est avec sa salle.
// - Aperçu : derrière chaque porte ou passage d'une zone découverte, une petite tache de sol sombre
//   (3 × 3 m, qui se perd dans le noir) montre qu'il y a quelque chose de l'autre côté.
// - Roche : un grand plan de pierre sombre, au niveau du haut des murs, dessiné en premier et au plus loin
//   (shader « Monde/Roche (fond) »). Il ne cache donc jamais rien : les zones découvertes (sols, murs, décor,
//   lutins, ennemis) s'affichent toujours par-dessus, et une zone cachée, qui n'est pas dessinée, laisse voir la
//   roche à sa place. Pas de découpe ni de marche : le brouillard ne fait que montrer ou cacher les zones.
// - Pans de mur haut abaissables (Abaissable) : passent à 1 m quand l'espace qu'ils cachent est découvert.
public class BrouillardEtage : MonoBehaviour
{
    // Ouverture entre deux zones : les cases de l'aperçu de chaque côté (repère de l'étage).
    public class Lien
    {
        public ZoneEtage a, b;
        public List<Vector2Int> apercuDansA = new List<Vector2Int>(), apercuDansB = new List<Vector2Int>();
        public Vector2Int versB; // direction de a vers b à travers l'ouverture
        internal GameObject objetDansA, objetDansB;
    }

    // Pan de mur haut (ou porte haute) qui cache en partie le sol d'un autre espace, juste derrière lui (cases
    // « derriere ») : il passe à 1 m dès qu'une de ces cases est découverte (choisi par GenerateurEtage).
    public class Abaissable
    {
        public Transform mur;
        public Porte porte;
        public GameObject linteau;
        // Habillage (HabillageEtage) : dessin du mur haut et son double bas, échangés au lieu d'étirer le cube.
        public GameObject visuelHaut, visuelBas;
        public List<Vector2Int> derriere = new List<Vector2Int>();
        internal bool bas;
    }

    const int Marge = 200;            // roche autour de l'étage (m) : elle remplit tout l'écran
    const float HauteurMasse = 3.05f; // au niveau du haut des murs (sert seulement au découpage par la caméra)

    readonly List<ZoneEtage> zones = new List<ZoneEtage>();
    readonly List<Lien> liens = new List<Lien>();
    readonly List<Abaissable> abaissables = new List<Abaissable>();
    readonly Dictionary<ZoneEtage, List<Light>> lumieres = new Dictionary<ZoneEtage, List<Light>>();
    readonly Dictionary<ZoneEtage, List<Renderer>> rendusActifs = new Dictionary<ZoneEtage, List<Renderer>>();
    readonly HashSet<ZoneEtage> visibles = new HashSet<ZoneEtage>();
    Transform parent;
    Material masse, noir, murBas, murHaut;
    MeshFilter filtre;
    ZoneEtage[] derniereZone = new ZoneEtage[4];
    bool aRefaire;

    // Étage habillé : seules les salles hostiles (combat, boss) ont du brouillard. Elles se voient dès qu'une zone
    // voisine est découverte, mais restent dans le noir (lumières éteintes) sous une brume sombre jusqu'à ce
    // qu'un lutin y entre. Les couloirs, le hall et le marchand sont découverts dès qu'une voisine l'est.
    HabillageEtage habillage;
    readonly Dictionary<ZoneEtage, BrumeSalle> brumes = new Dictionary<ZoneEtage, BrumeSalle>();
    bool Habille => habillage != null && habillage.materiauBrume != null;
    static bool Hostile(ZoneEtage z) => z.TypeZone == ZoneEtage.Type.Salle || z.TypeZone == ZoneEtage.Type.Boss;

    public IReadOnlyList<ZoneEtage> Zones => zones;

    // Appelé par le générateur une fois l'étage construit. parent : objet racine de l'étage généré
    // (la masse et les aperçus y sont rangés, et disparaissent avec lui).
    public void Preparer(Transform parent, IEnumerable<ZoneEtage> lesZones, IEnumerable<Lien> lesLiens, IEnumerable<Abaissable> lesAbaissables,
                         Material masse, Material noir, Material murBas, Material murHaut, HabillageEtage habillage = null)
    {
        this.parent = parent;
        this.habillage = habillage;
        brumes.Clear();
        this.masse = masse;
        this.noir = noir;
        this.murBas = murBas;
        this.murHaut = murHaut;
        zones.Clear(); liens.Clear(); abaissables.Clear(); lumieres.Clear(); rendusActifs.Clear(); visibles.Clear();
        derniereZone = new ZoneEtage[4];
        zones.AddRange(lesZones);
        liens.AddRange(lesLiens);
        abaissables.AddRange(lesAbaissables);

        foreach (var z in zones)
        {
            // Seuls les Renderers allumés au départ sont gérés (on ne rallume pas ce qui était éteint exprès).
            var r = new List<Renderer>();
            foreach (var x in z.Rendus) if (x != null && x.enabled) r.Add(x);
            rendusActifs[z] = r;
            var l = new List<Light>();
            foreach (var x in z.GetComponentsInChildren<Light>(true)) if (x.enabled) l.Add(x);
            lumieres[z] = l;
            if (Habille && Hostile(z) && !z.Decouverte)
                brumes[z] = BrumeSalle.Creer(z.transform, parent, z.Rectangles, habillage.materiauBrume, habillage.couleurBrume);
            Montrer(z, z.Decouverte);
        }
        // Étage habillé : pas de taches d'aperçu (la salle voisine se voit, sombre, à travers les portes).
        if (!Habille) foreach (var lien in liens)
        {
            lien.objetDansB = Apercu(lien.apercuDansB, lien.versB, "Apercu " + lien.b.name);
            lien.objetDansA = Apercu(lien.apercuDansA, -lien.versB, "Apercu " + lien.a.name);
        }

        var go = new GameObject("Masse de mur");
        go.transform.SetParent(parent, false);
        filtre = go.AddComponent<MeshFilter>();
        var rendu = go.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = masse; // shader « Monde/Roche (fond) » : dessinée en premier, au plus loin
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        filtre.sharedMesh = new Mesh { name = "Masse de roche" };
        PoserRoche();

        foreach (var z in zones) if (z.Decouverte) Decouvrir(z, false);
        Rafraichir();
    }

    void Update()
    {
        if (zones.Count == 0 || LutinsManager.Instance == null) return;
        var joueurs = LutinsManager.Instance.Players;
        for (int i = 0; i < joueurs.Count && i < derniereZone.Length; i++)
        {
            if (joueurs[i] == null) continue;
            var pos = joueurs[i].transform.position;
            var z = derniereZone[i];
            if (z == null || !z.Contient(pos, transform))
            {
                z = null;
                foreach (var candidate in zones)
                    if (candidate != null && candidate.Contient(pos, transform)) { z = candidate; break; }
                derniereZone[i] = z;
            }
            if (z != null && !z.Decouverte) Decouvrir(z, true);
        }
        if (aRefaire) Rafraichir();
    }

    // Vrai si un lutin est dans une zone de cet étage (EclairageEtage).
    public bool LutinPresent
    {
        get
        {
            if (derniereZone == null) return false;
            foreach (var z in derniereZone) if (z != null) return true;
            return false;
        }
    }

    public void Decouvrir(ZoneEtage z, bool rafraichir)
    {
        z.Decouverte = true;
        if (brumes.TryGetValue(z, out var brume)) { if (brume != null) brume.Dissiper(); brumes.Remove(z); }
        // Étage habillé : les espaces sans combat voisins se découvrent tout de suite (de proche en proche).
        if (Habille)
            foreach (var v in z.Voisines)
                if (!v.Decouverte && !Hostile(v) && v.TypeZone != ZoneEtage.Type.FaussePorte) Decouvrir(v, false);
        // Le petit décor d'une fausse porte se voit avec sa salle.
        foreach (var v in z.Voisines)
            if (v.TypeZone == ZoneEtage.Type.FaussePorte) v.Decouverte = true;
        aRefaire = true;
        if (rafraichir) Rafraichir();
    }

    void Rafraichir()
    {
        aRefaire = false;
        foreach (var z in zones)
        {
            if (Habille && Hostile(z) && !z.Decouverte)
            {
                // Salle hostile au bord du découvert : dessinée, mais dans le noir et sous la brume.
                bool auBord = false;
                foreach (var v in z.Voisines) if (v.Decouverte) { auBord = true; break; }
                Montrer(z, auBord, false);
                continue;
            }
            if (z.Decouverte != visibles.Contains(z) || Habille) Montrer(z, z.Decouverte);
        }
        foreach (var l in liens)
        {
            if (Habille)
            {
                // Plus besoin des taches d'aperçu : la salle voisine se voit (sombre) à travers les portes.
                if (l.objetDansA != null) l.objetDansA.SetActive(false);
                if (l.objetDansB != null) l.objetDansB.SetActive(false);
                continue;
            }
            if (l.objetDansB != null) l.objetDansB.SetActive(l.a.Decouverte && !l.b.Decouverte);
            if (l.objetDansA != null) l.objetDansA.SetActive(l.b.Decouverte && !l.a.Decouverte);
        }
        MettreAJourMurs();
    }

    void Montrer(ZoneEtage z, bool oui) => Montrer(z, oui, oui);

    void Montrer(ZoneEtage z, bool rendus, bool allumee)
    {
        if (rendus) visibles.Add(z); else visibles.Remove(z);
        if (rendusActifs.TryGetValue(z, out var r)) foreach (var x in r) if (x != null) x.enabled = rendus;
        if (lumieres.TryGetValue(z, out var l)) foreach (var x in l) if (x != null) x.enabled = allumee;
        if (brumes.TryGetValue(z, out var b) && b != null && b.gameObject.activeSelf != rendus) b.gameObject.SetActive(rendus);
    }

    // ---------- Aperçu ----------

    // Tache de sol sombre derrière une ouverture : rangées de 3 cases, de plus en plus noires.
    GameObject Apercu(List<Vector2Int> cases, Vector2Int dir, string nom)
    {
        if (cases.Count == 0) return null;
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        var depart = cases[0];
        int prof = 0;
        foreach (var c in cases) prof = Mathf.Max(prof, Dot(c - depart, dir));
        foreach (var c in cases)
        {
            int k = Dot(c - depart, dir);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "Sol sombre";
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(go.transform, false);
            q.transform.localPosition = new Vector3(c.x + 0.5f, 0.01f, c.y + 0.5f);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = noir;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bloc = new MaterialPropertyBlock();
            bloc.SetColor("_Color", Color.Lerp(new Color(0.2f, 0.21f, 0.19f), Color.black, (k + 1f) / (prof + 1.5f)));
            r.SetPropertyBlock(bloc);
        }
        go.SetActive(false);
        return go;
    }

    // ---------- Masse de roche ----------

    // Un seul grand plan, posé une fois : le shader « Monde/Roche (fond) » le dessine avant tout le reste,
    // tout au fond, donc il ne cache jamais rien. Une zone découverte s'affiche par-dessus ; une
    // zone cachée n'est pas dessinée, et on ne voit que la roche à sa place.
    void PoserRoche()
    {
        int x0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, z1 = int.MinValue;
        foreach (var z in zones)
            foreach (var r in z.Rectangles)
            {
                x0 = Mathf.Min(x0, r.xMin); z0 = Mathf.Min(z0, r.yMin);
                x1 = Mathf.Max(x1, r.xMax); z1 = Mathf.Max(z1, r.yMax);
            }
        if (x0 == int.MaxValue) return;
        x0 -= Marge; z0 -= Marge; x1 += Marge; z1 += Marge;
        var mesh = filtre.sharedMesh;
        mesh.Clear();
        mesh.vertices = new[]
        {
            new Vector3(x0, HauteurMasse, z0), new Vector3(x0, HauteurMasse, z1),
            new Vector3(x1, HauteurMasse, z1), new Vector3(x1, HauteurMasse, z0)
        };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
    }

    // ---------- Murs abaissables ----------

    void MettreAJourMurs()
    {
        if (abaissables.Count == 0) return;
        var decouvertes = new HashSet<Vector2Int>();
        foreach (var z in zones)
        {
            if (!z.Decouverte) continue;
            foreach (var r in z.Rectangles)
                for (int x = r.xMin; x < r.xMax; x++)
                    for (int y = r.yMin; y < r.yMax; y++) decouvertes.Add(new Vector2Int(x, y));
        }
        foreach (var a in abaissables)
        {
            bool bas = false;
            foreach (var c in a.derriere) if (decouvertes.Contains(c)) { bas = true; break; }
            if (bas != a.bas) Abaisser(a, bas);
        }
    }

    void Abaisser(Abaissable a, bool bas)
    {
        a.bas = bas;
        if (a.mur != null)
        {
            float hm = bas ? GenerateurEtage.MurBas : GenerateurEtage.MurHaut;
            var s = a.mur.localScale;
            a.mur.localScale = new Vector3(s.x, hm, s.z);
            var p = a.mur.localPosition;
            a.mur.localPosition = new Vector3(p.x, hm * 0.5f, p.z);
            a.mur.name = bas ? "MurBas" : "Mur";
            var r = a.mur.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = bas ? murBas : murHaut;
        }
        if (a.visuelHaut != null) a.visuelHaut.SetActive(!bas);
        if (a.visuelBas != null) a.visuelBas.SetActive(bas);
        if (a.porte != null) a.porte.Redimensionner(bas ? GenerateurEtage.MurBas : GenerateurEtage.HautPorte);
        if (a.linteau != null) a.linteau.SetActive(!bas);
    }

    static int Dot(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;
}
