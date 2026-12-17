using System.Collections.Generic;
using UnityEngine;

// Génération aléatoire d'un étage (posé sur l'objet Etage) à partir de sa banque de salles.
//
// Parcours linéaire : Départ → couloir → salle 1 → couloir → … → salle N (+ salle annexe du marchand
// accrochée à elle, ouverte quand elle est vidée) → couloir → salle du boss (étoile, escalier).
// - Par partie : N salles tirées dans la banque, sans remise, ordre aléatoire. Seed par partie
//   (GenerationPartie), affichée et rejouable : la même seed redonne exactement le même étage.
// - Plus de grille : chaque salle a sa forme (rectangles du ModeleSalle, cases d'1 m), tournée d'un quart
//   de tour au hasard. Couloirs étroits (3 m) de 4 à 16 m, droits ou coudés, jamais de combat.
// - L'étage avance dans une direction (le cap, +z ou +x selon la seed) : pas de sortie vers l'arrière,
//   un écart sur le côté est suivi d'un retour au cap, les écarts alternent de côté (voir « Cap »).
// - La sortie d'une salle est sur un autre côté que l'entrée, à une position libre le long du mur.
//   Les rectangles (salles + couloirs) ne se chevauchent jamais, avec 1 m de marge ; si la suite est bloquée,
//   le générateur revient en arrière (autre couloir, autre rotation, autre sortie, salle précédente…).
// - Murs construits ici : bas (1 m) du côté de la caméra (-x, -z), hauts (3 m) de l'autre côté ; un
//   pan haut qui cache vraiment un autre espace s'abaisse quand celui-ci est découvert (voir « Murs du fond »).
// - Portes : l'entrée est ouverte, les autres fermées ; l'entrée se ferme au début du combat et toutes
//   s'ouvrent quand la salle est vidée (Salle). Fausses portes : rares, jamais ouvertes (FaussePorte).
// - Chaque salle / couloir est une ZoneEtage ; BrouillardEtage cache celles qui ne sont pas découvertes ;
//   tout le reste est de la roche, dessinée en fond (la scène découverte passe toujours par-dessus).
public class GenerateurEtage : MonoBehaviour
{
    [SerializeField] BanqueSalles banque;
    [Tooltip("Étage où mène l'escalier de la salle du boss (vide = dernier étage : la partie est gagnée)")]
    [SerializeField] Etage etageSuivant;
    [Tooltip("Coffre (prefab) qui peut sortir à la fin de chaque salle de combat")]
    [SerializeField] Coffre coffre;
    [Tooltip("Seed imposée (0 = celle de la partie, tirée au hasard)")]
    [SerializeField] int seedForcee;
    [Tooltip("Zone où l'étage peut s'étendre (mètres, repère de l'étage) : laisse la place aux autres étages de la scène")]
    [SerializeField] RectInt limites = new RectInt(-2000, -2000, 4000, 4000);
    [SerializeField] bool genererAuDemarrage = true;

    const float Epaisseur = 0.3f;
    public const float MurBas = 1f;
    public const float MurHaut = 3f;
    public const float HautPorte = 2.4f;
    const int LargeurCouloir = 3; // = largeur des portes

    public BanqueSalles Banque => banque;
    public int Seed { get; private set; }
    public bool Genere { get; private set; }
    public IReadOnlyList<ZoneEtage> Zones => zones;
    public static readonly List<GenerateurEtage> Tous = new List<GenerateurEtage>();

    Etage etage;
    Transform racine;
    readonly List<ZoneEtage> zones = new List<ZoneEtage>();

    void Awake()
    {
        etage = GetComponent<Etage>();
        if (genererAuDemarrage) Generer(seedForcee != 0 ? seedForcee : GenerationPartie.Seed);
    }

    void OnEnable() { if (!Tous.Contains(this)) Tous.Add(this); }
    void OnDisable() => Tous.Remove(this);

    // =====================================================================
    // Plan (données seules, sans GameObject)
    // =====================================================================

    // Porte (ou passage) de 3 cases sur le bord d'un espace : a = première des 3 cases intérieures
    // (la plus petite le long du mur), n = normale vers l'extérieur.
    struct PorteGen
    {
        public Vector2Int a, n;
        public PorteGen(Vector2Int a, Vector2Int n) { this.a = a; this.n = n; }
        public Vector2Int T => Tangente(n);
        public Vector2Int Case(int k) => a + T * k;
    }

    static Vector2Int Tangente(Vector2Int n) => n.x != 0 ? new Vector2Int(0, 1) : new Vector2Int(1, 0);

    class Espace
    {
        public ZoneEtage.Type type;
        public List<RectInt> rects = new List<RectInt>(); // cases, repère de l'étage
        public HashSet<Vector2Int> cases;
        public List<PorteGen> passages = new List<PorteGen>(); // bords sans mur ni porte (couloirs)
        // Salles
        public ModeleSalle modele;
        public int rotation; // quarts de tour
        public Vector2Int translation;
        public PorteGen entree;
        public PorteGen? sortie, porteMarchand, faussePorte;
        public bool condamnee;
        public Vector2Int dirFin; // couloir : direction à la sortie

        public void Cases()
        {
            cases = new HashSet<Vector2Int>();
            foreach (var r in rects)
                for (int x = r.xMin; x < r.xMax; x++)
                    for (int z = r.yMin; z < r.yMax; z++) cases.Add(new Vector2Int(x, z));
        }
    }

    System.Random rng;
    readonly List<Espace> plan = new List<Espace>();
    List<ModeleSalle> ordre;
    int budget;

