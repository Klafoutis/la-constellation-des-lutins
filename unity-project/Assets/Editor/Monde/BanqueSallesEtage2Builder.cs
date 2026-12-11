using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Banque de salles de l'étage 2 (les gobelins chez eux) : les 20 salles du plan validé (doc « Plans des salles »,
// section Étage 2), dans Assets/Prefabs/Salles/Etage2/, et l'asset Assets/Data/Salles/BanqueSalles_Etage2.asset.
// Même principe que l'étage 1 (BanqueSallesEtage1Builder) : chaque prefab = ModeleSalle + Salle + sol + décor +
// ennemis ; les murs et les portes sont construits par GenerateurEtage.
//
// Retour de Roman (09/12) : les salles doivent être HABITÉES, quitte à être plus petites : beaucoup de bois, de trous
// dans les murs et le sol, de bazar, et plus d'ennemis. Chaque salle a donc :
// - sa mise en scène (decor) : les objets du thème (chaudron, paillasses, sièges du conseil…) ;
// - puis le remplissage (Habiter, tiré au hasard avec une graine par salle) :
//   * le long des murs : panneaux de planches, étais, brèches rapiécées, caisses, tonneaux, fagots ; objets hauts
//     contre les murs du fond (N, E), objets bas contre les murs côté caméra (S, W, coupés à 1 m) ;
//     le milieu de chaque mur (4,6 m) reste libre pour qu'une porte puisse y donner ;
//   * au sol : planchers et trous rapiécés, os, et du bazar qui casse d'un coup (DecorCassable : morceaux comme les
//     statues de l'étage 1), loin des ennemis et des murs.
// Décor : modèles maison de l'étage 2 (Prefabs/Monde/Etage2/{Decors, Reparations, Mobilier, Vivant}), quelques
// modèles de l'étage 1 (fontaine, autel, forge, statues) et les packs KayKit Dungeon et Halloween (échelle 0,5).
// Mécaniques : DortoirGobelins, ChampignonToxique, chaudron et linge (DecorCassable avec remplacement),
// PiegeALoup, AreneRats + RatArene.
//
// « Construire » ne touche pas une salle qui existe déjà (retouches à la main) ; « Reconstruire (écrase) » refait
// les 20 salles et la banque : à ne lancer qu'avec l'accord de Roman une fois les salles retouchées.
public static class BanqueSallesEtage2Builder
{
    const string DossierSalles = "Assets/Prefabs/Salles/Etage2";
    const string CheminBanque = "Assets/Data/Salles/BanqueSalles_Etage2.asset";
    const string Etage2 = "Assets/Prefabs/Monde/Etage2/";
    const float EchelleKit = 0.5f;
    const float HautDalles = 0.065f; // dessus des dalles du sol (habillage) : les décors sont posés dessus, pas dedans
    const float DemiPorte = 2.5f; // demi-largeur laissée libre au milieu de chaque mur (porte de 3 m + marge)

    const int Epee = 0, Fioles = 1, Paves = 2, Epines = 3;
    static readonly string[] Gobelins = { "Gobelin_Epee", "Gobelin_Fioles", "Gobelin_Paves", "Gobelin_Epines" };

    static readonly Color SolPierre = new Color(0.42f, 0.47f, 0.4f);
    static readonly Color Noir = new Color(0.02f, 0.02f, 0.03f);
    static readonly Color Terre = new Color(0.27f, 0.19f, 0.13f);
    static readonly Vector2Int[] CasesPierre = new Vector2Int[0];
    static readonly Vector2Int[] CasesBois = { new Vector2Int(7, 3) };

    static Material palette;

    [MenuItem("Monde/Étage 2/Construire la banque de salles de l'étage 2")]
    public static void Menu()
    {
        Construire(false);
        Debug.Log("Étage 2 : banque de salles prête (" + CheminBanque + "). Les prefabs existants n'ont pas été touchés.");
    }

    [MenuItem("Monde/Étage 2/Reconstruire les salles de l'étage 2 (écrase les prefabs)")]
    public static void MenuReconstruire()
    {
        if (!EditorUtility.DisplayDialog("Étage 2", "Refaire les 20 salles de l'étage 2 ? Les retouches à la main seront perdues.", "Reconstruire", "Annuler")) return;
        Construire(true);
        Debug.Log("Étage 2 : 20 salles reconstruites.");
    }

    // Refait seulement les salles demandées (numéros 1 à 20, ceux des fichiers) ; les autres prefabs et la banque
    // ne sont pas touchés. Pour execute_code : BanqueSallesEtage2Builder.ReconstruireSalles(1, 9, 10).
    public static void ReconstruireSalles(params int[] numeros)
    {
        Dossiers();
        palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        var specs = Specs();
        foreach (int n in numeros)
        {
            if (n < 1 || n > specs.Count) { Debug.LogWarning("Étage 2 : pas de salle " + n); continue; }
            CreerSalle(specs[n - 1], n - 1, $"{DossierSalles}/{n:00}_{NomFichier(specs[n - 1].nom)}.prefab");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Étage 2 : salles reconstruites : " + string.Join(", ", numeros));
    }

    public static BanqueSalles Construire(bool ecraser)
    {
        Dossiers();
        palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        var specs = Specs();
        var modeles = new List<ModeleSalle>();
        for (int i = 0; i < specs.Count; i++)
        {
            string chemin = $"{DossierSalles}/{i + 1:00}_{NomFichier(specs[i].nom)}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null || ecraser) prefab = CreerSalle(specs[i], i, chemin);
            modeles.Add(prefab.GetComponent<ModeleSalle>());
        }

        var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(CheminBanque);
        if (banque != null && !ecraser) return banque;
        if (banque == null)
        {
            banque = ScriptableObject.CreateInstance<BanqueSalles>();
            AssetDatabase.CreateAsset(banque, CheminBanque);
        }
        // Même base que l'étage 1 (murs, sols) ; marchand, hall et boss provisoires repris de l'étage 1
        // (le boss des 4 chefs sera conçu plus tard).
        var b1 = AssetDatabase.LoadAssetAtPath<BanqueSalles>("Assets/Data/Salles/BanqueSalles_Etage1.asset");
        banque.etage = 2;
        banque.salles = modeles;
        banque.nombreATirer = 10;
        if (b1 != null)
        {
            banque.salleMarchand = b1.salleMarchand;
            banque.salleBoss = b1.salleBoss;
            banque.decorDepart = DecorDepart(ecraser);
            banque.tailleHall = TailleHall;
            banque.trouHall = TrouHall;
            // Sol de dalles de l'étage 1, avec moins de végétation (Habillage_Etage2 : copie réglée de Habillage_Etage1).
            var h2 = AssetDatabase.LoadAssetAtPath<HabillageEtage>("Assets/Data/Salles/Habillage_Etage2.asset");
            banque.habillage = h2 != null ? h2 : b1.habillage;
            if (h2 != null) HabillerMursEtage2(h2);
            banque.chanceFaussePorte = b1.chanceFaussePorte;
            banque.chanceCondamnee = b1.chanceCondamnee;
            banque.sol = b1.sol; banque.murHaut = b1.murHaut; banque.murBas = b1.murBas;
            banque.porteBois = b1.porteBois; banque.grille = b1.grille; banque.planches = b1.planches;
            banque.chaine = b1.chaine; banque.noir = b1.noir; banque.masse = b1.masse;
        }
        EditorUtility.SetDirty(banque);
        AssetDatabase.SaveAssets();
        return banque;
    }


    // Habillage de l'étage 2 (copie de celui de l'étage 1) : sur les murs, plus de bannières, boucliers ni torches
    // de l'étage 1 (retour de Roman) mais des lanternes gobelines, des peaux, des têtes de bêtes et des planches.
    static void HabillerMursEtage2(HabillageEtage h)
    {
        if (h == null) return;
        GameObject M(string p) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Modeles/Etage2/" + p + ".fbx");
        h.torche = new HabillageEtage.DecorMural { modele = M("Mobilier/Lanterne_Murale"), echelle = 1f, hauteur = 0.3f };
        h.hauteurFlamme = 1.85f;     // la vitre de la lanterne (le modèle porte déjà sa hauteur)
        h.materiauFlamme = null;     // la lanterne brille d'elle-même (matériau lueur)
        h.decorsMuraux = new List<HabillageEtage.DecorMural>
        {
            new HabillageEtage.DecorMural { modele = M("Mobilier/Peau"), poids = 1f, echelle = 1f, hauteur = 0.5f },
            new HabillageEtage.DecorMural { modele = M("Mobilier/Tete_Bete"), poids = 1f, echelle = 1f, hauteur = 0f },
            // (Retour de Roman du 10/12 : plus de petits panneaux de planches, ils ressemblent à des portillons.)
        };
        EditorUtility.SetDirty(h);
    }

    // ---------- Les 20 salles ----------

    class Spec
    {
        public string nom;
        public ModeleSalle.Forme forme;
        public RectInt[] rects;
        public int[] ennemis = N(0, 0, 0, 0); // placés au hasard (épée, fioles, pavés, épines) ; les autres par le décor
        public System.Action<Ctx> decor;
        public Vector3 coffre;
        public float bazar = 1f;      // densité du bazar au sol
        public bool murs = true;      // remplissage le long des murs
        public RectInt fosse;         // fosse creusée 1 m sous le sol (sol percé, parois, bord invisible) ; vide = aucune
        public int rotations;         // quarts de tour permis (bits, 0 = tous) : garde les décors muraux sur les murs hauts
        public bool sombre;           // seules les lumières du décor : ni torches, ni lanternes, ni lumière d'ambiance
        public bool terre;            // sol de terre battue (pas de dalles)
        public RectInt gouffre;       // gouffre qui perce le sol (pas de sol dedans) ; vide = aucun
    }

    static RectInt R(int largeur, int profondeur) => new RectInt(-largeur / 2, -profondeur / 2, largeur, profondeur);
    static int[] N(int epee, int fioles, int paves, int epines) => new[] { epee, fioles, paves, epines };

    static List<Spec> Specs() => new List<Spec>
    {
        // 1. Dortoir : 6 gobelins à l'épée couchés sur 12 paillasses (yeux fermés, des « z » qui montent), réveillés tous
        // ensemble au premier coup. Retour de Roman (10/12) : plus petit, ni lanceurs ni gros gobelins.
        new Spec { nom = "Dortoir", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 10) }, coffre = new Vector3(0f, 0f, -2.5f), bazar = 0.4f,
            decor = c =>
            {
                c.Add<DortoirGobelins>();
                // 12 paillasses : deux rangées contre les murs N et S (hors des places de porte), deux tête-bêche au milieu.
                foreach (float x in new[] { -5f, -3.6f, 3.6f, 5f }) { c.P("M:Paillasse", x, 3.85f, 0f); c.P("M:Paillasse", x, -3.85f, 0f); }
                foreach (float x in new[] { -1.2f, 1.2f }) { c.P("M:Paillasse", x, 1.15f, 0f); c.P("M:Paillasse", x, -1.15f, 0f); }
                c.Ennemi(Epee, -5f, 2.9f, 180f); c.Ennemi(Epee, 3.6f, 2.9f, 180f);
                c.Ennemi(Epee, -3.6f, -2.9f, 0f); c.Ennemi(Epee, 5f, -2.9f, 0f);
                c.Ennemi(Epee, -1.2f, 0.2f, 180f); c.Ennemi(Epee, 1.2f, -0.2f, 0f);
                c.P("M:Lanterne_Posee", -2.5f, 0f, 0f, false); c.P("M:Lanterne_Posee", 2.5f, 0f, 0f, false);
            } },