    static readonly Vector2Int[] Directions = { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0) };

    // ---------- Rotation (quarts de tour, comme Quaternion.Euler(0, 90k, 0)) ----------

    static Vector2Int RotDir(Vector2Int d, int k)
    {
        for (int i = 0; i < ((k % 4) + 4) % 4; i++) d = new Vector2Int(d.y, -d.x);
        return d;
    }

    static Vector2Int RotCase(Vector2Int c, int k)
    {
        // Centre de la case tourné, puis case qui le contient.
        Vector2 p = new Vector2(c.x + 0.5f, c.y + 0.5f);
        for (int i = 0; i < ((k % 4) + 4) % 4; i++) p = new Vector2(p.y, -p.x);
        return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
    }

    static RectInt RotRect(RectInt r, int k)
    {
        var a = RotCase(new Vector2Int(r.xMin, r.yMin), k);
        var b = RotCase(new Vector2Int(r.xMax - 1, r.yMax - 1), k);
        return RectDeCases(a, b);
    }

    static RectInt RectDeCases(Vector2Int a, Vector2Int b) =>
        new RectInt(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Abs(a.x - b.x) + 1, Mathf.Abs(a.y - b.y) + 1);

    static RectInt Decaler(RectInt r, Vector2Int t) => new RectInt(r.xMin + t.x, r.yMin + t.y, r.width, r.height);

    static PorteGen PorteDeCases(Vector2Int c0, Vector2Int c1, Vector2Int c2, Vector2Int n)
    {
        var t = Tangente(n);
        var min = c0;
        foreach (var c in new[] { c1, c2 }) if (Dot(c, t) < Dot(min, t)) min = c;
        return new PorteGen(min, n);
    }

    static PorteGen RotPorte(PorteGen p, int k)
    {
        var t = p.T;
        return PorteDeCases(RotCase(p.a, k), RotCase(p.a + t, k), RotCase(p.a + t * 2, k), RotDir(p.n, k));
    }

    static PorteGen Decaler(PorteGen p, Vector2Int t) => new PorteGen(p.a + t, p.n);

    // ---------- Chevauchement ----------

    static bool Touche(RectInt a, RectInt b, int marge) =>
        a.xMin - marge < b.xMax && b.xMin < a.xMax + marge && a.yMin - marge < b.yMax && b.yMin < a.yMax + marge;

    // Vrai si les rectangles sont libres : 1 m de marge avec tout le reste, sauf (exempt, iExempt) qui doit
    // seulement ne pas être chevauché (c'est l'espace auquel on s'accroche).
    bool Libre(List<RectInt> rects, Espace exempt, int iExempt, int premierExempte = 0, int dernierExempte = int.MaxValue)
    {
        for (int i = 0; i < rects.Count; i++)
        {
            var r = rects[i];
            if (r.xMin < limites.xMin || r.yMin < limites.yMin || r.xMax > limites.xMax || r.yMax > limites.yMax) return false;
            foreach (var e in plan)
                for (int j = 0; j < e.rects.Count; j++)
                {
                    bool estExempt = e == exempt && (iExempt < 0 || j == iExempt) && i >= premierExempte && i <= dernierExempte;
                    if (Touche(r, e.rects[j], estExempt ? 0 : 1)) return false;
                }
        }
        return true;
    }

    // ---------- Couloirs ----------

    // fin : direction du couloir à son bout (= depuis.n : droit ; perpendiculaire : coudé vers ce côté).
    Espace TirerCouloir(PorteGen depuis, Espace parent, int longueurMin, int longueurMax, Vector2Int fin)
    {
        var n = depuis.n;
        var t = depuis.T;
        var o = depuis.a + n; // première case du couloir
        bool coude = fin != n;
        if (coude) longueurMin = Mathf.Max(longueurMin, 6);
        if (longueurMax < longueurMin) return null;
        int total = longueurMin + 2 * rng.Next((longueurMax - longueurMin) / 2 + 1);
        var c = new Espace { type = ZoneEtage.Type.Couloir };
        c.passages.Add(new PorteGen(o, -n)); // ouverture côté parent

        if (!coude)
        {
            c.rects.Add(RectDeCases(o, o + t * (LargeurCouloir - 1) + n * (total - 1)));
            var bout = o + n * (total - 1);
            c.passages.Add(new PorteGen(bout, n));
            c.dirFin = n;
        }
        else
        {
            int l1 = 4 + rng.Next(Mathf.Max(1, total - 5));     // 4 … total-2
            int l2 = Mathf.Max(2, total - l1);
            var m = fin;
            c.rects.Add(RectDeCases(o, o + t * (LargeurCouloir - 1) + n * (l1 - 1)));
            var coin = o + n * (l1 - LargeurCouloir); // première case du carré du coude
            Vector2Int debut2 = m == t ? coin + t * LargeurCouloir : coin - t;
            Vector2Int fin2 = debut2 + m * (l2 - 1);
            c.rects.Add(RectDeCases(debut2, fin2 + n * (LargeurCouloir - 1)));
            c.passages.Add(PorteDeCases(fin2, fin2 + n, fin2 + n * 2, m));
            c.dirFin = m;
        }
        // Le premier tronçon touche le parent ; le second (coude) garde sa marge avec lui.
        if (!Libre(c.rects, parent, -1, 0, 0)) return null;
        for (int i = 1; i < c.rects.Count; i++)
            if (!Libre(new List<RectInt> { c.rects[i] }, null, -1)) return null;
        c.Cases();
        return c;
    }

    // Porte d'entrée de la salle au bout du couloir (cases de la salle, normale vers le couloir).
    static PorteGen EntreeAuBout(Espace couloir)
    {
        var fin = couloir.passages[1];
        return new PorteGen(fin.a + fin.n, -fin.n);
    }

    // ---------- Salles ----------

    // Cases d'un modèle tourné (repère du modèle, avant translation).
    static HashSet<Vector2Int> CasesTournees(RectInt[] rects, int k)
    {
        var s = new HashSet<Vector2Int>();
        foreach (var r in rects)
            for (int x = r.xMin; x < r.xMax; x++)
                for (int z = r.yMin; z < r.yMax; z++) s.Add(RotCase(new Vector2Int(x, z), k));
        return s;
    }

    // Emplacements de porte valides de normale n : 3 cases au bord d'un même mur droit, avec une case de mur
    // de chaque côté (pas dans un coin), et 2 rangs libres devant (pas d'obstacle ni de vide).
    static List<PorteGen> Emplacements(HashSet<Vector2Int> cases, HashSet<Vector2Int> bloquees, Vector2Int n)
    {
        var liste = new List<PorteGen>();
        var t = Tangente(n);
        foreach (var a in cases)
        {
            bool ok = true;
            for (int k = -1; k <= LargeurCouloir && ok; k++)
            {
                var c = a + t * k;
                if (!cases.Contains(c) || cases.Contains(c + n)) ok = false;
            }
            for (int k = 0; k < LargeurCouloir && ok; k++)
                for (int j = 0; j < 2 && ok; j++)
                {
                    var c = a + t * k - n * j;
                    if (!cases.Contains(c) || bloquees.Contains(c)) ok = false;
                }
            if (ok) liste.Add(new PorteGen(a, n));
        }
        liste.Sort((p, q) => (p.a.x * 10000 + p.a.y).CompareTo(q.a.x * 10000 + q.a.y)); // ordre stable (HashSet)
        return liste;
    }

    static PorteGen EntreeImposeeLocale(ModeleSalle m)
    {
        var r = m.Rectangles[0];
        int milieu = r.xMin + r.width / 2;
        return new PorteGen(new Vector2Int(milieu - 1, r.yMin), new Vector2Int(0, -1));
    }

    class Forme
    {
        public HashSet<Vector2Int> cases, bloquees;
    }

    Forme FormeTournee(ModeleSalle m, int k) => new Forme
    {
        cases = CasesTournees(m.Rectangles, k),
        bloquees = CasesTournees(m.ZonesBloquees, k),
    };

    // Pose la salle contre l'entrée donnée (cases de la salle au bout du couloir). null si rien ne rentre.
    Espace PlacerSalle(ModeleSalle modele, ZoneEtage.Type type, PorteGen entree, Espace couloir)
    {
        var rotations = new List<int> { 0, 1, 2, 3 };
        Melanger(rotations);
        foreach (int k in rotations)
        {
            if (!modele.RotationPermise(k)) continue;
            var forme = FormeTournee(modele, k);
            List<PorteGen> spots;
            if (modele.EntreeImposee)
            {
                var p = RotPorte(EntreeImposeeLocale(modele), k);
                if (p.n != entree.n) continue;
                spots = new List<PorteGen> { p };
            }
            else
            {
                spots = Emplacements(forme.cases, forme.bloquees, entree.n);
                Melanger(spots);
            }
            for (int s = 0; s < Mathf.Min(3, spots.Count); s++)
            {
                if (--budget < 0) return null;
                var translation = entree.a - spots[s].a;
                var e = new Espace { type = type, modele = modele, rotation = k, translation = translation, entree = entree };
                foreach (var r in modele.Rectangles) e.rects.Add(Decaler(RotRect(r, k), translation));
                if (!Libre(e.rects, couloir, couloir.rects.Count - 1)) continue;
                e.Cases();
                return e;
            }
        }
        return null;
    }

    // Emplacements de sortie d'une salle posée (repère de l'étage), sur un autre côté que ceux donnés.
    List<PorteGen> Sorties(Espace salle, params Vector2Int[] cotesPris)
    {
        var forme = FormeTournee(salle.modele, salle.rotation);
        var liste = new List<PorteGen>();
        foreach (var n in Directions)
        {
            if (System.Array.IndexOf(cotesPris, n) >= 0) continue;
            foreach (var p in Emplacements(forme.cases, forme.bloquees, n)) liste.Add(Decaler(p, salle.translation));
        }
        Melanger(liste);
        return liste;
    }

    // ---------- Parcours complet ----------

    void Ajouter(Espace e) => plan.Add(e);
    void Retirer(Espace e) => plan.Remove(e);

    // ---------- Cap ----------
    // L'étage avance dans une direction principale (le cap, +z ou +x selon la seed) :
    // - jamais de sortie ni de couloir qui recule (-cap) ;
    // - un écart à gauche ou à droite est suivi d'un retour au cap (couloir coudé, ou sortie de la salle
    //   suivante vers le cap) : jamais deux virages de suite dans le même sens, donc pas de spirale ;
    // - les écarts alternent de côté (gauche, puis droite…) : l'étage serpente autour de son axe ;
    // - le dernier couloir arrive dans la salle du boss par le cap : le boss est au bout.

    Vector2Int cap;
    public Vector2Int Cap => cap;

    Vector2Int Laterale(int cote) => cote > 0 ? RotDir(cap, 1) : RotDir(cap, 3); // +1 : à droite du cap
    int Cote(Vector2Int d) => Dot(d, RotDir(cap, 1));
    int ProchainCote(int dernierCote) => dernierCote != 0 ? -dernierCote : (rng.Next(2) == 0 ? 1 : -1);

    // Sorties permises d'une salle où l'on est arrivé en allant vers « arrivee » : vers le cap, et sur le côté
    // (celui qui n'a pas servi au dernier écart) seulement si l'on arrive déjà dans l'axe. Le plus souvent,
    // celles vers le cap d'abord.
    List<PorteGen> SortiesVersLeCap(Espace salle, Vector2Int arrivee, int coteEcart)
    {
        var tout = Sorties(salle, salle.entree.n);
        var droit = new List<PorteGen>();
        var cote = new List<PorteGen>();
        var permise = arrivee == cap ? Laterale(coteEcart) : cap;
        foreach (var p in tout)
        {
            if (p.n == cap) droit.Add(p);
            else if (arrivee == cap && p.n == permise) cote.Add(p);
        }
        var liste = new List<PorteGen>();
        bool coteDabord = cote.Count > 0 && rng.NextDouble() < 0.3;
        // Deux essais de chaque sorte au plus (le retour en arrière essaie ensuite autre chose).
        for (int k = 0; k < 2; k++)
        {
            if (coteDabord && k < cote.Count) liste.Add(cote[k]);
            if (k < droit.Count) liste.Add(droit[k]);
            if (!coteDabord && k < cote.Count) liste.Add(cote[k]);
        }
        return liste;
    }


    bool Placer(int i, PorteGen depuis, Espace parent, int dernierCote)
    {
        bool boss = i == ordre.Count;
        var modele = boss ? banque.salleBoss : ordre[i];
        for (int essai = 0; essai < 10; essai++)
        {
            if (--budget < 0) return false;
            // Direction du couloir à son bout : droit le plus souvent ; depuis une sortie dans l'axe, un écart
            // de temps en temps ; depuis une sortie sur le côté, souvent un coude qui revient vers le cap.
            var n = depuis.n;
            var fin = n;
            int cote = dernierCote;
            if (boss) fin = cap;
            else if (n == cap)
            {
                if (rng.NextDouble() < 0.2) { cote = ProchainCote(dernierCote); fin = Laterale(cote); }
            }
            else if (rng.NextDouble() < 0.6) fin = cap;
            var couloir = TirerCouloir(depuis, parent, 4, 16, fin);
            if (couloir == null) continue;
            Ajouter(couloir);
            var salle = PlacerSalle(modele, boss ? ZoneEtage.Type.Boss : ZoneEtage.Type.Salle, EntreeAuBout(couloir), couloir);
            if (salle != null)
            {
                Ajouter(salle);
                if (boss) return true;
                bool derniere = i == ordre.Count - 1;
                foreach (var sortie in SortiesVersLeCap(salle, couloir.dirFin, ProchainCote(cote)))
                {
                    salle.sortie = sortie;
                    Espace couloirM = null, marchand = null;
                    if (derniere && !PlacerMarchand(salle, out couloirM, out marchand)) continue;
                    int coteSuivant = sortie.n == cap ? cote : Cote(sortie.n);
                    if (Placer(i + 1, sortie, salle, coteSuivant)) return true;
                    if (marchand != null) { Retirer(marchand); Retirer(couloirM); }
                    salle.porteMarchand = null;
                }
                salle.sortie = null;
                Retirer(salle);
            }
            Retirer(couloir);
        }
        return false;
    }

    // Salle annexe du marchand : petit couloir puis la salle, sur un troisième côté de la dernière salle.
    bool PlacerMarchand(Espace salle, out Espace couloir, out Espace marchand)
    {
        couloir = marchand = null;
        if (banque.salleMarchand == null) return true;
        // Sur un côté libre, sauf vers l'arrière (l'annexe reste dans le sens de la marche).
        foreach (var p in Sorties(salle, salle.entree.n, salle.sortie.Value.n, -cap))
        {
            if (--budget < 0) return false;
            var c = TirerCouloir(p, salle, 2, 4, p.n);
            if (c == null) continue;
            Ajouter(c);
            var m = PlacerSalle(banque.salleMarchand, ZoneEtage.Type.Marchand, EntreeAuBout(c), c);
            if (m != null)
            {
                Ajouter(m);
                salle.porteMarchand = p;
                couloir = c;
                marchand = m;
                return true;
            }
            Retirer(c);
        }
        return false;
    }

    // Fausses portes, après coup : sur un côté libre, avec la place pour le petit décor derrière (3 × 4 m).
    void PlacerFaussesPortes()
    {
        foreach (var s in plan.ToArray())
        {
            if (s.type != ZoneEtage.Type.Salle || rng.NextDouble() >= banque.chanceFaussePorte) continue;
            var pris = new List<Vector2Int> { s.entree.n };
            if (s.sortie.HasValue) pris.Add(s.sortie.Value.n);
            if (s.porteMarchand.HasValue) pris.Add(s.porteMarchand.Value.n);
            foreach (var p in Sorties(s, pris.ToArray()))
            {
                var o = p.a + p.n;
                var r = RectDeCases(o, o + p.T * (LargeurCouloir - 1) + p.n * 3);
                if (!Libre(new List<RectInt> { r }, s, -1)) continue;
                var decor = new Espace { type = ZoneEtage.Type.FaussePorte };
                decor.rects.Add(r);
                decor.passages.Add(new PorteGen(o, -p.n));
                decor.dirFin = p.n;
                decor.Cases();
                Ajouter(decor);
                s.faussePorte = p;
                s.condamnee = rng.NextDouble() < banque.chanceCondamnee;
                break;
            }
        }
    }

    // Hall d'entrée (sans combat, carré de BanqueSalles.tailleHall m : 16 à l'étage 1, plus petit à l'étage 2), ouvert
    // vers le cap. Son décor (BanqueSalles.decorDepart : grande porte d'entrée de l'étage 1, escalier d'arrivée de
    // l'étage 2…) est tourné pour que la sortie soit du côté du cap. Les lutins arrivent au fond du hall.
    // Le hall finit en z = 1 (comme le hall de 16 m : -15 à 1).
    int CoteHall => banque != null ? Mathf.Max(6, banque.tailleHall / 2 * 2) : 16;
    RectInt RectHall => new RectInt(-CoteHall / 2, 1 - CoteHall, CoteHall, CoteHall);
    // Centre du décor : décalé d'un demi-mètre pour que le tapis arrive au milieu de la porte de sortie
    // (3 cases, centrée sur une demi-case alors que le hall a une largeur paire).
    Vector3 CentreHall => cap == Vector2Int.up ? new Vector3(0.5f, 0f, 1f - CoteHall / 2f) : new Vector3(0f, 0f, 1.5f - CoteHall / 2f);

    Espace Depart()
    {
        var d = new Espace { type = ZoneEtage.Type.Depart };
        d.rects.Add(RectHall);
        d.passages.Add(cap == Vector2Int.up ? new PorteGen(new Vector2Int(-1, 0), Vector2Int.up)
                                            : new PorteGen(new Vector2Int(RectHall.xMax - 1, RectHall.yMin + CoteHall / 2 - 1), Vector2Int.right));
        d.Cases();
        return d;
    }

    // Sol du hall percé du trou de l'escalier d'arrivée (BanqueSalles.trouHall, repère du décor de départ) :
    // le rectangle r moins le trou, en au plus 4 morceaux.
    List<RectInt> SansTrouHall(RectInt r)
    {
        var l = new List<RectInt>();
        var tr = banque.trouHall;
        if (tr.width <= 0f || tr.height <= 0f) { l.Add(r); return l; }
        var a = CentreHall + RotationHall * new Vector3(tr.xMin, 0f, tr.yMin);
        var b = CentreHall + RotationHall * new Vector3(tr.xMax, 0f, tr.yMax);
        int x0 = Mathf.RoundToInt(Mathf.Min(a.x, b.x)), x1 = Mathf.RoundToInt(Mathf.Max(a.x, b.x));
        int z0 = Mathf.RoundToInt(Mathf.Min(a.z, b.z)), z1 = Mathf.RoundToInt(Mathf.Max(a.z, b.z));
        x0 = Mathf.Max(x0, r.xMin); x1 = Mathf.Min(x1, r.xMax); z0 = Mathf.Max(z0, r.yMin); z1 = Mathf.Min(z1, r.yMax);
        if (x0 >= x1 || z0 >= z1) { l.Add(r); return l; }
        if (z0 > r.yMin) l.Add(new RectInt(r.xMin, r.yMin, r.width, z0 - r.yMin));
        if (z1 < r.yMax) l.Add(new RectInt(r.xMin, z1, r.width, r.yMax - z1));
        if (x0 > r.xMin) l.Add(new RectInt(r.xMin, z0, x0 - r.xMin, z1 - z0));
        if (x1 < r.xMax) l.Add(new RectInt(x1, z0, r.xMax - x1, z1 - z0));
        return l;
    }

    Quaternion RotationHall =>Quaternion.Euler(0f, cap == Vector2Int.up ? 0f : 90f, 0f);
    // Au fond du hall, ou juste devant le trou de l'escalier d'arrivée s'il y en a un.
    Vector3 ApparitionHall => CentreHall + RotationHall * new Vector3(0f, 0.1f,
        banque != null && banque.trouHall.height > 0f ? banque.trouHall.yMax + 1.5f : -(CoteHall / 2f - 3.5f));

    void Melanger<T>(List<T> l)
    {
        for (int i = l.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (l[i], l[j]) = (l[j], l[i]);
        }
    }

    // Tire les salles et calcule le plan. Si une seed ne donne rien (très rare), on essaie la suivante.
    bool CalculerPlan(int seedVoulue)
    {
        for (int essai = 0; essai < 20; essai++)
        {
            rng = new System.Random(seedVoulue + essai * 7919);
            plan.Clear();
            ordre = new List<ModeleSalle>();
            foreach (var m in banque.salles) if (m != null) ordre.Add(m);
            Melanger(ordre);
            if (ordre.Count > banque.nombreATirer) ordre.RemoveRange(banque.nombreATirer, ordre.Count - banque.nombreATirer);
            budget = 6000;
            // Cap vers +z ou +x : l'escalier et l'étoile du boss restent sur un mur haut (loin de la caméra).
            // Tiré par un hachage de la seed : les premiers tirages de System.Random se ressemblent d'une seed à l'autre.
            cap = (Melange((uint)(seedVoulue + essai)) & 1) == 0 ? Vector2Int.up : Vector2Int.right;
            var depart = Depart();
            Ajouter(depart);
            if (Placer(0, depart.passages[0], depart, 0))
            {
                PlacerFaussesPortes();
                if (essai > 0) Debug.LogWarning($"Étage {Numero} : seed {seedVoulue} bloquée, plan obtenu au {essai + 1}e essai.");
                return true;
            }
        }
        Debug.LogError($"Étage {Numero} : impossible de générer l'étage (seed {seedVoulue}).");
        return false;
    }

    static uint Melange(uint x)
    {
        x ^= x >> 16; x *= 0x7feb352d;
        x ^= x >> 15; x *= 0x846ca68b;
        x ^= x >> 16;
        return x;
    }

    int Numero => etage != null ? etage.Numero : 1;

    // =====================================================================
    // Construction
    // =====================================================================

    // (Re)génère l'étage. Même seed = même étage.
    public void Generer(int seed)
    {
        if (banque == null) { Debug.LogError("GenerateurEtage : pas de banque de salles."); return; }
        if (etage == null) etage = GetComponent<Etage>();
        Effacer();
        Seed = seed;
        // Chaque étage a sa propre suite de tirages, dérivée de la seed de la partie.
        if (!CalculerPlan(seed * 31 + Numero * 1009)) return;
        CalculerCoupes();

        racine = new GameObject("Etage genere (seed " + seed + ")").transform;
        racine.SetParent(transform, false);

        var sallesOrdre = new List<Salle>();
        Salle salleMarchand = null;
        var zoneDe = new Dictionary<Espace, ZoneEtage>();
        int numeroSalle = 0, numeroCouloir = 0;
        foreach (var e in plan)
        {
            ZoneEtage zone;
            if (e.modele != null)
            {
                var salle = ConstruireSalle(e, e.type == ZoneEtage.Type.Salle ? $"Salle {++numeroSalle} - {e.modele.NomSalle}" : null);
                zone = salle.GetComponent<ZoneEtage>();
                if (e.type == ZoneEtage.Type.Marchand) salleMarchand = salle;
                else sallesOrdre.Add(salle);
            }
            else zone = ConstruireEspaceSimple(e, e.type == ZoneEtage.Type.Couloir ? "Couloir " + (++numeroCouloir) : e.type.ToString());
            zoneDe[e] = zone;
            zones.Add(zone);
            // Derrière une fausse porte : aucune lumière, le passage doit se perdre dans le noir ; salle sombre : seulement ses propres lumières.
            if (banque.habillage != null && e.type != ZoneEtage.Type.FaussePorte && (e.modele == null || !e.modele.Sombre)) banque.habillage.Eclairer(zone.transform, racine, e.rects);
        }
        // Voisinage et liens du brouillard : chaque ouverture (porte, passage, fausse porte) relie deux espaces ;
        // l'aperçu est fait des cases de 3 rangs de chaque côté de l'ouverture.
        var liens = new List<BrouillardEtage.Lien>();
        var dejaVus = new HashSet<(Espace, Espace)>();
        foreach (var a in plan)
            foreach (var o in Ouvertures(a))
            {
                Espace b = null;
                foreach (var e in plan) if (e != a && e.cases.Contains(o.a + o.n)) { b = e; break; }
                if (b == null) continue;
                ZoneEtage za = zoneDe[a], zb = zoneDe[b];
                if (!za.Voisines.Contains(zb)) { za.Voisines.Add(zb); zb.Voisines.Add(za); }
                if (dejaVus.Contains((b, a)) || !dejaVus.Add((a, b))) continue;
                var lien = new BrouillardEtage.Lien { a = za, b = zb, versB = o.n };
                for (int j = 0; j < 3; j++)
                    for (int k = 0; k < LargeurCouloir; k++)
                    {
                        var cb = o.Case(k) + o.n * (1 + j);
                        if (b.cases.Contains(cb)) lien.apercuDansB.Add(cb);
                        var ca = o.Case(k) - o.n * j;
                        if (a.cases.Contains(ca)) lien.apercuDansA.Add(ca);
                    }
                liens.Add(lien);
            }
        HabillerSols(racine);
        // Rendu : copies de matériaux réunies, décor immobile regroupé (même image, beaucoup moins d'appels de dessin).
        OptimisationEtage.UnifierMateriaux(racine);
        var mursMobiles = new HashSet<Transform>();
        foreach (var a in abaissables) if (a.mur != null) mursMobiles.Add(a.mur);
        OptimisationEtage.Regrouper(racine, mursMobiles);
        foreach (var z in zones) z.RelireRendus();
        foreach (var z in zones) if (z.TypeZone == ZoneEtage.Type.Depart) z.Decouverte = true;
        var brouillard = GetComponent<BrouillardEtage>();
        if (brouillard == null) brouillard = gameObject.AddComponent<BrouillardEtage>();
        brouillard.Preparer(racine, zones, liens, abaissables, banque.masse != null ? banque.masse : banque.murHaut, banque.noir, banque.murBas, banque.murHaut, banque.habillage);
        Eclairage();

        etage.DefinirSalles(sallesOrdre, salleMarchand);
        // Point de départ (lutins, escalier de l'étage précédent) : au fond du hall d'entrée, devant la grande porte.
        var point = transform.Find("PointDepart");
        if (point == null)
        {
            point = new GameObject("PointDepart").transform;
            point.SetParent(transform, false);
        }
        point.localPosition = ApparitionHall;
        etage.DefinirPointDeDepart(point);
        Genere = true;
    }

    // Portes et passages d'un espace (cases de l'espace, normale vers l'extérieur).
    static List<PorteGen> Ouvertures(Espace a)
    {
        var ouvertures = new List<PorteGen>(a.passages);
        if (a.modele != null)
        {
            ouvertures.Add(a.entree);
            if (a.sortie.HasValue) ouvertures.Add(a.sortie.Value);
            if (a.porteMarchand.HasValue) ouvertures.Add(a.porteMarchand.Value);
            if (a.faussePorte.HasValue) ouvertures.Add(a.faussePorte.Value);
        }
        return ouvertures;
    }

    void Effacer()
    {
        zones.Clear();
        murBasDe.Clear();
        Genere = false;
        var vieux = new List<GameObject>();
        foreach (Transform t in transform) if (t.name.StartsWith("Etage genere") || t.name.StartsWith("Salle test")) vieux.Add(t.gameObject);
        foreach (var g in vieux)
        {
            g.SetActive(false); // les ennemis quittent tout de suite la liste des ennemis (ciblage)
            Destroy(g);
        }
    }

    Vector3 Monde(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y); // repère de l'étage (local)

    Salle ConstruireSalle(Espace e, string nom)
    {
        var go = Instantiate(e.modele.gameObject, racine);
        go.name = nom ?? e.modele.NomSalle;
        go.transform.localPosition = Monde(e.translation);
        go.transform.localRotation = Quaternion.Euler(0f, 90f * e.rotation, 0f);
        // Décors plaqués au mur (nom « [mural] … », étage 3) : contre un mur côté caméra (bas), on n'en verrait que le dos.
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("[mural]"))
            {
                var dos = racine.InverseTransformDirection(-t.forward);
                if (dos.x < -0.5f || dos.z < -0.5f) t.gameObject.SetActive(false);
            }

        var murs = new GameObject("Murs et portes").transform;
        murs.SetParent(racine, false); // repère de l'étage, puis rangé sous la salle
        // Salle hostile : ses murs côté caméra restent hauts tant qu'aucun lutin n'y est entré (on ne voit pas
        // dedans avant d'y être) ; ils passent à 1 m quand elle est découverte.
        casesHostile = e.type == ZoneEtage.Type.Salle || e.type == ZoneEtage.Type.Boss ? new List<Vector2Int>(e.cases) : null;
        var portes = new List<Porte>();
        var ouvertures = new List<PorteGen> { e.entree };
        var entree = ConstruirePorte(murs, e.entree, "Porte entree");
        portes.Add(entree);
        if (e.sortie.HasValue)
        {
            ouvertures.Add(e.sortie.Value);
            var p = ConstruirePorte(murs, e.sortie.Value, e.type == ZoneEtage.Type.Boss ? "Porte" : "Porte sortie");
            p.FermerImmediatement();
            portes.Add(p);
        }
        if (e.porteMarchand.HasValue)
        {
            ouvertures.Add(e.porteMarchand.Value);
            var p = ConstruirePorte(murs, e.porteMarchand.Value, "Porte du marchand");
            p.FermerImmediatement();
            portes.Add(p);
        }
        if (e.faussePorte.HasValue)
        {
            ouvertures.Add(e.faussePorte.Value);
            ConstruireFaussePorte(murs, e.faussePorte.Value, e.condamnee, go.GetComponent<Salle>());
        }
        sansTorches = e.modele.Sombre; // salle sombre (champignonnière) : pas de lanterne aux murs
        ConstruireMurs(murs, e.cases, ouvertures);
        sansTorches = false;
        casesHostile = null;
        murs.SetParent(go.transform, true);

        var salle = go.GetComponent<Salle>();
        if (salle == null) salle = go.AddComponent<Salle>();
        var zonesSalle = new List<Bounds>();
        foreach (var r in e.modele.Rectangles)
            zonesSalle.Add(new Bounds(new Vector3(r.center.x, 1.5f, r.center.y), new Vector3(Mathf.Max(1f, r.width - 2f), 3f, Mathf.Max(1f, r.height - 2f))));
        bool combat = e.type == ZoneEtage.Type.Salle;
        salle.Configurer(zonesSalle.ToArray(), portes.ToArray(), combat ? coffre : null, e.modele.PositionCoffre);

        foreach (var s in go.GetComponentsInChildren<SortieEtage>(true)) s.DefinirEtageSuivant(etageSuivant);

        var zone = go.AddComponent<ZoneEtage>();
        zone.Definir(e.type, e.rects);
        return salle;
    }

    ZoneEtage ConstruireEspaceSimple(Espace e, string nom)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(racine, false);
        foreach (var r0 in e.rects)
            foreach (var r in e.type == ZoneEtage.Type.Depart ? SansTrouHall(r0) : new List<RectInt> { r0 })
            {
                var sol = Cube("Sol", t, Monde(r.center, -0.1f), new Vector3(r.width, 0.2f, r.height), banque.sol, true);
                if (e.type == ZoneEtage.Type.FaussePorte) Destroy(sol.GetComponent<Collider>());
            }
        if (e.type == ZoneEtage.Type.FaussePorte) ConstruireNoir(t, e);
        if (e.type == ZoneEtage.Type.Depart && banque.decorDepart != null)
        {
            var decor = Instantiate(banque.decorDepart, t);
            decor.name = banque.decorDepart.name;
            decor.transform.localPosition = CentreHall;
            decor.transform.localRotation = RotationHall;
        }
        sansTorches = e.type == ZoneEtage.Type.FaussePorte;
        ConstruireMurs(t, e.cases, e.passages);
        sansTorches = false;
        var zone = t.gameObject.AddComponent<ZoneEtage>();
        zone.Definir(e.type, e.rects);
        return zone;
    }

    // Derrière une fausse porte : le sol s'assombrit et se perd dans le noir.
    void ConstruireNoir(Transform parent, Espace e)
    {
        var p = e.passages[0]; // ouverture côté salle, normale vers la salle
        var dir = -p.n;        // vers le fond
        var t = p.T;
        Vector2 milieu = (Vector2)(p.a + t) + new Vector2(0.5f, 0.5f);
        for (int k = 0; k < 4; k++)
        {
            Vector2 c = milieu + (Vector2)dir * k;
            var voile = Cube("Ombre", parent, Monde(c, 0.01f + 0.002f * k),
                dir.x != 0 ? new Vector3(1f, 0.01f, 3f) : new Vector3(3f, 0.01f, 1f), banque.noir, false);
            var r = voile.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bloc = new MaterialPropertyBlock();
            bloc.SetColor("_Color", Color.Lerp(new Color(0.3f, 0.31f, 0.28f), Color.black, (k + 1) / 4.5f));
            r.SetPropertyBlock(bloc);
        }
        // Les murs de côté s'assombrissent aussi en s'éloignant : le passage semble continuer dans le noir.
        foreach (var cote in new[] { t, new Vector2Int(-t.x, -t.y) })
        {
            float hc = (CoteCamera(cote) ? MurBas : MurHaut) + 0.02f;
            for (int k = 1; k < 4; k++)
            {
                Vector2 c = milieu + (Vector2)dir * k + (Vector2)cote * 1.47f;
                var voile = Cube("Ombre", parent, Monde(c, hc * 0.5f), dir.x != 0 ? new Vector3(1.01f, hc, 0.04f) : new Vector3(0.04f, hc, 1.01f), banque.noir, false);
                var r = voile.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var bloc = new MaterialPropertyBlock();
                bloc.SetColor("_Color", Color.Lerp(new Color(0.25f, 0.25f, 0.24f), Color.black, k / 3.5f));
                r.SetPropertyBlock(bloc);
            }
        }
        // Le mur du fond disparaît dans le noir (il couvre le mur construit sur ce bord).
        float h = (CoteCamera(dir) ? MurBas : MurHaut) + 0.05f;
        Vector2 fond = milieu + (Vector2)dir * 3.5f;
        Cube("Fond noir", parent, Monde(fond, h * 0.5f), dir.x != 0 ? new Vector3(0.5f, h, 3.4f) : new Vector3(3.4f, h, 0.5f), banque.noir, false);
    }

    static int Dot(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;

    // ---------- Murs ----------

    static bool CoteCamera(Vector2Int n) => n.x < 0 || n.y < 0; // murs bas (la caméra regarde vers +x +z)

    // ---------- Murs du fond qui s'abaissent ----------
    // Les murs hauts (côté opposé à la caméra) sont rangés en « pans » : un pan est un mur droit d'un seul tenant.
    // Un pan est toujours d'une seule hauteur (jamais de marche au milieu d'un mur droit) :
    // - bas d'office s'il est dos à dos avec un autre espace (juste derrière, au-delà de la marge d'1 m) : c'est
    //   alors le mur côté caméra de cet espace, on le traite comme tel ;
    // - abaissable s'il cache vraiment le sol d'un autre espace juste derrière lui (la caméra regarde vers +x +z) :
    //   il passe à 1 m quand cet espace est découvert (BrouillardEtage). Il faut un morceau assez long qui cache
    //   assez de sol, sinon il reste plein : pas d'encoche pour un petit bout d'angle ;
    // - un pan qui prolonge sur la même ligne (directement ou de l'autre côté d'une porte) un pan bas ou
    //   abaissable suit sa hauteur, quels que soient les seuils : pas de coupe collée à un mur non coupé.
    [Header("Murs du fond qui s'abaissent")]
    [Tooltip("Longueur minimale (m) du morceau de mur qui cache un autre espace pour abaisser le pan")]
    [SerializeField] int coupeLongueurMin = 4;
    [Tooltip("Surface minimale (m²) de sol d'un autre espace cachée par ce morceau de mur")]
    [SerializeField] int coupeSurfaceMin = 8;
    // Profondeur (m) cachée derrière un mur haut de 3 m, vers +x et +z (caméra inclinée de 40°, en diagonale).
    const int ProfondeurCache = 3;

    class Coupe { public readonly HashSet<Vector2Int> caches = new HashSet<Vector2Int>(); }
    class Pan
    {
        public Vector2Int n;
        public List<Vector2Int> cases = new List<Vector2Int>(); // rangées le long de Tangente(n)
        public bool bas;     // bas d'office
        public Coupe coupe;  // abaissable avec ce groupe (sinon null)
    }
    readonly Dictionary<(Vector2Int, Vector2Int), Pan> panDe = new Dictionary<(Vector2Int, Vector2Int), Pan>();
    readonly List<BrouillardEtage.Abaissable> abaissables = new List<BrouillardEtage.Abaissable>();

    void CalculerCoupes()
    {
        panDe.Clear();
        abaissables.Clear();
        var espaceDe = new Dictionary<Vector2Int, Espace>();
        foreach (var e in plan) foreach (var c in e.cases) espaceDe[c] = e;
        var tousLesTrous = new HashSet<(Vector2Int, Vector2Int)>();
        var pans = new List<Pan>();
        foreach (var e in plan)
        {
            var trous = Trous(Ouvertures(e));
            tousLesTrous.UnionWith(trous);
            foreach (var n in Directions)
            {
                if (CoteCamera(n)) continue;
                var bords = Bords(e.cases, trous, n);
                var t = Tangente(n);
                for (int i = 0; i < bords.Count;)
                {
                    int j = i;
                    while (j + 1 < bords.Count && bords[j + 1] == bords[j] + t) j++;
                    var pan = new Pan { n = n, cases = bords.GetRange(i, j - i + 1) };
                    foreach (var c in pan.cases) panDe[(c, n)] = pan;
                    pans.Add(pan);
                    EvaluerPan(pan, e, espaceDe);
                    i = j + 1;
                }
            }
        }
        // Alignement : un pan suit la hauteur du pan qu'il prolonge sur la même ligne (bas d'office d'abord).
        for (bool change = true; change;)
        {
            change = false;
            foreach (var pan in pans)
            {
                if (pan.bas) continue;
                foreach (var v in Prolongements(pan, tousLesTrous))
                {
                    if (v.bas) { pan.bas = true; pan.coupe = null; change = true; break; }
                    if (v.coupe != null && pan.coupe != v.coupe)
                    {
                        if (pan.coupe == null) pan.coupe = v.coupe;
                        else
                        {
                            // Deux groupes qui se touchent : ils n'en font plus qu'un.
                            var ancien = pan.coupe;
                            v.coupe.caches.UnionWith(ancien.caches);
                            foreach (var p in pans) if (p.coupe == ancien) p.coupe = v.coupe;
                        }
                        change = true;
                    }
                }
            }
        }
    }

    void EvaluerPan(Pan pan, Espace e, Dictionary<Vector2Int, Espace> espaceDe)
    {
        int len = pan.cases.Count;
        var caches = new HashSet<Vector2Int>[len];
        for (int k = 0; k < len; k++)
        {
            var c = pan.cases[k];
            // Dos à dos avec un autre espace : mur côté caméra de celui-ci.
            if (espaceDe.TryGetValue(c + pan.n * 2, out var dos) && dos != e && dos.type != ZoneEtage.Type.FaussePorte) pan.bas = true;
            caches[k] = new HashSet<Vector2Int>();
            var derriere = c + pan.n;
            for (int dx = 0; dx <= ProfondeurCache; dx++)
                for (int dz = 0; dz <= ProfondeurCache; dz++)
                {
                    var o = derriere + new Vector2Int(dx, dz);
                    if (espaceDe.TryGetValue(o, out var autre) && autre != e && autre.type != ZoneEtage.Type.FaussePorte) caches[k].Add(o);
                }
        }
        if (pan.bas) return;
        // Un morceau assez long qui cache assez de sol suffit : tout le pan s'abaisse.
        bool vaut = false;
        for (int k0 = 0; k0 < len && !vaut;)
        {
            if (caches[k0].Count == 0) { k0++; continue; }
            int k1 = k0;
            var surface = new HashSet<Vector2Int>(caches[k0]);
            while (k1 + 1 < len && caches[k1 + 1].Count > 0) surface.UnionWith(caches[++k1]);
            vaut = k1 - k0 + 1 >= coupeLongueurMin && surface.Count >= coupeSurfaceMin;
            k0 = k1 + 1;
        }
        if (!vaut) return;
        pan.coupe = new Coupe();
        foreach (var h in caches) pan.coupe.caches.UnionWith(h);
    }

    // Pans voisins sur la même ligne : juste au bout, ou de l'autre côté d'une ouverture (porte, passage).
    IEnumerable<Pan> Prolongements(Pan pan, HashSet<(Vector2Int, Vector2Int)> trous)
    {
        var t = Tangente(pan.n);
        foreach (var (bout, sens) in new[] { (pan.cases[0], -t), (pan.cases[pan.cases.Count - 1], t) })
        {
            var c = bout + sens;
            int k = 0;
            while (k < LargeurCouloir && trous.Contains((c, pan.n))) { c += sens; k++; }
            if (panDe.TryGetValue((c, pan.n), out var v) && v != pan) yield return v;
        }
    }

    // Porte dans un pan bas d'office : basse aussi. Dans un pan abaissable : elle s'abaisse avec lui.
    bool PorteBasse(PorteGen p)
    {
        foreach (int k in new[] { -1, LargeurCouloir })
            if (panDe.TryGetValue((p.Case(k), p.n), out var pan) && pan.bas) return true;
        return false;
    }

    HashSet<Vector2Int> CachesAutourDe(PorteGen p)
    {
        HashSet<Vector2Int> l = null;
        foreach (int k in new[] { -1, LargeurCouloir })
            if (panDe.TryGetValue((p.Case(k), p.n), out var pan) && pan.coupe != null)
            {
                if (l == null) l = new HashSet<Vector2Int>();
                l.UnionWith(pan.coupe.caches);
            }
        return l;
    }

    static HashSet<(Vector2Int, Vector2Int)> Trous(List<PorteGen> ouvertures)
    {
        var trous = new HashSet<(Vector2Int, Vector2Int)>();
        foreach (var o in ouvertures)
            for (int k = 0; k < LargeurCouloir; k++) trous.Add((o.Case(k), o.n));
        return trous;
    }

    // Bords de normale n, rangés par ligne puis le long de la ligne.
    static List<Vector2Int> Bords(HashSet<Vector2Int> cases, HashSet<(Vector2Int, Vector2Int)> trous, Vector2Int n)
    {
        var t = Tangente(n);
        var bords = new List<Vector2Int>();
        foreach (var c in cases)
            if (!cases.Contains(c + n) && !trous.Contains((c, n))) bords.Add(c);
        bords.Sort((a, b) =>
        {
            int la = Dot(a, n * n), lb = Dot(b, n * n); // n*n : axe de la normale (valeurs absolues)
            if (la != lb) return la.CompareTo(lb);
            return Dot(a, t).CompareTo(Dot(b, t));
        });
        return bords;
    }

    // Murs sans torche ni lumière (passage derrière une fausse porte).
    bool sansTorches;
    // Cases de la salle hostile en construction : ses murs côté caméra s'abaissent quand elle est découverte.
    List<Vector2Int> casesHostile;
    bool CameraHostile(Vector2Int n) => casesHostile != null && CoteCamera(n);

    void ConstruireMurs(Transform parent, HashSet<Vector2Int> cases, List<PorteGen> ouvertures)
    {
        var trous = Trous(ouvertures);
        foreach (var n in Directions)
        {
            var t = Tangente(n);
            var bords = Bords(cases, trous, n);
            for (int i = 0; i < bords.Count;)
            {
                panDe.TryGetValue((bords[i], n), out var pan);
                int j = i;
                while (j + 1 < bords.Count && bords[j + 1] == bords[j] + t)
                {
                    panDe.TryGetValue((bords[j + 1], n), out var suivant);
                    if (suivant != pan) break;
                    j++;
                }
                bool cameraHostile = CameraHostile(n);
                bool bas = !cameraHostile && (CoteCamera(n) || (pan != null && pan.bas));
                var mur = PoserMur(parent, bords[i], j - i + 1, n, bas, out var visuel);
                System.Func<bool> estBas = bas ? (() => true) : (System.Func<bool>)(() => false);
                if (!bas && (cameraHostile || (pan != null && pan.coupe != null)))
                {
                    // Habillage : le mur haut et son double bas (caché) ; le brouillard échange les deux.
                    GameObject visuelBas = null;
                    if (visuel != null)
                    {
                        PoserMur(parent, bords[i], j - i + 1, n, true, out visuelBas, false);
                        if (visuelBas != null) visuelBas.SetActive(false);
                    }
                    var ab = new BrouillardEtage.Abaissable { mur = mur != null ? mur.transform : null, visuelHaut = visuel, visuelBas = visuelBas, derriere = cameraHostile ? casesHostile : new List<Vector2Int>(pan.coupe.caches) };
                    abaissables.Add(ab);
                    estBas = () => ab.bas;
                }
                for (int k = i; k <= j; k++) murBasDe[(bords[k], n)] = estBas;
                i = j + 1;
            }
        }
    }

    // Mur le long du bord de normale n, depuis la case « debut » sur « longueur » cases.
    // Avec un habillage : le cube reste (collisions) sans être dessiné, et « visuel » est le dessin posé à côté
    // (cube = false : seulement le dessin, pour le double bas d'un mur qui s'abaisse).
    GameObject PoserMur(Transform parent, Vector2Int debut, int longueur, Vector2Int n, bool bas, out GameObject visuel, bool cube = true)
    {
        var t = Tangente(n);
        float h = bas ? MurBas : MurHaut;
        Vector2 centre = (Vector2)debut + new Vector2(0.5f, 0.5f) + (Vector2)t * ((longueur - 1) * 0.5f) + (Vector2)n * 0.5f;
        float l = longueur + Epaisseur; // déborde un peu pour fermer les coins
        visuel = null;
        if (banque.habillage != null)
            visuel = banque.habillage.Mur(parent, bas ? "Habillage mur bas" : "Habillage mur", Monde(centre), l, h, n.x != 0, bas, new Vector3(-n.x, 0f, -n.y), !sansTorches);
        if (!cube) return null;
        var taille = n.x != 0 ? new Vector3(Epaisseur, h, l) : new Vector3(l, h, Epaisseur);
        var mur = Cube(bas ? "MurBas" : "Mur", parent, Monde(centre, h * 0.5f), taille, bas ? banque.murBas : banque.murHaut, true);
        Repeter(mur, l, h);
        if (visuel != null) mur.GetComponent<Renderer>().enabled = false;
        return mur;
    }

    // Étage habillé : plus de lumière globale quand un lutin y est (EclairageEtage).
    void Eclairage()
    {
        var ec = GetComponent<EclairageEtage>();
        if (banque.habillage == null) { if (ec != null) ec.enabled = false; return; }
        if (ec == null) ec = gameObject.AddComponent<EclairageEtage>();
        ec.enabled = true;
        ec.Configurer(banque.habillage);
    }

    // Sols : chaque cube « Sol » (salles, couloirs, hall) reçoit ses dalles.
    void HabillerSols(Transform racineSols)
    {
        if (banque.habillage == null) return;
        var sols = new List<Transform>();
        foreach (var r in racineSols.GetComponentsInChildren<Renderer>(true)) if (r.name == "Sol") sols.Add(r.transform);
        foreach (var t in sols) banque.habillage.HabillerSol(t);
        foreach (var t in sols) banque.habillage.SemerSol(t);
        HabillageEtage.PoserTapisSurDalles(racineSols);
    }

    // Répète la texture (s'il y en a une) sur la longueur, au lieu de l'étirer.
    static void Repeter(GameObject go, float l, float h)
    {
        var r = go.GetComponent<Renderer>();
        if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null) return;
        r.material.mainTextureScale = new Vector2(l / 2f, h > MurBas ? 1f : 1f);
    }

    // ---------- Portes ----------

    // Porte provisoire de l'étage 1 : bois épais (cube marron) avec une petite grille, qui descend dans le sol.
    // Sur un mur haut : 2,4 m de haut et un linteau au-dessus ; sur un mur bas (côté caméra) : 1 m.
    Porte ConstruirePorte(Transform parent, PorteGen p, string nom)
    {
        var go = new GameObject(nom);
        go.SetActive(false); // Porte.Awake après la configuration
        go.transform.SetParent(parent, false);
        bool bas = CoteCamera(p.n) || PorteBasse(p);
        var hab = banque.habillage;
        if (hab != null && hab.porteDouble != null)
        {
            // Porte double (habillage) : toujours en pleine hauteur ; linteau seulement dans un mur haut.
            go.transform.localPosition = Monde(CentrePorte(p));
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(p.n.x, 0f, p.n.y));
            var linteauD = bas ? null : Linteau(go.transform);
            hab.PorteDouble(go.transform, LargeurCouloir, bas, out var g, out var d);
            var porteD = go.AddComponent<Porte>();
            porteD.ConfigurerDouble(g, d, MurContreBattant(p, -1), MurContreBattant(p, 1),
                (battant, coupe) => hab.CouperA(battant, coupe ? battant.transform.position.y + MurBas : 100000f));
            var cachesD = bas ? null : CachesAutourDe(p);
            if (cachesD != null) abaissables.Add(new BrouillardEtage.Abaissable { porte = porteD, linteau = linteauD, derriere = new List<Vector2Int>(cachesD) });
            LinteauHostile(go.transform, p);
            go.SetActive(true);
            return porteD;
        }
        float h = bas ? MurBas : HautPorte;
        go.transform.localPosition = Monde(CentrePorte(p));
        go.transform.localRotation = Quaternion.LookRotation(new Vector3(p.n.x, 0f, p.n.y)); // +z local = vers l'extérieur
        var battant = BattantDePorte(go.transform, h, "Battant");
        var linteau = bas ? null : Linteau(go.transform);
        var porte = go.AddComponent<Porte>();
        porte.Configurer(battant, h + 0.1f);
        // Porte haute dans un pan de mur qui s'abaisse : elle s'abaisse avec lui (porte basse, sans linteau).
        var caches = bas ? null : CachesAutourDe(p);
        if (caches != null) abaissables.Add(new BrouillardEtage.Abaissable { porte = porte, linteau = linteau, derriere = new List<Vector2Int>(caches) });
        LinteauHostile(go.transform, p);
        go.SetActive(true);
        return porte;
    }

    // Porte côté caméra d'une salle hostile : le mur autour reste haut jusqu'à la découverte de la salle,
    // un linteau ferme le haut de la porte en attendant (il disparaît quand le mur s'abaisse).
    void LinteauHostile(Transform porte, PorteGen p)
    {
        if (!CameraHostile(p.n)) return;
        abaissables.Add(new BrouillardEtage.Abaissable { linteau = Linteau(porte), derriere = casesHostile });
    }

    Transform BattantDePorte(Transform parent, float h, string nom)
    {
        var battant = Cube(nom, parent, new Vector3(0f, h * 0.5f, 0f), new Vector3(LargeurCouloir, h, 0.35f), banque.porteBois, true).transform;
        // Petite grille (vue dans les deux sens) : fond sombre et trois barreaux.
        float y = h * 0.72f - h * 0.5f;
        float gh = Mathf.Min(0.5f, h * 0.35f);
        Cube("Grille fond", battant, new Vector3(0f, y / h, 0f), new Vector3(0.6f / LargeurCouloir, gh / h, 1.04f), banque.noir, false);
        for (int k = -1; k <= 1; k++)
            Cube("Barreau", battant, new Vector3(k * 0.18f / LargeurCouloir, y / h, 0f), new Vector3(0.05f / LargeurCouloir, gh / h, 1.12f), banque.grille, false);
        // Renforts horizontaux (bois épais).
        Cube("Renfort", battant, new Vector3(0f, -0.3f, 0f), new Vector3(1.02f, 0.08f, 1.1f), banque.grille, false);
        return battant;
    }

    GameObject Linteau(Transform porte)
    {
        float h = MurHaut - HautPorte;
        var cube = Cube("Linteau", porte, new Vector3(0f, HautPorte + h * 0.5f, 0f), new Vector3(LargeurCouloir + Epaisseur, h, Epaisseur), banque.murHaut, true);
        if (banque.habillage == null) return cube;
        // Habillage : le cube (collisions) et son dessin dans un même objet, montré ou caché d'un bloc.
        var linteau = new GameObject("Linteau").transform;
        linteau.SetParent(porte, false);
        cube.transform.SetParent(linteau, false);
        cube.GetComponent<Renderer>().enabled = false;
        banque.habillage.Mur(linteau, "Habillage linteau", new Vector3(0f, HautPorte, 0f), LargeurCouloir + Epaisseur, h, false, false, Vector3.back, false);
        return linteau.gameObject;
    }

    // Murs (cases du bord, normale) et leur hauteur du moment : un battant ouvert rabattu contre un mur bas est coupé.
    readonly Dictionary<(Vector2Int, Vector2Int), System.Func<bool>> murBasDe = new Dictionary<(Vector2Int, Vector2Int), System.Func<bool>>();

    // Le mur du couloir contre lequel se rabat le battant du côté « cote » (-1 gauche, +1 droite, repère de la porte).
    System.Func<bool> MurContreBattant(PorteGen p, int cote)
    {
        var droite = new Vector2(p.n.y, -p.n.x); // x local de la porte (LookRotation(n))
        var c = CentrePorte(p) + droite * cote + (Vector2)p.n * 0.5f;
        var cell = new Vector2Int(Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.y));
        var n = new Vector2Int(Mathf.RoundToInt(droite.x) * cote, Mathf.RoundToInt(droite.y) * cote);
        // Les murs du couloir sont construits après la porte : on regarde au moment de l'ouverture.
        return () => murBasDe.TryGetValue((cell, n), out var f) && f();
    }

    static Vector2 CentrePorte(PorteGen p) =>
        (Vector2)p.a + new Vector2(0.5f, 0.5f) + (Vector2)p.T * 1f + (Vector2)p.n * 0.5f;

    void ConstruireFaussePorte(Transform parent, PorteGen p, bool condamnee, Salle salle)
    {
        var go = new GameObject(condamnee ? "Fausse porte (condamnee)" : "Fausse porte");
        go.transform.SetParent(parent, false);
        // Le petit décor derrière est découvert avec la salle : dans un pan de mur qui s'abaisse, la fausse porte
        // est donc basse d'emblée.
        bool bas = CoteCamera(p.n) || PorteBasse(p) || CachesAutourDe(p) != null;
        bool porteDouble = banque.habillage != null && banque.habillage.porteDouble != null;
        if (porteDouble) bas = CoteCamera(p.n) || PorteBasse(p); // la porte double garde sa pleine hauteur
        float h = bas && !porteDouble ? MurBas : HautPorte;
        go.transform.localPosition = Monde(CentrePorte(p));
        go.transform.localRotation = Quaternion.LookRotation(new Vector3(p.n.x, 0f, p.n.y));
        if (porteDouble) banque.habillage.PorteDouble(go.transform, LargeurCouloir, bas, out _, out _);
        else BattantDePorte(go.transform, h, "Battant");
        if (!bas)
        {
            var lin = Linteau(go.transform);
            var caches = porteDouble ? CachesAutourDe(p) : null;
            if (caches != null) abaissables.Add(new BrouillardEtage.Abaissable { linteau = lin, derriere = new List<Vector2Int>(caches) });
        }
        if (condamnee)
        {
            // Planches en croix et chaîne, côté salle (-z local).
            for (int k = -1; k <= 1; k += 2)
            {
                var planche = Cube("Planche", go.transform, new Vector3(0f, h * 0.5f, -0.25f), new Vector3(LargeurCouloir * 0.95f, 0.22f, 0.08f), banque.planches, false);
                planche.transform.localRotation = Quaternion.Euler(0f, 0f, k * Mathf.Rad2Deg * Mathf.Atan2(h * 0.7f, LargeurCouloir));
            }
            Cube("Chaine", go.transform, new Vector3(0f, h * 0.45f, -0.3f), new Vector3(LargeurCouloir * 0.9f, 0.07f, 0.07f), banque.chaine, false);
            Cube("Cadenas", go.transform, new Vector3(0f, h * 0.45f, -0.34f), new Vector3(0.22f, 0.26f, 0.12f), banque.chaine, false);
        }
        LinteauHostile(go.transform, p);
        go.AddComponent<FaussePorte>().Definir(salle);
    }

    static GameObject Cube(string nom, Transform parent, Vector3 positionLocale, Vector3 taille, Material mat, bool collider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = positionLocale;
        go.transform.localScale = taille;
        if (!collider) Destroy(go.GetComponent<Collider>());
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    // =====================================================================
    // Test d'une salle de la banque (EcranDemo : « Tester une salle »)
    // =====================================================================

    // Pose la salle seule, loin de l'étage, avec sa porte d'entrée ; renvoie où mettre les lutins
    // (juste à l'intérieur, le combat démarre tout de suite).
    public Vector3 TesterSalle(ModeleSalle modele)
    {
        if (etage == null) etage = GetComponent<Etage>();
        rng = new System.Random(12345);
        panDe.Clear(); // salle seule : aucun mur à abaisser
        abaissables.Clear();
        murBasDe.Clear();
        plan.Clear();
        var forme = FormeTournee(modele, 0);
        PorteGen entreeLocale;
        if (modele.EntreeImposee) entreeLocale = EntreeImposeeLocale(modele);
        else
        {
            var spots = Emplacements(forme.cases, forme.bloquees, Vector2Int.down);
            if (spots.Count == 0) foreach (var n in Directions) { spots = Emplacements(forme.cases, forme.bloquees, n); if (spots.Count > 0) break; }
            spots.Sort((a, b) => Mathf.Abs(a.a.x + 1).CompareTo(Mathf.Abs(b.a.x + 1))); // la plus au milieu
            entreeLocale = spots[0];
        }
        var decalage = new Vector2Int(limites.xMin + 200, limites.yMin + 200); // loin de tout
        var e = new Espace { type = modele.EntreeImposee ? ZoneEtage.Type.Boss : ZoneEtage.Type.Salle, modele = modele, rotation = 0, translation = decalage, entree = Decaler(entreeLocale, decalage) };
        foreach (var r in modele.Rectangles) e.rects.Add(Decaler(r, decalage));
        e.Cases();

        var ancienne = racine;
        racine = new GameObject("Salle test - " + modele.NomSalle).transform;
        racine.SetParent(transform, false);
        var salle = ConstruireSalle(e, "Test - " + modele.NomSalle);
        var zoneTest = salle.GetComponent<ZoneEtage>();
        if (banque.habillage != null) banque.habillage.Eclairer(zoneTest.transform, racine, e.rects);
        HabillerSols(racine);
        zoneTest.RelireRendus();
        zoneTest.Decouverte = true;
        // Roche autour de la salle seule (le brouillard ne suit plus que cette zone).
        var brouillard = GetComponent<BrouillardEtage>();
        if (brouillard == null) brouillard = gameObject.AddComponent<BrouillardEtage>();
        brouillard.Preparer(racine, new[] { zoneTest }, new BrouillardEtage.Lien[0], new BrouillardEtage.Abaissable[0],
            banque.masse != null ? banque.masse : banque.murHaut, banque.noir, banque.murBas, banque.murHaut, banque.habillage);
        Eclairage();
        racine = ancienne;

        Vector2 dedans = CentrePorte(e.entree) - (Vector2)e.entree.n * 2.2f;
        return transform.TransformPoint(Monde(dedans, 0.1f));
    }
}