        // 2. Cuisine : chaudron renversable au milieu, rats à la broche dans un coin.
        new Spec { nom = "Cuisine", forme = ModeleSalle.Forme.Petite, rects = new[] { R(10, 10) }, ennemis = N(3, 2, 0, 0), coffre = new Vector3(-2.5f, 0f, -2.5f),
            decor = c =>
            {
                var ch = c.P("M:Chaudron", 0f, 0.5f, 0f);
                ch.AddComponent<DecorCassable>().Definir(Prefab("M:Chaudron_Renverse"), Prefab("M:Flaque_Bouillon"), new Vector3(1.7f, 0f, 0f), CasesPierre);
                c.P("D:Feu_Pierres", 3.6f, 3.6f, -45f);
                c.Kit("K:shelves", -3.5f, 4.7f, 180f);
                c.Kit("K:table_medium_decorated_A", -4.2f, 3.4f, 90f);
                c.Mur('N', 3.4f, "M:Lanterne_Murale", 0.46f);
                c.Kit("K:plate_stack", -1.8f, 2f, 0f, cassable: true);
            } },

        // 3. Cour dépavée : le grand arrache les pavés du sol (trous rapiécés), vieilles colonnes étayées.
        new Spec { nom = "Cour dépavée", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(16, 14) }, ennemis = N(3, 0, 2, 0), coffre = new Vector3(0f, 0f, -2f), bazar = 0.7f,
            decor = c =>
            {
                foreach (var p in new[] { (-3f, 2f, 20f), (3.5f, -2.5f, -40f), (1f, 4f, 75f), (-4.5f, -3.5f, 130f), (5f, 3f, 10f) })
                    c.P("R:Rapiecage_Sol", p.Item1, p.Item2, p.Item3, false);
                c.P("R:Colonne_Ancienne", -4f, 3.5f, 0f); c.P("R:Colonne_Recente", 4f, -3.5f, 30f);
                c.Kit("K:rubble_half", 6.6f, -5.6f, 180f);
            } },

        // 4. Salle du butin : le trésor volé, un grand tas d'or et de coffres ouverts au milieu (M:Tas_Tresor).
        new Spec { nom = "Salle du butin", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 14) }, ennemis = N(3, 0, 0, 1), coffre = new Vector3(0f, 0f, -5f), bazar = 0.5f,
            decor = c =>
            {
                c.P("M:Tas_Tresor", 0f, 1f, 15f);
                // Les gardiens comptent l'or autour du tas.
                c.Ennemi(Epee, -2.6f, -1.6f, 40f); c.Ennemi(Epee, 2.9f, 2.6f, -120f);
                foreach (var p in new[] { (-3.6f, 3.4f), (3.4f, -1.9f), (-1.2f, -2.6f), (1.6f, 4.4f), (-3.9f, 0.2f) })
                    c.Kit("K:coin_stack_small", p.Item1, p.Item2, p.Item1 * 40f, cassable: true, verifier: true);
                var table = c.Kit("K:table_long", -4.4f, -4.6f, 0f);
                c.Sur(table, "K:coin_stack_medium", 0.4f, 0f); c.Sur(table, "M:Lanterne_Posee", -0.6f, 0f);
            } },

        // 5. Arène de paris : deux rats se battent au fond d'une fosse (1 m sous le sol, des ossements), les gobelins
        // parient autour. Au début du combat, les rats filent dans le trou de souris creusé dans la paroi de la fosse.
        new Spec { nom = "Arène de paris", forme = ModeleSalle.Forme.Grande, rects = new[] { R(18, 16) }, coffre = new Vector3(0f, 0f, -5.5f), bazar = 0.5f,
            fosse = new RectInt(-3, -3, 6, 6),
            decor = c =>
            {
                // Palissades autour de la fosse (2 par côté), tournées vers elle.
                foreach (float a in new[] { 0f, 90f, 180f, 270f })
                    foreach (float t in new[] { -1.5f, 1.5f })
                    {
                        var q = Quaternion.Euler(0f, a, 0f);
                        var p = q * new Vector3(t, 0f, 4.05f);
                        c.P("R:Palissade", p.x, p.z, a + 180f);
                    }
                // Trou de souris dans la paroi nord de la fosse, au fond ; les rats ressortent par celui du mur nord
                // de la salle (retour de Roman du 10/12) et repartent par lui une fois la salle finie.
                var trou = c.P("M:Trou_Souris", 1.4f, 2.98f, 180f, false, y: -1f);
                var trouSalle = c.Mur('N', -4.5f, "M:Trou_Souris", 0.2f, false);
                c.Rat(-0.8f, -0.3f, 90f, -1f); c.Rat(0.8f, -0.3f, -90f, -1f);
                c.Add<AreneRats>().Definir(trou.transform, null, trouSalle.transform);
                foreach (var o in new[] { ("H:ribcage", -1.9f, 1.6f), ("H:skull", 1.8f, -1.9f), ("H:bone_A", -1.2f, -2f), ("H:bone_B", 2.1f, 0.8f),
                                          ("H:bone_C", -2.2f, -0.6f), ("H:skull", -0.4f, 2.1f), ("H:bone_A", 0.6f, -1.2f) })
                    c.Kit(o.Item1, o.Item2, o.Item3, o.Item2 * 50f, bloque: false, collision: false, y: -1f);
                // Les parieurs, autour de la fosse, tournés vers les rats.
                foreach (var p in new[] { (0f, 5.6f, Epines), (-5.6f, 0f, Epee), (5.6f, 0.5f, Epee), (0.5f, -5.6f, Epee), (-5f, -5f, Fioles), (5f, 5f, Epee) })
                    c.Ennemi(p.Item3, p.Item1, p.Item2, Mathf.Atan2(-p.Item1, -p.Item2) * Mathf.Rad2Deg);
                c.Kit("H:bench", -6.4f, 5.2f, 135f, cassable: true); c.Kit("H:bench", 6.4f, -5.2f, -45f, cassable: true);
                c.P("D:Feu_Tonneau", -7.5f, -6.4f, 0f); c.P("M:Pique_Cranes", -7.8f, 6.8f, 135f);
            } },

        // 6. Taverne : le bar de fortune (plateau de planches sur trois tonneaux) devant l'étagère de caisses pleine de
        // bouteilles ; des tables avec tabourets. Retour de Roman (10/12) : bouteilles mieux rangées (sur le bar et
        // les tables, quelques-unes seulement par terre).
        new Spec { nom = "Taverne", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(14, 12) }, ennemis = N(3, 1, 1, 0), coffre = new Vector3(2.5f, 0f, -4.5f), bazar = 0.3f,
            decor = c =>
            {
                c.Mur('N', -4.3f, "M:Bar_Etagere", 0.3f);
                var bar = c.P("M:Bar_Comptoir", -4.1f, 3.3f, 180f);
                for (int k = 0; k < 7; k++)
                    c.Sur(bar, k % 3 == 1 ? "K:plate_small" : Bouteilles[(k * 3) & 7], -1.6f + k * 0.52f, (k % 2) * 0.16f - 0.08f);
                c.Kit("K:stool", -5.4f, 2.4f, 10f, cassable: true); c.Kit("K:stool", -4.1f, 2.3f, -20f, cassable: true); c.Kit("K:stool", -2.8f, 2.4f, 30f, cassable: true);
                c.Kit("K:barrel_large", 6.1f, 5.3f, 0f, cassable: true); c.Kit("K:barrel_small_stack", 6.3f, -5.2f, -90f, cassable: true);
                // Quatre tables avec tabourets : une bouteille ou deux et une assiette sur chacune.
                foreach (var t in new[] { (-2.2f, -0.6f), (1.4f, 1.2f), (3.8f, -3.4f), (-4.6f, -3.6f) })
                {
                    var table = c.Kit(t.Item1 > 0f ? "K:table_medium" : "K:table_small", t.Item1, t.Item2, t.Item1 * 13f);
                    c.Sur(table, Bouteilles[(int)(t.Item2 * 7 + 8) & 7], -0.2f, 0.05f);
                    c.Sur(table, Bouteilles[(int)(t.Item2 * 7 + 11) & 7], 0.18f, -0.1f);
                    c.Sur(table, "K:plate_small", 0.02f, 0.2f);
                    c.Kit("K:stool", t.Item1 - 1.1f, t.Item2 + 0.2f, 0f, cassable: true, verifier: true);
                    c.Kit("K:stool", t.Item1 + 1.1f, t.Item2 - 0.2f, 40f, cassable: true, verifier: true);
                    c.Kit("K:stool", t.Item1 + 0.1f, t.Item2 - 1.1f, 70f, cassable: true, verifier: true);
                }
                c.P("M:Lanterne_Posee", 4.9f, 3.3f, 0f, false);
                // Quelques bouteilles vides par terre, près des tables (elles cassent quand on marche dessus).
                var h = new System.Random(66);
                for (int k = 0; k < 6; k++)
                    c.Kit(Bouteilles[k & 7], Mathf.Lerp(-5f, 5f, (float)h.NextDouble()), Mathf.Lerp(-4.5f, 1.5f, (float)h.NextDouble()), k * 47f,
                          cassable: true, verifier: true, bloque: false);
            } },

        // 7. Salle de la fresque : couloir étroit dont le mur du fond porte une grande fresque tissée (l'histoire des
        // gobelins), en deux pans de part et d'autre de la place de la porte. Retours de Roman (10/12) : sans tags,
        // motifs discrets et tissés, devant le mur, sur toute la longueur de la salle.
        new Spec { nom = "Fresques taguées", forme = ModeleSalle.Forme.Fine, rects = new[] { R(6, 20) }, ennemis = N(2, 2, 0, 0), coffre = new Vector3(0f, 0f, -6f),
            rotations = 0b1001, // le mur E reste un mur haut (rotation 0 ou 270°)
            decor = c =>
            {
                c.Mur('E', -6.1f, "M:Tapisserie_Longue_A", 0.28f, false); c.Mur('E', 6.1f, "M:Tapisserie_Longue_B", 0.28f, false);
                c.Mur('W', 5f, "R:Etai_Ancien", 0.22f);
                c.Kit("H:bench", 1.6f, -5.5f, -90f, cassable: true); c.Kit("H:bench", 1.6f, 5.5f, -90f, cassable: true);
            } },


        // 8. Poste de guet : barricades et chevaux de frise, le guetteur au fond.
        new Spec { nom = "Poste de guet", forme = ModeleSalle.Forme.LargeCouloir, rects = new[] { R(10, 18) }, ennemis = N(2, 2, 1, 0), coffre = new Vector3(0f, 0f, -6f), bazar = 0.7f,
            decor = c =>
            {
                c.P("R:Portique_Recent", 0f, 8.6f, 180f);
                c.P("D:Cheval_De_Frise", -2.5f, 3f, 0f); c.P("D:Cheval_De_Frise", 2.5f, 3f, 0f);
                c.P("D:Barricade", -2f, -3f, 15f); c.P("D:Barricade", 2.3f, -3.5f, -10f);
            } },

        // 9. Lavoir : l'ancienne fontaine sert de bassin ; les draps cachent les ennemis et se déchirent.
        // Retour de Roman (10/12) : plus grand (16 × 12 au lieu de 12 × 10), plus de cordes à linge.
        new Spec { nom = "Lavoir", forme = ModeleSalle.Forme.Grande, rects = new[] { R(16, 12) }, ennemis = N(4, 1, 0, 0), coffre = new Vector3(-4.5f, 0f, -3.5f), bazar = 0.6f,
            decor = c =>
            {
                c.Kit("E1:Fontaine", 0f, 0f, 0f, 1f);
                // Retour de Roman (10/12) : trop de draps, on circulait mal ; trois cordes, loin du bassin et des portes.
                c.Linge(-4.6f, 3.6f, 0f); c.Linge(4.6f, -3.6f, 0f); c.Linge(-6.2f, -2.8f, 90f);
            } },

        // 10. Champignonnière : touffes luisantes qui lâchent un nuage toxique quand on les frappe.
        // Retour de Roman (10/12) : sol de terre, moins de touffes, aucune autre lumière que les champignons ;
        // on marche à travers les touffes (ChampignonToxique les rend traversables), dégâts du nuage réduits.
        new Spec { nom = "Champignonnière", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 12) }, ennemis = N(2, 2, 0, 0), coffre = new Vector3(0f, 0f, 0f), bazar = 0.3f,
            sombre = true, terre = true,
            decor = c =>
            {
                foreach (var t in new[] { ("Grande", -3.8f, 3.6f), ("Grande", 3.8f, -3.4f), ("Moyenne", -2.6f, -3f),
                                          ("Moyenne", 3.2f, 3.4f), ("Petite", -1.2f, 0.4f), ("Petite", 1.6f, -1.2f) })
                    c.P("V:Touffe_" + t.Item1, t.Item2, t.Item3, t.Item2 * 37f % 360f, false).AddComponent<ChampignonToxique>();
            } },

        // 11. Pont de planches. Retour de Roman (10/12) : un gouffre traverse toute la salle (6 m de large) ; on passe
        // sur un pont suspendu de planches, avec ses cordes et ses poteaux ; le sol s'arrête au bord du gouffre.
        new Spec { nom = "Pont de planches", forme = ModeleSalle.Forme.LargeCouloir, rects = new[] { R(10, 16) }, ennemis = N(3, 0, 1, 0), coffre = new Vector3(0f, 0f, -6f), bazar = 0.4f,
            gouffre = new RectInt(-5, -3, 10, 6),
            decor = c =>
            {
                c.P("M:Gouffre_Pont", 0f, 0f, 0f, false, y: -HautDalles);
                c.P("M:Pont_Suspendu", 0f, 0f, 0f, false, y: -HautDalles);
                c.Gouffre(new RectInt(-5, -3, 4, 6), new RectInt(1, -3, 4, 6), new RectInt(-1, -3, 2, 6));
                c.P("D:Torche_Racines", 2f, -4.2f, -45f); c.P("D:Torche_Racines", -2f, 4.2f, 135f);
                c.P("D:Pile_Planches", -3.2f, 4.4f, 0f, false); c.P("R:Fagots", 3.3f, -4.6f, 0f);
                c.Kit("K:barrel_small", -2.3f, -4.2f, 20f, cassable: true); c.Kit("K:barrel_small", 3f, 4.3f, 0f, cassable: true);
            } },


        // 12. Élevage de rats : enclos de palissades, feu de camp.
        // Retour de Roman (10/12) : la palissade de devant est la porte de l'enclos ; cassée, elle libère les rats qui
        // mordent les gobelins (AreneRats avec enclos), puis filent dans leur trou au fond de l'enclos.
        new Spec { nom = "Élevage de rats", forme = ModeleSalle.Forme.Petite, rects = new[] { R(10, 10) }, ennemis = N(3, 0, 0, 0), coffre = new Vector3(2f, 0f, -2f), bazar = 0.8f,
            decor = c =>
            {
                var porte = c.P("R:Palissade", -3.2f, 1.2f, 0f).AddComponent<DecorCassable>();
                porte.Definir(null, null, Vector3.zero, CasesBois);
                c.P("R:Palissade", -1.2f, 3.2f, -90f);
                c.Bloquer(-5, 1, 4, 4);
                var trou = c.P("M:Trou_Souris", -3.8f, 4.75f, 180f, false);
                c.Rat(-3.8f, 3.3f, 30f); c.Rat(-2.6f, 2.5f, 200f); c.Rat(-4.2f, 2.2f, 120f);
                c.Add<AreneRats>().Definir(trou.transform, porte);
                c.P("D:Feu_Pierres", 3.4f, -3.4f, -135f);
            } },

        // 13. Ferraillerie : l'ancienne forge, ils martèlent leurs armes rouillées.
        new Spec { nom = "Ferraillerie", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 12) }, ennemis = N(3, 0, 1, 1), coffre = new Vector3(0f, 0f, -2f),
            decor = c =>
            {
                c.Kit("E1:Foyer", -3.6f, 4.95f, 180f, 1f);
                c.Kit("E1:Bac_Trempe", 3.6f, 5.2f, 0f, 1f);
                c.Kit("E1:Ratelier", -5.7f, 3.8f, 90f, 1f); c.Kit("E1:Ratelier", 5.7f, -3.8f, -90f, 1f);
                c.P("D:Feu_Tonneau", -4.6f, -4.6f, 0f);
                c.Kit("K:sword_shield_broken", 4.8f, 3f, -60f, bloque: false, collision: false);
            } },

        // 14. Chapelle détournée : statues décapitées, autel devenu table de banquet, vieux tapis rouge taché jusqu'à l'autel.
        new Spec { nom = "Chapelle détournée", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 14) }, ennemis = N(3, 2, 0, 0), coffre = new Vector3(0f, 0f, -3f), bazar = 0.6f,
            decor = c =>
            {
                c.P("M:Tapis_Tache", 0f, 2.1f, 0f, false);
                c.Kit("E1:Autel", 0f, 6.1f, 0f, 1f);
                c.Kit("K:plate_food_A", -0.8f, 6.1f, 0f, bloque: false, collision: false, y: 1.3f);
                c.Kit("K:plate_food_B", 0.8f, 6.1f, 0f, bloque: false, collision: false, y: 1.3f);
                c.Statue("E1:Statue_Bouclier_Dormante", -4.6f, 5.6f, 180f); c.Statue("E1:Statue_DeuxEpees_Dormante", 4.6f, 5.6f, 180f);
                c.Statue("E1:Statue_DeuxEpees_Dormante", -5f, -4.5f, 90f); c.Statue("E1:Statue_Bouclier_Dormante", 5f, -4.5f, -90f);
                foreach (float x in new[] { -2.4f, 2.4f }) foreach (float z in new[] { -3f, 0.5f })
                    c.Kit("H:bench", x, z, 0f, cassable: true);
                c.Kit("H:shrine_candles", -5.2f, 1.5f, 90f);
            } },


        // 15. Salle des trophées : peaux, os et têtes des bêtes chassées dans la tour.
        new Spec { nom = "Salle des trophées", forme = ModeleSalle.Forme.Fine, rects = new[] { R(10, 14) }, ennemis = N(3, 0, 1, 0), coffre = new Vector3(0f, 0f, -4f),
            decor = c =>
            {
                c.Mur('N', -3.4f, "M:Tete_Bete", 0.02f); c.Mur('N', 3.4f, "M:Tete_Bete", 0.02f);
                c.Mur('E', 4.4f, "M:Tete_Bete", 0.02f);
                c.Mur('E', -4.2f, "M:Peau", 0.45f); c.Mur('W', 4.2f, "M:Peau", 0.45f);
                c.P("M:Pique_Cranes", -4.1f, 6.1f, 135f); c.P("M:Pique_Cranes", 4.1f, -6.1f, -45f);
                c.Kit("H:post_skull", -4.2f, -3.6f, 90f);
                c.Kit("H:ribcage", 2.2f, 5.2f, 0f, bloque: false, collision: false);
                c.P("M:Peau_Ours", 0f, 0f, 15f, false); // retour de Roman (10/12) : immense peau d'ours au milieu
            } },

        // 16. Dépotoir (en L) : un grand tas d'ordures qui s'étale sur le sol (comme le tas d'or du butin), os, ennemis
        // cachés derrière l'angle.
        new Spec { nom = "Dépotoir", forme = ModeleSalle.Forme.EnL, rects = new[] { new RectInt(-6, -6, 12, 6), new RectInt(-6, 0, 6, 6) }, ennemis = N(3, 1, 0, 0), coffre = new Vector3(-3f, 0f, 2.5f), bazar = 1.1f,
            decor = c =>
            {
                c.Kit("K:floor_dirt_large", 3f, -3f, 0f, bloque: false, collision: false);
                c.Kit("K:floor_dirt_large", -3f, 3f, 90f, bloque: false, collision: false);
                // Retours de Roman (10/12) : on gravit la montagne d'ordures, et la salle est plus sale.
                c.P("M:Tas_Ordures", 2.2f, -3f, 10f, false);
                c.Bloquer(0, -5, 5, 4); // le cœur de la butte (ses pentes restent libres)
                foreach (var o in new[] { (-3.8f, -3.8f, 0f), (-3.6f, 3.4f, 90f), (-1.4f, -2.4f, 180f) })
                    c.P("M:Ordures_Sol", o.Item1, o.Item2, o.Item3, false);
                c.Kit("K:rubble_half", -5f, 5.2f, 90f);
                c.Kit("K:table_long_broken", -4.6f, -1.6f, 90f);
            } },

        // 17. Salle du conseil : grande salle (18 x 16). Retour de Roman (10/12) : les quatre trônes des chefs au milieu,
        // autour d'une grande table ancienne gravée (M:Table_Conseil) posée sur le tapis taché ; des tapisseries aux
        // murs du fond ; de vieilles statues de la tour le long des murs.
        new Spec { nom = "Salle du conseil", forme = ModeleSalle.Forme.Grande, rects = new[] { R(18, 16) }, ennemis = N(4, 1, 0, 1), coffre = new Vector3(0f, 0f, -5.5f), bazar = 0.4f,
            rotations = 0b1001, // le mur E reste un mur haut (rotation 0 ou 270°)
            decor = c =>
            {
                c.P("M:Tapis_Tache", 0f, 0.5f, 90f, false);
                c.P("M:Table_Conseil", 0f, 0.5f, 0f);
                c.P("M:Siege_Ferraille", -3.2f, 0.5f, 90f); c.P("M:Siege_Pierre", 3.2f, 0.5f, -90f);
                c.P("M:Siege_Fioles", -0.9f, 2.4f, 180f); c.P("M:Siege_Piques", 0.9f, -1.4f, 0f);
                c.Mur('E', 5.4f, "M:Tapisserie_Butin", 0.28f, false); c.Mur('E', -5.4f, "M:Tapisserie_Conquete", 0.28f, false);
                c.P("D:Feu_Tonneau", -5.2f, 4.6f, 0f); c.P("D:Feu_Tonneau", 5.2f, -3.6f, 0f);
                c.Statue("E1:Statue_Bouclier_Dormante", -7.4f, 3.2f, 90f); c.Statue("E1:Statue_DeuxEpees_Dormante", 7.4f, 3.4f, -90f);
                c.Statue("E1:Statue_DeuxEpees_Dormante", -7.4f, -4f, 90f); c.Statue("E1:Statue_Bouclier_Dormante", 3.4f, 7f, 180f);
                c.Kit("K:chest_gold", -8f, -7f, 45f);
            } },

        // 18. Garde-manger : étals de nourriture contre le mur du fond, réserves, pièges à loup visibles qui immobilisent un instant.
        new Spec { nom = "Garde-manger", forme = ModeleSalle.Forme.Fine, rects = new[] { R(8, 14) }, ennemis = N(3, 1, 0, 0), coffre = new Vector3(0f, 0f, -5f), bazar = 0.5f,
            decor = c =>
            {
                c.Mur('E', 4.4f, "M:Etal_Nourriture", 0.5f); c.Mur('E', -4.4f, "M:Etal_Nourriture", 0.5f);
                foreach (var p in new[] { (-1.4f, -3.5f, 20f), (0.8f, -0.5f, -30f), (-1f, 2.5f, 70f), (0.6f, 5f, 0f), (0f, -5.5f, 45f) })
                    c.P("M:Piege", p.Item1, p.Item2, p.Item3, false).AddComponent<PiegeALoup>();
                c.Kit("K:shelves", -3.7f, 4.2f, 90f);
            } },


        // 19. Peinture de guerre : pots de couleur, miroirs volés, tags.
        new Spec { nom = "Peinture de guerre", forme = ModeleSalle.Forme.Petite, rects = new[] { R(8, 10) }, ennemis = N(3, 0, 0, 0), coffre = new Vector3(0f, 0f, -2f),
            decor = c =>
            {
                c.Mur('N', -3f, "M:Peinture", 0.34f); c.Mur('E', 3.3f, "M:Peinture", 0.34f);
                c.Kit("K:stool", 0.5f, 2.6f, 20f, cassable: true);
            } },

        // 20. Marché aux puces : étals à auvent de toile rayée couverts d'objets volés aux villageois.
        new Spec { nom = "Marché aux puces", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 12) }, ennemis = N(3, 1, 1, 0), coffre = new Vector3(0f, 0f, -2.5f), bazar = 0.7f,
            decor = c =>
            {
                c.Mur('N', -4.2f, "M:Etal_Marche_Rouge", 0.55f); c.Mur('N', 4.2f, "M:Etal_Marche_Bleu", 0.55f);
                c.Mur('E', -4.1f, "M:Etal_Marche_Vert", 0.55f);
                c.P("M:Etal_Marche_Rouge", -1.2f, 1.2f, 160f);
                c.Kit("K:trunk_medium_A", -4.6f, -5.2f, 0f, cassable: true); c.Kit("K:trunk_small_A", 1.8f, 2.6f, 160f, cassable: true);
                c.Kit("H:pumpkin_orange", 2f, -1.5f, 0f, cassable: true);
            } },

    };

    // ---------- Salle de départ (retour de Roman : pas le hall de l'étage 1) ----------
    // Petite salle sans ennemi : le grand escalier de pierre qu'on vient de monter s'enfonce dans un trou du sol
    // derrière les lutins (le sol du hall est percé par GenerateurEtage, BanqueSalles.trouHall), entre deux
    // balustrades et deux colonnes. Repère du décor : sortie vers +z, le hall couvre x [-6,5 ; 5,5], z [-6 ; 6] ;
    // les lutins apparaissent 1,5 m devant le trou.
    const int TailleHall = 12;
    static readonly Rect TrouHall = new Rect(-2.5f, -6f, 5f, 4f);

    static GameObject DecorDepart(bool ecraser)
    {
        const string chemin = DossierSalles + "/Speciales/Depart_Etage2.prefab";
        if (!AssetDatabase.IsValidFolder(DossierSalles + "/Speciales")) AssetDatabase.CreateFolder(DossierSalles, "Speciales");
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (existant != null && !ecraser) return existant;

        var racine = new GameObject("Depart_Etage2");
        var c = new Ctx { racine = racine.transform, decor = racine.transform, rects = new[] { new RectInt(-6, -6, 12, 12) }, hasard = new System.Random(1999) };
        c.principale = c.rects[0];
        var sombre = Materiau(new Color(0.03f, 0.03f, 0.04f));
        var marche = AssetDatabase.LoadAssetAtPath<GameObject>(CheminModele("E1:Marche"));

        // Le grand escalier : 7 marches de pierre qui descendent vers le fond, entre deux murets.
        float x0 = TrouHall.xMin + 0.3f, x1 = TrouHall.xMax - 0.3f, largeur = x1 - x0;
        const int nMarches = 7;
        float profondeur = TrouHall.height / nMarches, hauteur = 0.36f;
        for (int k = 0; k < nMarches; k++)
        {
            float dessus = -hauteur * (k + 1);
            float z = TrouHall.yMax - profondeur * (k + 0.5f);
            Bloc("Marche", racine.transform, new Vector3(0f, (dessus - 3f) * 0.5f, z), new Vector3(largeur, 3f + dessus, profondeur), palette, BlocPierre());
            if (marche != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(marche, racine.transform);
                m.name = "Nez de marche";
                m.transform.localPosition = new Vector3(0f, dessus - 0.05f, z);
                m.transform.localScale = new Vector3(largeur / 6.97f, 1f, profondeur / 0.77f);
            }
        }
        // Murets de part et d'autre et mur du fond : pierre en haut, noir en dessous (la cage s'enfonce dans le noir ;
        // vue de dehors, sous le bord du hall, elle se fond dans le fond sombre).
        foreach (float x in new[] { TrouHall.xMin + 0.15f, TrouHall.xMax - 0.15f })
        {
            Bloc("Muret de l'escalier", racine.transform, new Vector3(x, -0.4f, TrouHall.center.y), new Vector3(0.3f, 0.8f, TrouHall.height), palette, BlocPierre());
            Bloc("Muret (ombre)", racine.transform, new Vector3(x, -1.9f, TrouHall.center.y), new Vector3(0.3f, 2.2f, TrouHall.height), sombre, null);
        }
        Bloc("Fond de la cage", racine.transform, new Vector3(0f, -0.4f, TrouHall.yMin + 0.15f), new Vector3(TrouHall.width, 0.8f, 0.3f), palette, BlocPierre());
        Bloc("Fond de la cage (ombre)", racine.transform, new Vector3(0f, -1.9f, TrouHall.yMin + 0.15f), new Vector3(TrouHall.width, 2.2f, 0.3f), sombre, null);
        Bloc("Ombre du bas", racine.transform, new Vector3(0f, -2.6f, TrouHall.yMin + 0.9f), new Vector3(largeur, 0.05f, 1.5f), sombre, null);
        // On ne redescend pas : bord invisible.
        var bord = new GameObject("Bord du trou (invisible)").AddComponent<BoxCollider>();
        bord.transform.SetParent(racine.transform, false);
        bord.transform.localPosition = new Vector3(0f, 1f, TrouHall.center.y);
        bord.size = new Vector3(TrouHall.width, 2f, TrouHall.height);
        // Balustrades de pierre le long du trou, colonnes à l'arrivée.
        foreach (float s in new[] { -1f, 1f })
        {
            var b = c.Kit("E1:Rampe", s * (TrouHall.xMax + 0.25f), TrouHall.center.y, 0f, 1f);
            if (b != null) b.transform.GetChild(0).localScale = new Vector3(1f, 1f, TrouHall.height / 5.02f);
            c.Kit("E1:Colonne", s * (TrouHall.xMax + 0.45f), TrouHall.yMax + 0.4f, 0f, 1f);
            c.P("D:Torche_Trepied", s * (TrouHall.xMax + 1.5f), TrouHall.yMax + 0.6f, s * 160f);
        }
        // Les gobelins ont barricadé le palier puis l'ont laissé : planches, fagots, tonneaux, crânes en avertissement.
        c.P("D:Barricade", 3.4f, 2.6f, -25f); c.P("D:Pile_Planches", -5.2f, 3.4f, 90f, false);
        c.P("R:Fagots", -6.05f, 0.2f, 90f); c.P("M:Pique_Cranes", -2.8f, 5.1f, 200f);
        c.Kit("K:barrel_small_stack", 4.6f, 5.2f, 10f); c.Kit("K:barrel_small", 3.5f, 5.4f, 0f, cassable: true);
        c.Kit("K:barrel_small", 4.7f, -5.3f, 30f, cassable: true); c.Kit("K:barrel_large", 4.6f, -4.1f, 0f, cassable: true);
        c.Kit("K:barrel_small", -5.8f, 5.3f, -15f, cassable: true);
        c.P("R:Rapiecage_Sol", -3f, 1.6f, 35f, false); c.P("D:Plancher_Ancien", 1.8f, 1.2f, 90f, false);
        c.Kit("H:bone_A", -1f, 3.2f, 40f, bloque: false, collision: false); c.Kit("H:skull", 5f, 1.2f, 120f, cassable: true);

        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    static void Bloc(string nom, Transform parent, Vector3 pos, Vector3 taille, Material mat, Mesh mesh)
    {
        GameObject go;
        if (mesh != null)
        {
            go = new GameObject(nom);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // ---------- Fabrication d'une salle ----------

    class Ctx
    {
        public Transform racine, decor, ennemis;
        public RectInt[] rects;
        public RectInt principale;
        public System.Random hasard;
        public readonly List<RectInt> bloquees = new List<RectInt>();
        public readonly List<Vector2> occupees = new List<Vector2>();
        public int lanternes;
        public bool sombre;

        public T Add<T>() where T : Component => racine.gameObject.AddComponent<T>();

        // Emprises au sol (repère de la salle) de ce qui est posé : les objets « solides » ne se chevauchent pas,
        // les objets plats (planchers, rapiéçages, os) non plus entre eux. Les placements tirés au hasard (verifier)
        // sont annulés s'ils mordent sur une emprise ; ceux de la mise en scène sont posés tels quels.
        public readonly List<Rect> solides = new List<Rect>();
        public readonly List<Rect> plats = new List<Rect>();

        static bool Plat(Bounds b) => b.size.y < 0.25f;

        Rect Emprise(GameObject go)
        {
            var b = BornesLocales(go);
            var c = go.transform.localRotation * b.center + go.transform.localPosition;
            var s = Abs(go.transform.localRotation * b.size);
            return new Rect(c.x - s.x * 0.5f, c.z - s.z * 0.5f, s.x, s.z);
        }

        static bool Chevauche(Rect a, List<Rect> l, float marge)
        {
            var r = new Rect(a.x + marge, a.y + marge, a.width - 2f * marge, a.height - 2f * marge);
            foreach (var o in l) if (r.Overlaps(o)) return true;
            return false;
        }

        // Enregistre l'emprise ; avec verifier, détruit l'objet (et renvoie false) s'il mord sur un autre.
        bool Inscrire(GameObject go, bool verifier, bool posePar = false)
        {
            var b = BornesLocales(go);
            var e = Emprise(go);
            bool plat = Plat(b) && !posePar;
            if (verifier && !posePar && (Chevauche(e, solides, 0.06f) || Chevauche(e, reserves, 0f) || (plat && Chevauche(e, plats, 0.06f))))
            {
                Object.DestroyImmediate(go);
                return false;
            }
            if (!posePar) (plat ? plats : solides).Add(e);
            return true;
        }

        // Prefab maison de l'étage 2 (D: décors, R: réparations, M: mobilier, V: vivant).
        public GameObject P(string cle, float x, float z, float yaw, bool bloque = true, float y = 0f, bool verifier = false)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(cle), decor);
            go.transform.localPosition = new Vector3(x, y + HautDalles, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (!Inscrire(go, verifier, y > 0.3f)) return null;
            if (cle.StartsWith("D:Plancher")) TrouSousPlancher(go);
            if (bloque) BloquerBornes(go);
            if (cle.StartsWith("M:Lanterne")) lanternes++;
            return go;
        }

        // Les planchers sont posés sur les dalles (retour de Roman du 10/12 : plus de plaque noire de « trou » dessous).
        void TrouSousPlancher(GameObject planche)
        {
            var b = BornesLocales(planche);
            planche.transform.localPosition += Vector3.up * (0.015f - Mathf.Min(0f, b.min.y));
        }

        // Modèle d'un pack (K: KayKit Dungeon, H: KayKit Halloween, à l'échelle 0,5) ou de l'étage 1 (E1:, échelle 1),
        // dans un parent avec une boîte de collision. Les petits objets cassables cassent aussi quand on passe dessus.
        public GameObject Kit(string cle, float x, float z, float yaw, float echelle = EchelleKit,
                              bool cassable = false, bool bloque = true, bool collision = true, float y = 0f, bool verifier = false)
        {
            cle = SansCaisse(cle);
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(CheminModele(cle));
            if (modele == null) { Debug.LogWarning("Étage 2 : modèle introuvable " + cle); return null; }
            var racineObjet = new GameObject(modele.name);
            racineObjet.transform.SetParent(decor, false);
            racineObjet.transform.localPosition = new Vector3(x, y + HautDalles, z);
            racineObjet.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(modele, racineObjet.transform);
            inst.transform.localScale = Vector3.one * echelle;
            if (!Inscrire(racineObjet, verifier, y > 0.3f)) return null;
            var b = BornesLocales(racineObjet);
            bool surSupport = y > 0.3f;
            if (collision)
            {
                var bc = racineObjet.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = b.size;
                bc.isTrigger = surSupport; // sur une table : on le frappe, il ne bloque rien
            }
            if (cassable)
            {
                var dc = racineObjet.AddComponent<DecorCassable>();
                dc.Definir(null, null, Vector3.zero, Cases(cle), palette);
                if (!surSupport && b.size.y < 1.05f && Mathf.Max(b.size.x, b.size.z) < 1.15f)
                    dc.CasserAuPassage(Mathf.Max(b.size.x, b.size.z) * 0.5f + 0.45f);
            }
            if (bloque) BloquerBornes(racineObjet);
            return racineObjet;
        }

        // Objet posé sur le dessus d'un support (table, comptoir, étagère) ; dx, dz dans le repère du support.
        public GameObject Sur(GameObject support, string cle, float dx, float dz, float yaw = 0f)
        {
            if (support == null) return null;
            var b = BornesLocales(support);
            var p = support.transform.localPosition + support.transform.localRotation * new Vector3(b.center.x + dx, 0f, b.center.z + dz);
            float dessus = support.transform.localPosition.y + b.max.y - HautDalles;
            float lacet = support.transform.localEulerAngles.y + yaw + (dx * 97f % 40f);
            return cle.StartsWith("K:") || cle.StartsWith("H:")
                ? Kit(cle, p.x, p.z, lacet, cassable: true, bloque: false, y: dessus)
                : P(cle, p.x, p.z, lacet, false, dessus);
        }

        // Contre un mur de la pièce principale : N (+z), S (-z), E (+x), W (-x) ; t = position le long du mur ;
        // d = distance de l'origine du modèle au mur (la face visible des modèles maison regarde +z, le mur derrière).
        public GameObject Mur(char cote, float t, string cle, float d = 0.16f, bool bloque = true)
        {
            var p = SurMur(cote, Coord(cote, principale), t, d);
            return P(cle, p.x, p.z, p.y, bloque);
        }

        // Linge sur sa corde : les draps cachent ce qui est derrière et se déchirent d'un coup.
        public void Linge(float x, float z, float yaw)
        {
            var l = P("M:Linge", x, z, yaw);
            var dc = l.AddComponent<DecorCassable>();
            dc.Definir(Prefab("M:Linge_Dechire"), null, Vector3.zero, CasesBois);
            dc.SansMorceaux(); // le drap se déchire, rien ne vole
        }

        // Statue décapitée de l'étage 1 (éclate en pierre).
        public void Statue(string cle, float x, float z, float yaw) => Kit(cle, x, z, yaw, 1f, cassable: true);

        // Rat de l'arène et de l'élevage (RatArene).
        public RatArene Rat(float x, float z, float yaw, float y = 0f)
        {
            var go = P("V:Rat", x, z, yaw, false, y);
            return go.AddComponent<RatArene>(); // immortel : aucune collision, les coups ne le touchent pas
        }

        // Rat de l'élevage : décor vivant (attente), cassable.
        public void RatDecor(float x, float z, float yaw)
        {
            var go = P("V:Rat", x, z, yaw, false);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.4f, -0.2f);
            bc.size = new Vector3(0.8f, 0.8f, 1.6f);
            go.AddComponent<DecorCassable>().Definir(null, null, Vector3.zero, CasesPierre);
        }

        public void Ennemi(int type, float x, float z, float yaw)
        {
            Placer(PrefabGobelin(type), ennemis, new Vector3(x, 0f, z), yaw);
            solides.Add(new Rect(x - 0.6f, z - 0.6f, 1.2f, 1.2f));
            occupees.Add(new Vector2(x, z));
        }

        // Vide au-dessus duquel passe le pont : trou noir, bord invisible.
        public void Vide(RectInt r)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Vide";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(decor, false);
            go.transform.localPosition = new Vector3(r.center.x, 0.01f, r.center.y);
            go.transform.localScale = new Vector3(r.width, 0.02f, r.height);
            go.GetComponent<Renderer>().sharedMaterial = Materiau(Noir);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var bord = new GameObject("Bord du vide (invisible)").AddComponent<BoxCollider>();
            bord.transform.SetParent(decor, false);
            bord.transform.localPosition = new Vector3(r.center.x, 1f, r.center.y);
            bord.size = new Vector3(r.width, 2f, r.height);
            bloquees.Add(r);
        }

        public void Bloquer(int x, int z, int w, int h) => bloquees.Add(new RectInt(x, z, w, h));

        // Gouffre (modèle posé à part) : bords invisibles au-dessus des parties vides, sol invisible sous le pont.
        public void Gouffre(RectInt vide1, RectInt vide2, RectInt pont)
        {
            foreach (var r in new[] { vide1, vide2 })
            {
                var bord = new GameObject("Bord du gouffre (invisible)").AddComponent<BoxCollider>();
                bord.transform.SetParent(decor, false);
                bord.transform.localPosition = new Vector3(r.center.x, 1f, r.center.y);
                bord.size = new Vector3(r.width, 2f, r.height);
                bloquees.Add(r);
                solides.Add(new Rect(r.x, r.y, r.width, r.height));
            }
            var sol = new GameObject("Sol du pont (collision)").AddComponent<BoxCollider>();
            sol.transform.SetParent(racine, false);
            sol.transform.localPosition = new Vector3(pont.center.x, -0.1f, pont.center.y);
            sol.size = new Vector3(pont.width, 0.2f, pont.height);
        }

        void BloquerBornes(GameObject go)
        {
            var b = BornesLocales(go);
            b.center = go.transform.localRotation * b.center + go.transform.localPosition;
            b.size = Abs(go.transform.localRotation * b.size);
            int x0 = Mathf.FloorToInt(b.min.x + 0.15f), x1 = Mathf.CeilToInt(b.max.x - 0.15f);
            int z0 = Mathf.FloorToInt(b.min.z + 0.15f), z1 = Mathf.CeilToInt(b.max.z - 0.15f);
            bloquees.Add(new RectInt(x0, z0, Mathf.Max(1, x1 - x0), Mathf.Max(1, z1 - z0)));
            occupees.Add(new Vector2(b.center.x, b.center.z));
        }

        // ---------- Remplissage (la salle habitée) ----------

        // Fenêtres de porte : au milieu de chaque mur extérieur, 5 m le long du mur et 2,2 m vers l'intérieur restent
        // vides (le générateur y cherche la place d'une porte et du début de couloir).
        public readonly List<Rect> reserves = new List<Rect>();

        void ReserverPortes()
        {
            foreach (var r in rects)
                foreach (char cote in new[] { 'N', 'E', 'S', 'W' })
                {
                    bool horizontal = cote == 'N' || cote == 'S';
                    float a = horizontal ? r.xMin : r.yMin, b = horizontal ? r.xMax : r.yMax, coord = Coord(cote, r);
                    var dehors = SurMur(cote, coord, (a + b) * 0.5f, -0.5f);
                    if (DansLaSalle(dehors.x, dehors.z, 0f) || b - a < 5f) continue;
                    float m = (a + b) * 0.5f, d0 = cote == 'N' || cote == 'E' ? coord - 2.2f : coord;
                    reserves.Add(horizontal ? new Rect(m - DemiPorte, d0, 2f * DemiPorte, 2.2f) : new Rect(d0, m - DemiPorte, 2.2f, 2f * DemiPorte));
                }
        }

        public bool Libre(float x, float z, float marge)
        {
            foreach (var b in bloquees)
                if (x > b.xMin - marge && x < b.xMax + marge && z > b.yMin - marge && z < b.yMax + marge) return false;
            foreach (var r in reserves)
                if (x > r.xMin - marge && x < r.xMax + marge && z > r.yMin - marge && z < r.yMax + marge) return false;
            return true;
        }

        bool LoinDe(float x, float z, float distance)
        {
            foreach (var q in occupees) if (Vector2.Distance(q, new Vector2(x, z)) < distance) return false;
            return true;
        }

        bool DansLaSalle(float x, float z, float marge)
        {
            foreach (var r in rects)
                if (x > r.xMin + marge && x < r.xMax - marge && z > r.yMin + marge && z < r.yMax - marge) return true;
            return false;
        }

        float Hasard(float a, float b) => Mathf.Lerp(a, b, (float)hasard.NextDouble());
        T Tirer<T>(T[] liste) => liste[hasard.Next(liste.Length)];

        // Objets contre les murs du fond (N, E : murs hauts) — clé, largeur, distance au mur.
        // Distances au mur : la face des pierres du mur habillé est à 0,2 m de son axe (epaisseurVisuelle 0,4) ; les
        // planches doivent être devant (retour de Roman du 10/12 : des pierres passaient au travers).
        static readonly (string cle, float largeur, float d)[] MursHauts =
        {
            // Retours de Roman (10/12) : plus de réparations, plus de petits panneaux (ils font portillons), plus de poutres.
            ("D:Panneau", 1.8f, 0.21f), ("D:Panneau_Ancien", 2.6f, 0.28f),
            ("R:Breche_Petite", 1.6f, 0.23f), ("R:Breche_Grande", 2.7f, 0.23f), ("R:Breche_Petite", 1.6f, 0.23f), ("R:Breche_Grande", 2.7f, 0.23f),
            ("R:Etai_Recent", 0.6f, 0.22f), ("R:Etai_Ancien", 0.7f, 0.22f), ("D:Etai", 1.6f, 0.13f), ("R:Etai_Recent", 0.6f, 0.22f), ("R:Etai_Ancien", 0.7f, 0.22f),
            ("R:Portique_Ancien", 3.3f, 0.48f), ("R:Portique_Recent", 3.3f, 0.37f), ("R:Portique_Ancien", 3.3f, 0.48f),
            ("K:barrel_small_stack", 1.1f, 0.6f), ("K:barrel_large", 0.9f, 0.5f), ("K:shelves", 1f, 0.3f),
            ("R:Fagots", 2.1f, 0.45f), ("D:Pile_Poutres", 2.2f, 0.6f), ("D:Pile_Poutres", 2.2f, 0.6f), ("M:Lanterne_Murale", 0.6f, 0.46f),
        };
        // Objets contre les murs côté caméra (S, W : murs bas, coupés à 1 m).
        static readonly (string cle, float largeur, float d)[] MursBas =
        {
            ("K:barrel_small", 0.55f, 0.35f), ("K:barrel_small_stack", 1f, 0.35f), ("K:barrel_small", 0.55f, 0.35f), ("K:barrel_large", 0.8f, 0.45f),
            ("K:keg", 1f, 0.55f), ("R:Fagots", 2.1f, 0.45f), ("D:Pile_Planches", 2.1f, 0.6f), ("D:Barricade", 2.4f, 0.5f),
            ("K:trunk_small_A", 0.7f, 0.4f), ("H:bench", 1f, 0.4f), ("D:Pile_Poutres", 2.2f, 0.6f), ("D:Pile_Poutres", 2.2f, 0.6f),
        };
        // Bazar au sol, au milieu : tout casse d'un coup.
        static readonly string[] Bazar =
        {
            "K:barrel_small", "K:barrel_small", "K:stool", "K:stool", "K:bottle_A_brown", "K:bottle_B_green", "K:bottle_C_brown", "K:bottle_A_labeled_green",
            "K:plate_stack", "K:coin_stack_small", "K:trunk_small_B", "H:skull", "H:pumpkin_orange_small", "H:candle_triple", "R:Fagots",
        };
        static readonly string[] Os = { "H:bone_A", "H:bone_B", "H:bone_C", "H:ribcage" };

        public void Habiter(float bazar, bool murs)
        {
            ReserverPortes();
            if (murs)
            {
                if (!sombre) Torches();
                foreach (var r in rects)
                    foreach (char cote in new[] { 'N', 'E', 'S', 'W' })
                        RemplirMur(r, cote);
            }
            Sol(bazar);
        }

        // Le long d'un mur extérieur du rectangle r (un mur partagé avec l'autre rectangle d'une salle en L est sauté).
        void RemplirMur(RectInt r, char cote)
        {
            float coord = Coord(cote, r);
            bool horizontal = cote == 'N' || cote == 'S';
            float a = horizontal ? r.xMin : r.yMin, b = horizontal ? r.xMax : r.yMax;
            // Mur intérieur d'une salle en L : de l'autre côté, c'est encore la salle.
            var dehors = SurMur(cote, coord, (a + b) * 0.5f, -0.5f);
            if (DansLaSalle(dehors.x, dehors.z, 0f)) return;
            bool haut = cote == 'N' || cote == 'E';
            var liste = haut ? MursHauts : MursBas;
            float milieu = (a + b) * 0.5f;
            float t = a + Hasard(0.5f, 1.1f);
            int essais = 0;
            while (t < b - 0.5f && essais++ < 40)
            {
                var o = Tirer(liste);
                if (o.cle == "M:Lanterne_Murale" && (lanternes >= 2 || sombre)) continue;
                float debut = t, fin = t + o.largeur;
                if (fin > b - 0.4f) { t += 0.4f; continue; }
                if (fin > milieu - DemiPorte && debut < milieu + DemiPorte) { t = milieu + DemiPorte + 0.1f; continue; }
                float c = (debut + fin) * 0.5f;
                var p = SurMur(cote, coord, c, o.d);
                if (!Libre(p.x, p.z, 0.05f)) { t += 0.6f; continue; }
                if (o.cle.StartsWith("K:") || o.cle.StartsWith("H:"))
                {
                    bool casse = !o.cle.Contains("shelves");
                    Kit(o.cle, p.x, p.z, p.y + Hasard(-12f, 12f), cassable: casse, verifier: true);
                }
                else P(o.cle, p.x, p.z, p.y, !o.cle.StartsWith("D:Pile_Planches"), verifier: true);
                // Parfois un petit tonneau ou une caisse au pied.
                if (haut && hasard.NextDouble() < 0.3)
                {
                    var q = SurMur(cote, coord, c + Hasard(-0.5f, 0.5f), o.d + 0.9f);
                    if (Libre(q.x, q.z, 0.2f)) Kit(Tirer(new[] { "K:barrel_small", "K:bottle_B_brown", "K:bottle_A_green" }), q.x, q.z, Hasard(0f, 360f), cassable: true, verifier: true);
                }
                t = fin + Hasard(0.15f, 0.7f);
            }
        }

        // Torches sur pied dans les coins du fond si la salle manque de lumière.
        void Torches()
        {
            int lumieres = decor.GetComponentsInChildren<Light>(true).Length;
            var r = principale;
            foreach (var coin in new[] { new Vector2(r.xMin + 0.7f, r.yMax - 0.7f), new Vector2(r.xMax - 0.7f, r.yMax - 0.7f), new Vector2(r.xMax - 0.7f, r.yMin + 0.7f) })
            {
                if (lumieres >= 3) break;
                if (!Libre(coin.x, coin.y, 0.1f)) continue;
                if (P(hasard.NextDouble() < 0.5 ? "D:Torche_Trepied" : "D:Torche_Racines", coin.x, coin.y, Mathf.Atan2(-coin.x, -coin.y) * Mathf.Rad2Deg, verifier: true) == null) continue;
                lumieres++;
            }
        }

        void Sol(float densite)
        {
            float aire = 0f;
            foreach (var r in rects) aire += r.width * r.height;

            // Planchers et trous rapiécés (on marche dessus), un peu d'os.
            var plaques = new List<Vector2>();
            int nPlaques = Mathf.Max(2, Mathf.RoundToInt(aire / 20f * Mathf.Clamp(densite, 0.5f, 1.2f)));
            for (int k = 0, essais = 0; k < nPlaques && essais < 200; essais++)
            {
                var r = rects[hasard.Next(rects.Length)];
                float x = Hasard(r.xMin + 1.4f, r.xMax - 1.4f), z = Hasard(r.yMin + 1.4f, r.yMax - 1.4f);
                bool loin = true;
                foreach (var q in plaques) if (Vector2.Distance(q, new Vector2(x, z)) < 2.2f) { loin = false; break; }
                if (!loin || !Libre(x, z, 0.6f)) continue;
                plaques.Add(new Vector2(x, z));
                string cle = Tirer(new[] { "R:Rapiecage_Sol", "R:Rapiecage_Sol", "D:Plancher", "D:Plancher_Ancien" });
                if (P(cle, x, z, Hasard(0f, 360f), false, verifier: true) == null) continue;
                k++;
            }
            int nOs = Mathf.RoundToInt(aire / 30f);
            for (int k = 0, essais = 0; k < nOs && essais < 100; essais++)
            {
                var r = rects[hasard.Next(rects.Length)];
                float x = Hasard(r.xMin + 1f, r.xMax - 1f), z = Hasard(r.yMin + 1f, r.yMax - 1f);
                if (!Libre(x, z, 0.3f)) continue;
                if (Kit(Tirer(Os), x, z, Hasard(0f, 360f), bloque: false, collision: false, verifier: true) == null) continue;
                k++;
            }

            // Bazar cassable : loin des murs (1,3 m), des ennemis et des autres objets ; parfois en petit tas.
            int n = Mathf.RoundToInt(aire * 0.06f * densite);
            for (int k = 0, essais = 0; k < n && essais < 400; essais++)
            {
                var r = rects[hasard.Next(rects.Length)];
                float x = Hasard(r.xMin + 1.3f, r.xMax - 1.3f), z = Hasard(r.yMin + 1.3f, r.yMax - 1.3f);
                if (!DansLaSalle(x, z, 1.2f) || !Libre(x, z, 0.5f) || !LoinDe(x, z, 1.5f)) continue;
                int tas = hasard.NextDouble() < 0.35 ? 2 + hasard.Next(2) : 1;
                for (int j = 0; j < tas; j++)
                {
                    float dx = j == 0 ? 0f : Hasard(-0.6f, 0.6f), dz = j == 0 ? 0f : Hasard(-0.6f, 0.6f);
                    string cle = Tirer(Bazar);
                    if (cle.StartsWith("R:"))
                    {
                        var f = P(cle, x + dx, z + dz, Hasard(0f, 360f), verifier: true);
                        if (f != null) { var dc = f.AddComponent<DecorCassable>(); dc.Definir(null, null, Vector3.zero, CasesBois); dc.CasserAuPassage(1.3f); }
                    }
                    else Kit(cle, x + dx, z + dz, Hasard(0f, 360f), cassable: true, verifier: true);
                }
                k++;
            }
        }
    }

    // Repère d'un mur : position du mur (z pour N/S, x pour E/W) du rectangle r.
    static float Coord(char cote, RectInt r) => cote == 'N' ? r.yMax : cote == 'S' ? r.yMin : cote == 'E' ? r.xMax : r.xMin;

    // Point contre un mur, à la distance d vers l'intérieur ; y = yaw qui tourne la face +z du modèle vers la salle.
    static Vector3 SurMur(char cote, float coord, float t, float d)
    {
        switch (cote)
        {
            case 'N': return new Vector3(t, 180f, coord - d);
            case 'S': return new Vector3(t, 0f, coord + d);
            case 'E': return new Vector3(coord - d, -90f, t);
            default: return new Vector3(coord + d, 90f, t);
        }
    }

    static Vector2Int[] Cases(string cle)
    {
        if (cle.StartsWith("E1:") || cle.Contains("skull") || cle.Contains("bone") || cle.Contains("candle")) return CasesPierre;
        return CasesBois;
    }

    // Boîte englobante des rendus d'un objet, dans son propre repère (sans les particules).
    static Bounds BornesLocales(GameObject go)
    {
        var inv = go.transform.worldToLocalMatrix;
        bool premier = true;
        var b = new Bounds(Vector3.up * 0.5f, Vector3.one);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            var rb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = inv.MultiplyPoint3x4(new Vector3(i % 2 == 0 ? rb.min.x : rb.max.x, (i / 2) % 2 == 0 ? rb.min.y : rb.max.y, i < 4 ? rb.min.z : rb.max.z));
                if (premier) { b = new Bounds(p, Vector3.zero); premier = false; }
                else b.Encapsulate(p);
            }
        }
        return b;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    static string CheminModele(string cle)
    {
        string nom = cle.Substring(cle.IndexOf(':') + 1);
        if (cle.StartsWith("K:")) return "Assets/ThirdParty/KayKit_Dungeon/" + nom + ".fbx";
        if (cle.StartsWith("H:")) return "Assets/ThirdParty/KayKit_Halloween/" + nom + ".fbx";
        return "Assets/Modeles/Etage1/" + nom + ".fbx";
    }

    static GameObject Prefab(string cle)
    {
        string nom = cle.Substring(2);
        string dossier = cle[0] == 'D' ? "Decors" : cle[0] == 'R' ? "Reparations" : cle[0] == 'M' ? "Mobilier" : "Vivant";
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Etage2 + dossier + "/" + nom + ".prefab");
        if (p == null) Debug.LogError("Étage 2 : prefab introuvable " + cle);
        return p;
    }

    static GameObject PrefabGobelin(int type) => AssetDatabase.LoadAssetAtPath<GameObject>(Etage2 + Gobelins[type] + ".prefab");

    static GameObject CreerSalle(Spec s, int index, string chemin)
    {
        var racine = new GameObject(s.nom);
        Sol(racine.transform, s.rects, s.fosse, s.gouffre);
        // Sol de terre : le cube ne s'appelle plus « Sol », l'habillage n'y pose ni dalles ni herbes.
        if (s.terre)
            foreach (Transform t in racine.transform)
                if (t.name == "Sol") { t.name = "Sol de terre"; t.GetComponent<Renderer>().sharedMaterial = Materiau(Terre); }
        var c = new Ctx { racine = racine.transform, rects = s.rects, principale = s.rects[0], hasard = new System.Random(2000 + index), sombre = s.sombre };
        c.decor = new GameObject("Decor").transform;
        c.decor.SetParent(racine.transform, false);
        c.ennemis = new GameObject("Ennemis").transform;
        c.ennemis.SetParent(racine.transform, false);
        if (s.fosse.width > 0) { c.Bloquer(s.fosse.x, s.fosse.y, s.fosse.width, s.fosse.height); c.solides.Add(new Rect(s.fosse.x, s.fosse.y, s.fosse.width, s.fosse.height)); }
        s.decor(c);

        // Ennemis au hasard, puis le remplissage autour d'eux.
        var hasard = new System.Random(3000 + index);
        var places = new List<Vector2>(c.occupees);
        for (int t = 0; t < s.ennemis.Length; t++)
            for (int k = 0; k < s.ennemis[t]; k++)
            {
                var p = PlaceLibre(s.rects, c.bloquees, places, hasard, s.nom);
                places.Add(p);
                c.occupees.Add(p);
                c.solides.Add(new Rect(p.x - 0.6f, p.y - 0.6f, 1.2f, 1.2f));
                Placer(PrefabGobelin(t), c.ennemis, new Vector3(p.x, 0f, p.y), Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg);
            }
        c.Habiter(s.bazar, s.murs);

        if (racine.GetComponent<Salle>() == null) racine.AddComponent<Salle>();
        var modele = racine.AddComponent<ModeleSalle>();
        modele.Definir(s.nom, s.forme, s.rects, c.bloquees.ToArray(), s.coffre, false);
        modele.RendreSombre(s.sombre);
        modele.PermettreRotations(s.rotations);
        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    // Place d'un ennemi : à 1,5 m des murs, hors des zones bloquées, à 1,6 m des autres.
    static Vector2 PlaceLibre(RectInt[] rects, List<RectInt> bloquees, List<Vector2> prises, System.Random hasard, string nom)
    {
        Vector2 meilleure = Vector2.zero;
        for (int essai = 0; essai < 400; essai++)
        {
            var r = rects[hasard.Next(rects.Length)];
            const float marge = 1.5f;
            float x = Mathf.Lerp(r.xMin + marge, r.xMax - marge, (float)hasard.NextDouble());
            float z = Mathf.Lerp(r.yMin + marge, r.yMax - marge, (float)hasard.NextDouble());
            var p = new Vector2(Mathf.Round(x * 2f) * 0.5f, Mathf.Round(z * 2f) * 0.5f);
            meilleure = p;
            bool ok = true;
            foreach (var b in bloquees)
                if (p.x > b.xMin - 0.7f && p.x < b.xMax + 0.7f && p.y > b.yMin - 0.7f && p.y < b.yMax + 0.7f) { ok = false; break; }
            if (ok) foreach (var q in prises) if (Vector2.Distance(p, q) < 1.6f) { ok = false; break; }
            if (ok) return p;
        }
        Debug.LogWarning($"Étage 2 : pas de place libre pour un ennemi ({nom}), il est posé au mieux.");
        return meilleure;
    }

    static void Placer(GameObject prefab, Transform parent, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    static void Sol(Transform parent, RectInt[] rects, RectInt fosse = default, RectInt gouffre = default)
    {
        foreach (var r0 in rects)
            foreach (var r1 in Moins(r0, fosse))
                foreach (var r in Moins(r1, gouffre))
                    CubeSol(parent, new Vector3(r.center.x, -0.1f, r.center.y), new Vector3(r.width, 0.2f, r.height));
        if (fosse.width <= 0) return;

        // La fosse : sol 1 m plus bas (dallé par l'habillage comme les autres), parois de pierre, bord invisible.
        CubeSol(parent, new Vector3(fosse.center.x, -1.1f, fosse.center.y), new Vector3(fosse.width, 0.2f, fosse.height));
        var c = new Vector3(fosse.center.x, 0f, fosse.center.y);
        float w = fosse.width, h = fosse.height;
        foreach (var p in new[] { (new Vector3(0f, 0f, h * 0.5f - 0.1f), new Vector3(w, 1.02f, 0.2f)), (new Vector3(0f, 0f, -h * 0.5f + 0.1f), new Vector3(w, 1.02f, 0.2f)),
                                  (new Vector3(w * 0.5f - 0.1f, 0f, 0f), new Vector3(0.2f, 1.02f, h)), (new Vector3(-w * 0.5f + 0.1f, 0f, 0f), new Vector3(0.2f, 1.02f, h)) })
        {
            var paroi = new GameObject("Paroi de la fosse");
            paroi.transform.SetParent(parent, false);
            paroi.transform.localPosition = c + p.Item1 + Vector3.down * 0.5f;
            paroi.transform.localScale = p.Item2;
            paroi.AddComponent<MeshFilter>().sharedMesh = BlocPierre();
            paroi.AddComponent<MeshRenderer>().sharedMaterial = palette;
        }
        var bord = new GameObject("Bord de la fosse (invisible)").AddComponent<BoxCollider>();
        bord.transform.SetParent(parent, false);
        bord.transform.localPosition = c + Vector3.up * 1f;
        bord.size = new Vector3(w, 2f, h);
    }

    static void CubeSol(Transform parent, Vector3 pos, Vector3 taille)
    {
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sol.name = "Sol";
        sol.transform.SetParent(parent, false);
        sol.transform.localPosition = pos;
        sol.transform.localScale = taille;
        sol.GetComponent<Renderer>().sharedMaterial = Materiau(SolPierre);
    }

    // Rectangle r moins le trou t (au plus 4 morceaux).
    static List<RectInt> Moins(RectInt r, RectInt t)
    {
        var l = new List<RectInt>();
        int x0 = Mathf.Max(t.xMin, r.xMin), x1 = Mathf.Min(t.xMax, r.xMax), z0 = Mathf.Max(t.yMin, r.yMin), z1 = Mathf.Min(t.yMax, r.yMax);
        if (t.width <= 0 || x0 >= x1 || z0 >= z1) { l.Add(r); return l; }
        if (z0 > r.yMin) l.Add(new RectInt(r.xMin, r.yMin, r.width, z0 - r.yMin));
        if (z1 < r.yMax) l.Add(new RectInt(r.xMin, z1, r.width, r.yMax - z1));
        if (x0 > r.xMin) l.Add(new RectInt(r.xMin, z0, x0 - r.xMin, z1 - z0));
        if (x1 < r.xMax) l.Add(new RectInt(x1, z0, r.xMax - x1, z1 - z0));
        return l;
    }

    // Cube unité peint dans la case pierre de la palette (dessus clair, côtés plus sombres) : parois, marches.
    static Mesh BlocPierre()
    {
        const string chemin = "Assets/Modeles/Etage2/BlocPierre.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (m != null) return m;
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        m = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(tmp);
        var n = m.normals;
        var uv = new Vector2[m.vertexCount];
        const float u = (1 * 128 + 64) / 1024f; // case pierre (1, 0)
        for (int i = 0; i < uv.Length; i++)
        {
            float teinte = n[i].y > 0.5f ? 0.3f : n[i].y < -0.5f ? 0.9f : 0.62f + 0.06f * (i % 3);
            uv[i] = new Vector2(u, 1f - (10 + teinte * 236) / 1024f);
        }
        m.uv = uv;
        m.name = "BlocPierre";
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    static string SansCaisse(string cle) => cle == "K:box_small" ? "K:barrel_small" : cle == "K:box_large" ? "K:barrel_large" : cle == "K:crates_stacked" ? "K:barrel_small_stack" : cle;

    static readonly string[] Bouteilles =
    {
        "K:bottle_A_brown", "K:bottle_A_green", "K:bottle_B_brown", "K:bottle_B_green",
        "K:bottle_C_brown", "K:bottle_C_green", "K:bottle_A_labeled_brown", "K:bottle_A_labeled_green",
    };

    static Material Materiau(Color couleur)
    {
        string path = "Assets/Materials/Monde/Provisoire_" + ColorUtility.ToHtmlStringRGB(couleur) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { color = couleur };
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static string NomFichier(string nom)
    {
        var s = nom.Replace(' ', '_').Replace('\'', '_');
        string avec = "àâäéèêëîïôöùûüçÉ", sans = "aaaeeeeiioouuucE";
        for (int i = 0; i < avec.Length; i++) s = s.Replace(avec[i], sans[i]);
        return s;
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder(DossierSalles)) AssetDatabase.CreateFolder("Assets/Prefabs/Salles", "Etage2");
        if (!AssetDatabase.IsValidFolder("Assets/Data/Salles")) AssetDatabase.CreateFolder("Assets/Data", "Salles");
    }
}
