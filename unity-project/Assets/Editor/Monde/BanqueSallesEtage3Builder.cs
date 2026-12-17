using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Banque de salles de l'étage 3 : les anciens ateliers des gnomes, qui ont fui il y a peu ; les lutins du village,
// devenus soldats de la magicienne, y vivent et s'y entraînent (entrés par le passage secret de la bibliothèque).
// Steampunk raffiné, peu de poussière, pas de décor chevaleresque ; lumière chaude des lampes à gaz, arcs bleus près
// des machines électriques ; le décor lourd est contre les murs et dans les coins.
// - 20 salles (plan validé par Roman) dans Assets/Prefabs/Salles/Etage3/, banque Assets/Data/Salles/BanqueSalles_Etage3.asset ;
// - salles spéciales (Speciales/) : arrivée (on sort d'un rayonnage pivotant, à côté de l'ancienne cage d'escalier
//   effondrée), annexe du marchand (cabane à outils), salle du boss = le hangar à dirigeables vide (pas de boss :
//   la salle se termine dès l'entrée, l'étoile se prend et l'escalier mène à l'étage 4).
// Décor : modèles maison de l'étage 3 (ModelesEtage3Builder, Prefabs/Monde/Etage3/{Structure, Lumieres, Machines, Decor}).
// Ennemis : les 4 lutins de l'étage 3 (Etage3Builder) ; leur nombre augmente avec la taille de la salle.
// Mécaniques (sur des enfants « Mecanique… » de la salle, pour laisser le décor au regroupement statique) :
// CibleSurRail, CouvertureBlindee, BobinesArcs + BobineGnome, DortoirLutins + ReveilGnome, TapisRoulant, JetsVapeur,
// rigoles de fonte (bords invisibles, passerelles), VoieWagonnet.
//
// « Construire » ne touche pas une salle qui existe déjà (retouches à la main) ; « Reconstruire (écrase) » refait tout.
public static class BanqueSallesEtage3Builder
{
    const string DossierSalles = "Assets/Prefabs/Salles/Etage3";
    const string CheminBanque = "Assets/Data/Salles/BanqueSalles_Etage3.asset";
    const string Modeles = ModelesEtage3Builder.Prefabs;
    const float HautDalles = 0.056f;  // dessus des dalles de l'étage 3 (pavés et incrustations)
    const float DemiPorte = 2.5f;     // demi-largeur laissée libre au milieu de chaque mur (porte de 3 m + marge)
    const float FaceMur = 0.3f;       // face du mur habillé (epaisseurVisuelle 0,6)

    const int Electrique = 0, Fusil = 1, Canon = 2, Grenades = 3;
    static readonly string[] Lutins = { "Lutin_Electrique", "Lutin_Fusil", "Lutin_Canon", "Lutin_Grenades" };
    static readonly Vector2Int[] CasesBois = { new Vector2Int(4, 0) };
    static readonly Vector2Int[] CasesMetal = { new Vector2Int(1, 3), new Vector2Int(0, 0) };

    static Material palette;

    [MenuItem("Monde/Étage 3/Construire la banque de salles de l'étage 3")]
    public static void Menu()
    {
        Construire(false);
        Debug.Log("Étage 3 : banque de salles prête (" + CheminBanque + "). Les prefabs existants n'ont pas été touchés.");
    }

    [MenuItem("Monde/Étage 3/Reconstruire les salles de l'étage 3 (écrase les prefabs)")]
    public static void MenuReconstruire()
    {
        if (!EditorUtility.DisplayDialog("Étage 3", "Refaire les salles de l'étage 3 ? Les retouches à la main seront perdues.", "Reconstruire", "Annuler")) return;
        Construire(true);
        Debug.Log("Étage 3 : salles reconstruites.");
    }

    // Refait seulement les salles demandées (1 à 20) ; pour execute_code : BanqueSallesEtage3Builder.ReconstruireSalles(3, 9).
    public static void ReconstruireSalles(params int[] numeros)
    {
        Preparer();
        var specs = Specs();
        foreach (int n in numeros)
        {
            if (n < 1 || n > specs.Count) { Debug.LogWarning("Étage 3 : pas de salle " + n); continue; }
            CreerSalle(specs[n - 1], n - 1, $"{DossierSalles}/{n:00}_{NomFichier(specs[n - 1].nom)}.prefab");
        }
        AssetDatabase.SaveAssets();
    }

    static void Preparer()
    {
        Dossiers();
        palette = AssetDatabase.LoadAssetAtPath<Material>("Assets/Modeles/Materiaux/Palette.mat");
        Etage3Builder.Creer();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Modeles + "Machines/Tapis_Roulant.prefab") == null) ModelesEtage3Builder.Importer();
    }

    public static BanqueSalles Construire(bool ecraser)
    {
        Preparer();
        var specs = Specs();
        var modeles = new List<ModeleSalle>();
        for (int i = 0; i < specs.Count; i++)
        {
            string chemin = $"{DossierSalles}/{i + 1:00}_{NomFichier(specs[i].nom)}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null || ecraser) prefab = CreerSalle(specs[i], i, chemin);
            modeles.Add(prefab.GetComponent<ModeleSalle>());
        }
        var depart = Special(DossierSalles + "/Speciales/Depart_Etage3.prefab", ecraser, DecorDepart);
        var marchand = Special(DossierSalles + "/Speciales/Annexe_Marchand.prefab", ecraser, Marchand);
        var hangar = Special(DossierSalles + "/Speciales/Salle_Boss_Hangar.prefab", ecraser, Hangar);

        var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(CheminBanque);
        if (banque == null)
        {
            banque = ScriptableObject.CreateInstance<BanqueSalles>();
            AssetDatabase.CreateAsset(banque, CheminBanque);
        }
        var b1 = AssetDatabase.LoadAssetAtPath<BanqueSalles>("Assets/Data/Salles/BanqueSalles_Etage1.asset");
        banque.etage = 3;
        banque.salles = modeles;
        banque.nombreATirer = 10;
        banque.salleMarchand = marchand.GetComponent<ModeleSalle>();
        banque.salleBoss = hangar.GetComponent<ModeleSalle>();
        banque.decorDepart = depart;
        banque.tailleHall = TailleHall;
        banque.trouHall = TrouHall;
        banque.habillage = AssetDatabase.LoadAssetAtPath<HabillageEtage>("Assets/Data/Salles/Habillage_Etage3.asset");
        if (b1 != null)
        {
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

    static GameObject Special(string chemin, bool ecraser, System.Func<string, GameObject> creer)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        return p != null && !ecraser ? p : creer(chemin);
    }

    // ---------- Les 20 salles ----------

    class Spec
    {
        public string nom;
        public ModeleSalle.Forme forme;
        public RectInt[] rects;
        public int[] ennemis = N(0, 0, 0, 0); // électrique, fusil, canon, grenades, placés au hasard
        public bool selonTaille = true;       // ennemis en plus dans les grandes salles
        public System.Action<Ctx> decor;
        public Vector3 coffre = new Vector3(0f, 0f, -2f);
        public float bazar = 1f;
    }

    static RectInt R(int largeur, int profondeur) => new RectInt(-largeur / 2, -profondeur / 2, largeur, profondeur);
    static int[] N(int electrique, int fusil, int canon, int grenades) => new[] { electrique, fusil, canon, grenades };

    static List<Spec> Specs() => new List<Spec>
    {
        // 1. Infirmerie : lits de camp en rangées, le remède violet de la magicienne sur la table (ils doivent en prendre
        // régulièrement).
        new Spec { nom = "Infirmerie", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(16, 14) }, ennemis = N(0, 2, 0, 1), bazar = 0.5f,
            decor = c =>
            {
                foreach (float t in new[] { -6.5f, -5f, -3.5f, 3.5f, 5f, 6.5f }) { c.Mur('N', t, "D:Lit_Camp"); c.Mur('S', t, "D:Lit_Camp"); }
                var table = c.P("D:Table_Longue", 0f, 0.5f, 180f);
                c.Sur(table, "D:Fioles_Remede", 0.6f);
                c.Mur('E', -4.5f, "D:Etagere_Pieces"); c.Mur('E', 4.5f, "D:Bonbonne");
                c.P("V:Vie_Corde_Linge", 0f, -4.6f, 0f, false);   // bandages qui sèchent
            } },

        // 2. Instruction : un instructeur au tableau noir, des bancs, des mannequins d'entraînement (cassables).
        new Spec { nom = "Instruction", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(14, 16) }, ennemis = N(2, 1, 0, 0),
            decor = c =>
            {
                c.P("D:Tableau_Noir", -4f, 6.4f, 180f);
                foreach (float z in new[] { 4.2f, 2.6f }) c.P("D:Banc", -4f, z, 180f);
                foreach (var p in new[] { new Vector2(2.6f, 1.5f), new Vector2(4.6f, 1.5f), new Vector2(2.6f, -1.8f), new Vector2(4.6f, -1.8f) })
                    c.Cassable(c.P("D:Mannequin", p.x, p.y, 200f), CasesBois);
                c.Mur('N', 4.5f, "D:Ardoise", false);
            } },

        // 3. Stand de tir : des cibles blindées coulissent sur leurs rails et arrêtent les balles des deux camps.
        new Spec { nom = "Stand de tir", forme = ModeleSalle.Forme.Fine, rects = new[] { R(6, 24) }, ennemis = N(0, 3, 0, 0), bazar = 0.3f,
            decor = c =>
            {
                int k = 0;
                foreach (float z in new[] { -6f, 0f, 6f })
                {
                    c.P("M:Rail_Cible", 0f, z, 0f, false);
                    var cible = c.P("M:Cible_Rail", 0f, z, 180f, false);
                    cible.AddComponent<CibleSurRail>().Definir(Vector3.right, 1.25f, 1.1f + 0.15f * k, k * 2.1f);
                    var rb = cible.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                    c.Bloquer(-2, Mathf.RoundToInt(z) - 1, 4, 2);
                    k++;
                }
                c.P("M:Sacs_Sable", -1.6f, -9.5f, 0f); c.P("M:Sacs_Sable", 1.6f, 9.5f, 180f);
            } },

        // 4. Banc d'essai du canon : mur criblé ; des couvertures blindées qui se brisent sous les boulets.
        new Spec { nom = "Banc d'essai du canon", forme = ModeleSalle.Forme.Grande, rects = new[] { R(22, 20) }, ennemis = N(2, 0, 1, 0), bazar = 0.4f,
            decor = c =>
            {
                foreach (float t in new[] { -7.5f, -4.5f, 4.5f, 7.5f }) c.Mur('N', t, "S:Mur_Crible", false);
                foreach (var p in new[] { new Vector3(-6f, 2f, 0f), new Vector3(-2f, -3f, 30f), new Vector3(3f, 3f, -20f),
                                          new Vector3(7f, -2f, 90f), new Vector3(-7f, -5f, 60f), new Vector3(5f, -6f, 10f) })
                    c.P("M:Couverture", p.x, p.y, p.z + 180f).AddComponent<CouvertureBlindee>().Definir(Modele("M:Couverture_Cassee"));
                c.P("M:Sacs_Sable", 0f, 5.5f, 180f);
            } },

        // 5. Bobines : des arcs jaillissent entre les bobines à intervalle régulier (grésillement avant) ; on peut les casser.
        new Spec { nom = "Bobines", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 12) }, ennemis = N(2, 0, 0, 0), bazar = 0.4f,
            decor = c =>
            {
                foreach (var p in new[] { new Vector2(-3.2f, 3.2f), new Vector2(3.2f, 3.2f), new Vector2(-3.2f, -3.2f), new Vector2(3.2f, -3.2f) })
                    c.P("L:Bobine", p.x, p.y, 0f).AddComponent<BobineGnome>().Definir(Modele("L:Bobine_Cassee"), 3);
                c.Mecanique("Mecanique (arcs)").AddComponent<BobinesArcs>();
                c.Mur('N', -4f, "D:Pupitre_Controle"); c.Mur('E', -4f, "S:Tuyaux_Mur", false);
            } },

        // 6. Dépôt de munitions (en L) : caisses de grenades, ardoise des stocks.
        new Spec { nom = "Dépôt de munitions", forme = ModeleSalle.Forme.EnL, rects = new[] { new RectInt(-8, -8, 16, 8), new RectInt(-8, 0, 8, 8) },
            ennemis = N(0, 1, 0, 2), coffre = new Vector3(-2f, 0f, -4f),
            decor = c =>
            {
                c.Mur('N', 3f, "D:Caisse_Grenades"); c.Mur('N', 4.2f, "D:Caisse_Grenades"); c.Mur('N', 6.6f, "D:Ardoise", false);
                c.P("D:Caisse_Grenades", -6.6f, 6.6f, 160f); c.P("D:Caisse_Gnome", -5.4f, 6.8f, 180f);
                c.P("D:Caisse_Gnome", -5.4f, 6.8f, 170f, false, 0.63f);
                c.Cassable(c.P("D:Caisse_Grenades", 2.5f, -2.5f, 20f), CasesBois);
            } },

        // 7. Réfectoire : longues tables et bancs, la marmite à vapeur des gnomes.
        new Spec { nom = "Réfectoire", forme = ModeleSalle.Forme.Grande, rects = new[] { R(18, 14) }, ennemis = N(2, 2, 0, 0), bazar = 0.5f,
            decor = c =>
            {
                foreach (float x in new[] { -4.5f, 4.5f })
                    foreach (float z in new[] { 2.2f, -2.2f })
                    {
                        c.P("D:Table_Longue", x, z, 0f);
                        c.P("D:Banc", x, z + 0.85f, 0f, false); c.P("D:Banc", x, z - 0.85f, 0f, false);
                    }
                c.Mur('N', -6f, "D:Marmite_Vapeur"); c.Mur('E', -4.5f, "D:Etagere_Pieces");
                c.P("V:Vie_Repas", 0f, 5.2f, 20f); c.P("V:Vie_Tabouret_Renverse", 0.6f, 0.2f, 40f);
            } },

        // 8. Dortoir : ils dorment sur leurs lits de camp ; le réveil gnome sonne au bout de quelques secondes (ou au
        // premier coup) et tout le monde se lève.
        new Spec { nom = "Dortoir", forme = ModeleSalle.Forme.LargeCouloir, rects = new[] { R(12, 20) }, selonTaille = false, bazar = 0.3f,
            decor = c =>
            {
                foreach (float z in new[] { -8.5f, -6.5f, -4.5f, 4.5f, 6.5f, 8.5f })
                {
                    bool dormeurE = z == -6.5f, dormeurW = z == 6.5f || z == -4.5f;
                    var e = c.Mur('E', z, "D:Lit_Camp");
                    var w = c.Mur('W', z, "D:Lit_Camp");
                    if (dormeurE) { Object.DestroyImmediate(e.GetComponent<Collider>()); c.Ennemi(Canon, 4.25f, z, -90f); }
                    if (dormeurW) { Object.DestroyImmediate(w.GetComponent<Collider>()); c.Ennemi(Grenades, -4.25f, z, 90f); }
                }
                c.P("M:Reveil", 0f, 0f, 200f).AddComponent<ReveilGnome>();
                c.P("V:Vie_Corde_Linge", 0f, 2.6f, 0f, false);
                c.P("V:Vie_Paquetage", -2.2f, 0.4f, 90f, false); c.P("V:Vie_Paquetage", 1.7f, -5.6f, -80f, false);
                c.Mecanique("Mecanique (dortoir)").AddComponent<DortoirLutins>();
            } },

        // 9. Chaîne d'assemblage : deux tapis roulants (sens opposés) entraînent lutins et ennemis.
        new Spec { nom = "Chaîne d'assemblage", forme = ModeleSalle.Forme.Grande, rects = new[] { R(24, 12) }, ennemis = N(1, 2, 0, 1), bazar = 0.3f,
            decor = c =>
            {
                foreach (var (z, v) in new[] { (2.3f, 2.2f), (-2.3f, -2.2f) })
                {
                    for (float x = -9f; x <= 9f; x += 2f) c.P("M:Tapis_Roulant", x, z, 0f, false);
                    c.Mecanique(v > 0f ? "Mecanique (tapis nord)" : "Mecanique (tapis sud)").AddComponent<TapisRoulant>()
                        .Definir(new Vector3(0f, 0f, z), new Vector2(10f, 0.82f), new Vector3(v, 0f, 0f));
                    c.Tapis(z);
                }
                c.Mur('N', -8f, "D:Etabli"); c.Mur('N', 8f, "M:Presse"); c.Mur('N', 6.2f, "D:Automate");
            } },

        // 10. Chaufferie : chaudières ; des jets de vapeur jaillissent du sol (sifflement d'abord) et blessent tout le monde.
        new Spec { nom = "Chaufferie", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(16, 16) }, ennemis = N(2, 0, 1, 0), bazar = 0.4f,
            decor = c =>
            {
                c.Mur('N', -5f, "L:Chaudiere"); c.Mur('N', 5f, "L:Chaudiere");
                c.P("D:Tas_Charbon", -6.6f, 3.4f, 30f);
                foreach (var p in new[] { new Vector2(-4f, -1f), new Vector2(0f, -3f), new Vector2(4f, -1f), new Vector2(-3f, -5.2f), new Vector2(3f, -5.2f), new Vector2(0f, 2f) })
                    c.P("M:Bouche_Vapeur", p.x, p.y, 0f, false);
                c.Mecanique("Mecanique (vapeur)").AddComponent<JetsVapeur>();
            } },

        // 11. Presses : les presses des gnomes, en décor, contre le mur.
        new Spec { nom = "Presses", forme = ModeleSalle.Forme.LargeCouloir, rects = new[] { R(10, 22) }, ennemis = N(1, 2, 0, 0),
            decor = c =>
            {
                foreach (float t in new[] { -8.5f, -6f, 6f, 8.5f }) c.Mur('E', t, "M:Presse");
                c.P("D:Etabli", -1.5f, 4.5f, 160f);
                c.P("D:Lingots", -3.6f, -7f, 20f, false);
            } },

        // 12. Laboratoire : alambics, fioles, bonbonnes.
        new Spec { nom = "Laboratoire", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(14, 12) }, ennemis = N(1, 0, 0, 2),
            decor = c =>
            {
                c.Mur('N', -5f, "M:Alambic"); c.Mur('N', -3.4f, "M:Alambic");
                var table = c.P("D:Table_Longue", 1.8f, 0f, 180f);
                c.Sur(table, "D:Fioles_Remede", -0.5f);
                c.P("M:Alambic", -2.5f, -1.5f, 210f);
                c.Mur('E', -3.5f, "D:Etagere_Pieces"); c.Mur('E', 4f, "D:Bonbonne");
            } },

        // 13. Fonderie : une rigole de métal en fusion, infranchissable, coupe la salle ; trois passerelles la traversent.
        new Spec { nom = "Fonderie", forme = ModeleSalle.Forme.Grande, rects = new[] { R(22, 22) }, ennemis = N(1, 2, 1, 0), coffre = new Vector3(0f, 0f, 1f),
            decor = c =>
            {
                const float zr = -4.5f;
                int i = 0;
                for (float x = -10f; x <= 10f; x += 2f, i++)
                {
                    var r = c.P("M:Rigole", x, zr, 0f, false);
                    if (i % 3 != 1) // une lumière sur trois suffit
                        foreach (var l in r.GetComponentsInChildren<Light>())
                        {
                            var fv = l.GetComponent<FlammeVacillante>();
                            if (fv != null) Object.DestroyImmediate(fv);
                            Object.DestroyImmediate(l);
                        }
                }
                float[] passerelles = { -6f, 0f, 6f };
                foreach (float x in passerelles) c.P("M:Passerelle", x, zr, 0f, false);
                float debut = -11f;
                foreach (float x in new[] { -6f, 0f, 6f, 12.71f })
                {
                    float fin = x - 0.71f;
                    c.Barriere("Bord de la rigole (invisible)", new Rect(debut, zr - 0.7f, fin - debut, 1.4f));
                    debut = x + 0.71f;
                }
                c.Bloquer(-11, -6, 22, 3);
                c.Mur('N', -5f, "D:Creuset"); c.Mur('N', 5f, "D:Creuset");
                c.P("D:Lingots", 7.5f, 7f, 10f, false); c.P("D:Lingots", -8f, -8f, 80f, false);
            } },

        // 14. Voie des wagonnets : de temps en temps, une cloche sonne et un wagonnet traverse la salle à toute vitesse.
        new Spec { nom = "Voie des wagonnets", forme = ModeleSalle.Forme.Fine, rects = new[] { R(8, 26) }, ennemis = N(1, 2, 0, 0), coffre = new Vector3(-1.5f, 0f, -2f),
            decor = c =>
            {
                for (float z = -12f; z <= 12f; z += 2f) c.P("M:Rails_Wagonnet", 2.6f, z, 90f, false);
                c.Bloquer(2, -13, 2, 26);
                c.Mecanique("Mecanique (wagonnet)").AddComponent<VoieWagonnet>()
                    .Definir(new Vector3(2.6f, HautDalles, -13.5f), new Vector3(2.6f, HautDalles, 13.5f), Modele("M:Wagonnet"));
                c.P("D:Tas_Charbon", -2.6f, 10.5f, 0f);
            } },

        // 15. Atelier de réparation : un automate à moitié réparé, établis, pièces.
        new Spec { nom = "Atelier de réparation", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 16) }, ennemis = N(2, 1, 0, 0),
            decor = c =>
            {
                c.P("D:Automate", -1f, 1f, 200f);
                c.Mur('N', -4f, "D:Etabli"); c.Mur('N', 4f, "D:Etabli");
                c.Mur('E', -5f, "D:Etagere_Pieces"); c.Mur('E', 5f, "D:Etagere_Pieces");
                c.P("V:Vie_Outils_Sol", 0.9f, -1.2f, 30f, false);
            } },

        // 16. Bureau des ingénieurs : plans de dirigeables au mur, maquette.
        new Spec { nom = "Bureau des ingénieurs", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 14) }, ennemis = N(0, 2, 0, 1),
            decor = c =>
            {
                c.Mur('N', -4f, "S:Plans_Mur", false); c.Mur('N', 4f, "S:Plans_Mur", false);
                c.P("D:Maquette_Dirigeable", 0.5f, 0.5f, 200f);
                c.P("D:Table_Longue", -3f, -2f, 180f);
                c.Mur('E', -4f, "D:Ardoise", false); c.Mur('E', 4f, "D:Etagere_Pieces");
                c.P("V:Vie_Papiers", 2.6f, -1.6f, 0f, false);
            } },

        // 17. Engrenages : le long du mur du fond, une machine à vapeur entraîne l'arbre de transmission, qui fait tourner
        // les deux engrenages géants à demi enfouis (ils actionnent les ateliers sous le sol) ; charbon devant le foyer.
        new Spec { nom = "Engrenages", forme = ModeleSalle.Forme.Grande, rects = new[] { R(20, 20) }, ennemis = N(0, 2, 0, 1),
            decor = c =>
            {
                c.Mur('N', -7.5f, "L:Machine_Vapeur");
                c.Mur('N', -4.5f, "S:Arbre_Transmission");
                c.Mur('N', -1f, "S:Engrenage_Geant");
                c.Mur('N', 2.5f, "S:Arbre_Transmission");
                c.Mur('N', 6f, "S:Engrenage_Geant");
                c.Mur('E', 5f, "D:Caisse_Gnome"); c.Mur('E', 3.9f, "D:Baril"); c.Mur('E', -2f, "D:Bonbonne");
                c.P("D:Pupitre_Controle", -6f, -6f, 225f);
            } },

        // 18. Salle de contrôle : pupitres à cadrans et leviers, tuyaux.
        new Spec { nom = "Salle de contrôle", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(16, 12) }, ennemis = N(2, 1, 0, 0),
            decor = c =>
            {
                foreach (float t in new[] { -6f, -3.9f, 3.9f, 6f }) c.Mur('N', t, "D:Pupitre_Controle");
                c.Mur('E', -4.3f, "S:Tuyaux_Mur", false);
                c.P("D:Pupitre_Controle", 0f, -1f, 180f);
            } },

        // 19. Entrepôt de pièces : rayonnages en allées, caisses.
        new Spec { nom = "Entrepôt de pièces", forme = ModeleSalle.Forme.Grande, rects = new[] { R(18, 18) }, ennemis = N(0, 1, 1, 2), bazar = 0.6f,
            decor = c =>
            {
                foreach (float z in new[] { 3f, -3f })
                    foreach (float x in new[] { -6f, -4f, 4f, 6f }) c.P("D:Etagere_Pieces", x, z, 180f);
                c.P("D:Caisse_Gnome", -1.2f, 6.2f, 10f); c.P("D:Caisse_Gnome", -1.2f, 6.2f, 25f, false, 0.63f);
                c.Cassable(c.P("D:Caisse_Gnome", 1f, -6.5f, -15f), CasesBois);
            } },

        // 20. Coin du village : petit autel aux étoiles, bougies, souvenirs du village.
        new Spec { nom = "Coin du village", forme = ModeleSalle.Forme.Petite, rects = new[] { R(10, 12) }, ennemis = N(0, 2, 0, 0), bazar = 0.4f,
            decor = c =>
            {
                c.Mur('N', -3.3f, "D:Autel_Etoiles");
                c.P("D:Banc", -3.3f, 3.6f, 0f);
                c.P("D:Panier_Village", 3.6f, 4.6f, 200f, false);
                c.P("D:Panier_Village", -4f, -0.5f, 120f, false);
                c.P("V:Vie_Feu_Camp", 1.4f, 0.6f, 0f); c.P("V:Vie_Paquetage", 3.3f, -3.4f, 200f, false);
            } },
    };

    // ---------- Fabrication d'une salle ----------

    class Ctx
    {
        public Transform racine, decor, ennemis;
        public RectInt[] rects;
        public RectInt principale;
        public System.Random hasard;
        public readonly List<RectInt> bloquees = new List<RectInt>();
        public readonly List<Vector2> occupees = new List<Vector2>();
        public readonly List<Rect> solides = new List<Rect>();
        public readonly List<Rect> reserves = new List<Rect>();
        // Quarts de tour permis (bits) : un grand décor adossé (plus haut que 1,3 m) doit rester contre un mur haut,
        // sinon on n'en verrait que le dos par-dessus le mur bas (retour de Roman du 17/12).
        public int rotations = 0b1111;

        static bool Chevauche(Rect a, List<Rect> l, float marge)
        {
            var r = new Rect(a.x + marge, a.y + marge, a.width - 2f * marge, a.height - 2f * marge);
            foreach (var o in l) if (r.Overlaps(o)) return true;
            return false;
        }

        Rect Emprise(GameObject go)
        {
            var b = BornesLocales(go);
            var c = go.transform.localRotation * b.center + go.transform.localPosition;
            var s = Abs(go.transform.localRotation * b.size);
            return new Rect(c.x - s.x * 0.5f, c.z - s.z * 0.5f, s.x, s.z);
        }

        // Prefab de l'étage 3 (S: structure, L: lumières, M: machines, D: décor, V: objets de vie).
        public GameObject P(string cle, float x, float z, float yaw, bool bloque = true, float y = 0f, bool verifier = false)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Modele(cle), decor);
            go.transform.localPosition = new Vector3(x, y + HautDalles, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var e = Emprise(go);
            if (verifier && (Chevauche(e, solides, 0.06f) || Chevauche(e, reserves, 0f))) { Object.DestroyImmediate(go); return null; }
            if (y < 0.3f) solides.Add(e);
            if (bloque && y < 0.3f) BloquerBornes(go);
            return go;
        }

        // Posé sur le dessus d'un support (table) ; dx le long du support.
        public GameObject Sur(GameObject support, string cle, float dx)
        {
            if (support == null) return null;
            var b = BornesLocales(support);
            var p = support.transform.localPosition + support.transform.localRotation * new Vector3(b.center.x + dx, 0f, b.center.z);
            float dessus = support.transform.localPosition.y + b.max.y - HautDalles;
            var go = P(cle, p.x, p.z, support.transform.localEulerAngles.y, false, dessus);
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.isTrigger = true;
            return go;
        }

        // Contre un mur de la pièce principale (N +z, S -z, E +x, W -x), t le long du mur ; le dos du modèle (ses z
        // négatifs, tourné de « tour » en plus) touche la face du mur.
        public GameObject Mur(char cote, float t, string cle, bool bloque = true, float tour = 0f, bool verifier = false)
        {
            var b = BornesModele(cle);
            var dos = Quaternion.Euler(0f, tour, 0f);
            float profondeur = 0f;
            for (int i = 0; i < 8; i++)
            {
                var q = dos * new Vector3(i % 2 == 0 ? b.min.x : b.max.x, 0f, i / 4 == 0 ? b.min.z : b.max.z);
                profondeur = Mathf.Max(profondeur, -q.z);
            }
            var p = SurMur(cote, Coord(cote, principale), t, FaceMur + profondeur + 0.02f);
            var go = P(cle, p.x, p.z, p.y + tour, bloque, 0f, verifier);
            if (go == null) return null;
            // Plaqués au mur (horloge, affiche, plans…) : le générateur les cache sur un mur côté caméra.
            // Grands décors adossés : la salle ne tourne que de façon à garder leur mur haut.
            if (System.Array.IndexOf(Plaques, cle.Substring(2)) >= 0) go.name = "[mural] " + go.name;
            else if (b.size.y > 1.3f) rotations &= MurHaut(cote);
            return go;
        }

        static readonly string[] Plaques = { "Vie_Horloge_Murale", "Vie_Outils_Mur", "Vie_Etagere_Murale", "Vie_Affiche", "Plans_Mur",
            "Ardoise", "Tuyaux_Mur", "Ampoule_Murale", "Mur_Crible" };

        // Quarts de tour k (Euler(0, 90k, 0)) qui gardent ce mur du côté opposé à la caméra (+x ou +z).
        static int MurHaut(char cote)
        {
            switch (cote)
            {
                case 'N': return 0b0011;   // +z : reste +z (0) ou passe en +x (90°)
                case 'E': return 0b1001;   // +x : reste +x (0) ou passe en +z (270°)
                case 'W': return 0b0110;   // -x : passe en +z (90°) ou en +x (180°)
                default: return 0b1100;    // -z : passe en +x (180°) ou en +z (270°)
            }
        }

        public void Ennemi(int type, float x, float z, float yaw)
        {
            Placer(PrefabLutin(type), ennemis, new Vector3(x, 0f, z), yaw);
            solides.Add(new Rect(x - 0.6f, z - 0.6f, 1.2f, 1.2f));
            occupees.Add(new Vector2(x, z));
        }

        // Décor qui casse d'un coup (éclate en morceaux aux couleurs de l'objet).
        public void Cassable(GameObject go, Vector2Int[] cases)
        {
            if (go == null) return;
            var dc = go.AddComponent<DecorCassable>();
            dc.Definir(null, null, Vector3.zero, cases, palette);
            var b = BornesLocales(go);
            if (b.size.y < 1.05f && Mathf.Max(b.size.x, b.size.z) < 1.15f) dc.CasserAuPassage(Mathf.Max(b.size.x, b.size.z) * 0.5f + 0.45f);
        }

        // Enfant de la salle qui porte une mécanique (hors du décor regroupé).
        public GameObject Mecanique(string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(racine, false);
            return go;
        }

        // Bord invisible et bas (rigole) : on ne passe pas, mais les balles et les boulets passent au-dessus.
        public void Barriere(string nom, Rect r)
        {
            var bord = new GameObject(nom).AddComponent<BoxCollider>();
            bord.transform.SetParent(racine, false);
            bord.transform.localPosition = new Vector3(r.center.x, 0.3f, r.center.y);
            bord.size = new Vector3(r.width, 0.6f, r.height);
            solides.Add(r);
        }

        // Le tapis : rien n'est posé dessus au hasard.
        public void Tapis(float z) => solides.Add(new Rect(-10f, z - 0.9f, 20f, 1.8f));

        public void Bloquer(int x, int z, int w, int h) { bloquees.Add(new RectInt(x, z, w, h)); solides.Add(new Rect(x, z, w, h)); }

        void BloquerBornes(GameObject go)
        {
            var e = Emprise(go);
            int x0 = Mathf.FloorToInt(e.xMin + 0.15f), x1 = Mathf.CeilToInt(e.xMax - 0.15f);
            int z0 = Mathf.FloorToInt(e.yMin + 0.15f), z1 = Mathf.CeilToInt(e.yMax - 0.15f);
            bloquees.Add(new RectInt(x0, z0, Mathf.Max(1, x1 - x0), Mathf.Max(1, z1 - z0)));
            occupees.Add(e.center);
        }

        // ---------- Remplissage : le décor lourd contre les murs et dans les coins, peu de choses au milieu ----------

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

        bool Libre(float x, float z, float marge)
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

        // Contre les murs hauts (N, E) : le gros du décor ; contre les murs bas (S, W, coupés à 1 m) : des choses basses.
        static readonly string[] MursHauts =
        {
            "D:Etagere_Pieces", "D:Etagere_Pieces", "D:Bonbonne", "D:Bonbonne", "D:Baril", "D:Caisse_Gnome", "D:Etabli",
            "S:Tuyaux_Mur", "D:Caisse_Gnome", "D:Baril",
        };
        static readonly string[] MursBas = { "D:Caisse_Gnome", "D:Baril", "D:Caisse_Gnome", "D:Banc", "D:Tas_Charbon", "D:Baril", "D:Lingots" };
        static readonly string[] Bazar = { "D:Caisse_Gnome", "D:Baril", "D:Baril", "D:Caisse_Gnome", "D:Lingots" };

        public void Habiter(float bazar, Vector3 coffre)
        {
            ReserverPortes();
            reserves.Add(new Rect(coffre.x - 1f, coffre.z - 1f, 2f, 2f));
            Lampadaires();
            Muraux();
            foreach (var r in rects)
                foreach (char cote in new[] { 'N', 'E', 'S', 'W' })
                    RemplirMur(r, cote);
            Coins();
            Vie();
            Sol(bazar);
        }

        // Décor accroché aux murs hauts (N, E) : horloge à balancier, panneau à outils, étagère murale, affiches de la
        // magicienne ; le sol devant reste dégagé (pour qu'on les voie).
        static readonly string[] Accroches = { "V:Vie_Horloge_Murale", "V:Vie_Outils_Mur", "V:Vie_Etagere_Murale", "V:Vie_Affiche", "V:Vie_Affiche" };

        void Muraux()
        {
            var restants = new List<string>(Accroches);
            var r = principale;
            foreach (char cote in new[] { 'N', 'E' })
            {
                bool horizontal = cote == 'N';
                float a = horizontal ? r.xMin : r.yMin, b = horizontal ? r.xMax : r.yMax, milieu = (a + b) * 0.5f;
                int n = Mathf.Clamp(Mathf.RoundToInt((b - a) / 7f), 1, 2);
                for (int k = 0, essais = 0; k < n && essais < 12 && restants.Count > 0; essais++)
                {
                    string cle = restants[hasard.Next(restants.Count)];
                    float demi = BornesModele(cle).size.x * 0.5f + 0.2f;
                    float t = Hasard(a + 0.8f + demi, b - 0.8f - demi);
                    if (t + demi > milieu - DemiPorte && t - demi < milieu + DemiPorte) continue;
                    var go = Mur(cote, t, cle, false, 0f, true);
                    if (go == null) continue;
                    var e = Emprise(go);
                    reserves.Add(horizontal ? new Rect(e.xMin - 0.1f, e.yMin - 0.7f, e.width + 0.2f, e.height + 0.7f)
                                            : new Rect(e.xMin - 0.7f, e.yMin - 0.1f, e.width + 0.7f, e.height + 0.2f));
                    restants.Remove(cle);
                    k++;
                }
            }
        }

        // Traces de vie au sol : outils et plans tombés dans la fuite des gnomes, tabourets, seau, bougies des lutins.
        static readonly string[] Traces = { "V:Vie_Outils_Sol", "V:Vie_Papiers", "V:Vie_Tabouret", "V:Vie_Tabouret_Renverse", "V:Vie_Seau_Balai", "V:Vie_Outils_Sol", "V:Vie_Papiers" };

        void Vie()
        {
            float aire = 0f;
            foreach (var r in rects) aire += r.width * r.height;
            int n = Mathf.Clamp(Mathf.RoundToInt(aire * 0.014f), 2, 6);
            bool bougies = hasard.NextDouble() < 0.5;
            for (int k = 0, essais = 0; k < n && essais < 200; essais++)
            {
                var r = rects[hasard.Next(rects.Length)];
                float x = Hasard(r.xMin + 1.2f, r.xMax - 1.2f), z = Hasard(r.yMin + 1.2f, r.yMax - 1.2f);
                if (!DansLaSalle(x, z, 1.0f) || !Libre(x, z, 0.4f) || !LoinDe(x, z, 1.3f)) continue;
                string cle = bougies && k == 0 ? "V:Vie_Bougies" : Tirer(Traces);
                bool plat = cle == "V:Vie_Outils_Sol" || cle == "V:Vie_Papiers" || cle == "V:Vie_Bougies";
                if (P(cle, x, z, Hasard(0f, 360f), !plat, 0f, true) == null) continue;
                occupees.Add(new Vector2(x, z));
                k++;
            }
        }

        void RemplirMur(RectInt r, char cote)
        {
            float coord = Coord(cote, r);
            bool horizontal = cote == 'N' || cote == 'S';
            float a = horizontal ? r.xMin : r.yMin, b = horizontal ? r.xMax : r.yMax;
            var dehors = SurMur(cote, coord, (a + b) * 0.5f, -0.5f);
            if (DansLaSalle(dehors.x, dehors.z, 0f)) return; // mur intérieur d'une salle en L
            bool haut = cote == 'N' || cote == 'E';
            float milieu = (a + b) * 0.5f;
            float t = a + Hasard(0.6f, 1.4f);
            for (int essais = 0; t < b - 0.5f && essais < 40; essais++)
            {
                string cle = Tirer(haut ? MursHauts : MursBas);
                var bm = BornesModele(cle);
                float largeur = bm.size.x;
                float debut = t, fin = t + largeur;
                if (fin > b - 0.4f) { t += 0.4f; continue; }
                if (fin > milieu - DemiPorte && debut < milieu + DemiPorte) { t = milieu + DemiPorte + 0.1f; continue; }
                float c = (debut + fin) * 0.5f;
                float d = FaceMur - bm.min.z + 0.02f;
                var p = SurMur(cote, coord, c, d);
                bool mural = cle.StartsWith("S:");
                if (!Libre(p.x, p.z, 0.05f)) { t += 0.6f; continue; }
                var go = P(cle, p.x, p.z, p.y, !mural && cle != "D:Lingots", 0f, true);
                if (go != null && (cle == "D:Caisse_Gnome" || cle == "D:Baril")) Cassable(go, cle == "D:Baril" ? CasesMetal : CasesBois);
                // Des caisses empilées contre les murs du fond.
                if (go != null && haut && cle == "D:Caisse_Gnome" && hasard.NextDouble() < 0.5)
                    P("D:Caisse_Gnome", p.x, p.z, p.y + Hasard(-15f, 15f), false, 0.63f);
                t = fin + Hasard(0.2f, 0.9f);
            }
        }

        // Lampadaires dans les coins du fond si la salle manque de lumière (les lampes à gaz murales viennent en plus).
        void Lampadaires()
        {
            int lumieres = decor.GetComponentsInChildren<Light>(true).Length;
            var r = principale;
            foreach (var coin in new[] { new Vector2(r.xMax - 0.7f, r.yMax - 0.7f), new Vector2(r.xMin + 0.7f, r.yMax - 0.7f), new Vector2(r.xMax - 0.7f, r.yMin + 0.7f) })
            {
                if (lumieres >= 2) break;
                if (!Libre(coin.x, coin.y, 0.1f)) continue;
                if (P("L:Lampadaire", coin.x, coin.y, 0f, true, 0f, true) != null) lumieres++;
            }
        }

        // Coins encore vides : bonbonnes, barils, tas de charbon (côté caméra, des choses basses).
        void Coins()
        {
            foreach (var r in rects)
                foreach (var (x, z, haut) in new[] { (r.xMin + 0.9f, r.yMax - 0.9f, true), (r.xMax - 0.9f, r.yMax - 0.9f, true), (r.xMax - 0.9f, r.yMin + 0.9f, true), (r.xMin + 0.9f, r.yMin + 0.9f, false) })
                {
                    if (!DansLaSalle(x, z, 0.3f) || !Libre(x, z, 0.3f)) continue;
                    string cle = haut ? Tirer(new[] { "D:Bonbonne", "D:Baril", "D:Caisse_Gnome" }) : Tirer(new[] { "D:Baril", "D:Caisse_Gnome", "D:Tas_Charbon" });
                    var go = P(cle, x, z, Hasard(0f, 360f), true, 0f, true);
                    if (go != null && cle != "D:Tas_Charbon" && cle != "D:Bonbonne") Cassable(go, cle == "D:Baril" ? CasesMetal : CasesBois);
                }
        }

        // Peu de bazar au milieu (ateliers rangés, peu de poussière) : quelques caisses et barils qui cassent.
        void Sol(float densite)
        {
            float aire = 0f;
            foreach (var r in rects) aire += r.width * r.height;
            int n = Mathf.RoundToInt(aire * 0.02f * densite);
            for (int k = 0, essais = 0; k < n && essais < 300; essais++)
            {
                var r = rects[hasard.Next(rects.Length)];
                float x = Hasard(r.xMin + 1.5f, r.xMax - 1.5f), z = Hasard(r.yMin + 1.5f, r.yMax - 1.5f);
                if (!DansLaSalle(x, z, 1.4f) || !Libre(x, z, 0.5f) || !LoinDe(x, z, 1.6f)) continue;
                string cle = Tirer(Bazar);
                var go = P(cle, x, z, Hasard(0f, 360f), cle != "D:Lingots", 0f, true);
                if (go == null) continue;
                if (cle != "D:Lingots") Cassable(go, cle == "D:Baril" ? CasesMetal : CasesBois);
                k++;
            }
        }
    }

    static GameObject CreerSalle(Spec s, int index, string chemin)
    {
        var racine = new GameObject(s.nom);
        foreach (var r in s.rects) CubeSol(racine.transform, new Vector3(r.center.x, -0.1f, r.center.y), new Vector3(r.width, 0.2f, r.height));
        var c = new Ctx { racine = racine.transform, rects = s.rects, principale = s.rects[0], hasard = new System.Random(4000 + index) };
        c.decor = new GameObject("Decor").transform;
        c.decor.SetParent(racine.transform, false);
        c.ennemis = new GameObject("Ennemis").transform;
        c.ennemis.SetParent(racine.transform, false);
        s.decor(c);

        // Ennemis au hasard (plus nombreux dans les grandes salles), puis le remplissage autour d'eux.
        var nombres = (int[])s.ennemis.Clone();
        float aire = 0f;
        foreach (var r in s.rects) aire += r.width * r.height;
        if (s.selonTaille) for (int k = 0, plus = aire >= 420f ? 2 : aire >= 300f ? 1 : 0; k < plus; k++) nombres[(index + k) % 2 == 0 ? Fusil : Electrique]++;
        var hasard = new System.Random(5000 + index);
        var places = new List<Vector2>(c.occupees);
        for (int t = 0; t < nombres.Length; t++)
            for (int k = 0; k < nombres[t]; k++)
            {
                var p = PlaceLibre(s.rects, c.bloquees, places, hasard, s.nom);
                places.Add(p);
                c.occupees.Add(p);
                c.solides.Add(new Rect(p.x - 0.6f, p.y - 0.6f, 1.2f, 1.2f));
                Placer(PrefabLutin(t), c.ennemis, new Vector3(p.x, 0f, p.y), Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg);
            }
        c.Habiter(s.bazar, s.coffre);

        racine.AddComponent<Salle>();
        var ms = racine.AddComponent<ModeleSalle>();
        ms.Definir(s.nom, s.forme, s.rects, c.bloquees.ToArray(), s.coffre, false);
        ms.PermettreRotations(c.rotations == 0b1111 ? 0 : c.rotations == 0 ? 0b0001 : c.rotations);
        if (c.rotations == 0) Debug.LogWarning("Étage 3 : " + s.nom + " a de grands décors sur des murs opposés, salle fixée (rotation 0).");
        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    // ---------- Arrivée : l'ancienne cage d'escalier effondrée, le rayonnage pivotant de l'escalier secret ----------
    // Refaite après le retour de Roman du 17/12. Repère du décor de départ : sortie au milieu du mur +z (toujours un
    // mur haut), le hall (carré de 14 m) couvre x [-7 ; 7], z [-7 ; 7] ; les murs ±x sont hauts ou bas selon le cap,
    // le mur -z est toujours bas (côté caméra).
    //   - Au fond, dans l'axe : le trou de l'ancien escalier à vis (vers l'étage 2), barré par les lutins ; ils
    //     apparaissent 1,5 m devant, face à la sortie.
    //   - Mur de la sortie, à gauche : le rayonnage pivotant de l'escalier secret, resté ouvert, une lueur chaude
    //     monte du passage (c'est par là que les lutins sont arrivés) ; à droite, l'établi des gnomes et leurs outils.
    //   - Côté +x : le bivouac des lutins (feu de camp, paquetages) ; côté -x : leurs munitions derrière des sacs de sable.
    //   Contre les murs ±x (bas selon le cap) : rien de plus haut qu'un mètre adossé, on en verrait le dos.
    // Allée libre de 3 m entre le point d'arrivée et la porte.
    const int TailleHall = 14;
    static readonly Rect TrouHall = new Rect(-1.5f, -6f, 3f, 3f);

    public static void ReconstruireDepart()
    {
        Preparer();
        var depart = DecorDepart(DossierSalles + "/Speciales/Depart_Etage3.prefab");
        var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(CheminBanque);
        if (banque != null)
        {
            banque.decorDepart = depart; banque.tailleHall = TailleHall; banque.trouHall = TrouHall;
            EditorUtility.SetDirty(banque);
        }
        AssetDatabase.SaveAssets();
    }

    static GameObject DecorDepart(string chemin)
    {
        var racine = new GameObject("Depart_Etage3");
        var c = new Ctx { racine = racine.transform, decor = racine.transform, rects = new[] { new RectInt(-7, -7, 14, 14) }, hasard = new System.Random(3999) };
        c.principale = c.rects[0];
        c.ennemis = racine.transform;
        var noir = Materiau(new Color(0.02f, 0.02f, 0.025f));

        // Le trou de l'escalier à vis effondré : le modèle borde le trou (pavés cassés, fût brisé, marches qui plongent,
        // balustrade arrachée, barrage des lutins tourné vers le point d'arrivée) ; puits noir dessous, bord invisible.
        var tc = TrouHall.center;
        c.P("S:Escalier_Effondre", tc.x, tc.y, 180f, false, -0.01f);
        Bloc("Fond du trou", racine.transform, new Vector3(tc.x, -1.9f, tc.y), new Vector3(TrouHall.width, 0.1f, TrouHall.height), noir);
        foreach (var (p, s) in new[] { (new Vector3(tc.x, -0.95f, TrouHall.yMin + 0.05f), new Vector3(TrouHall.width, 1.9f, 0.1f)),
                                       (new Vector3(tc.x, -0.95f, TrouHall.yMax - 0.05f), new Vector3(TrouHall.width, 1.9f, 0.1f)),
                                       (new Vector3(TrouHall.xMin + 0.05f, -0.95f, tc.y), new Vector3(0.1f, 1.9f, TrouHall.height)),
                                       (new Vector3(TrouHall.xMax - 0.05f, -0.95f, tc.y), new Vector3(0.1f, 1.9f, TrouHall.height)) })
            Bloc("Paroi du trou", racine.transform, p, s, noir);
        var bord = new GameObject("Bord du trou (invisible)").AddComponent<BoxCollider>();
        bord.transform.SetParent(racine.transform, false);
        bord.transform.localPosition = new Vector3(tc.x, 1f, tc.y);
        bord.size = new Vector3(TrouHall.width + 0.4f, 2f, TrouHall.height + 0.4f);
        c.P("S:Gravats", -2.6f, -5.4f, 40f, false); c.P("S:Gravats", 2.5f, -3.6f, 200f, false); c.P("S:Gravats", -2.4f, -2.9f, 120f, false);

        // Le rayonnage pivotant de l'escalier secret, resté ouvert : une lueur chaude monte du passage.
        var ray = c.Mur('N', -4.4f, "S:Rayonnage_Pivotant", false);
        foreach (var t in ray.GetComponentsInChildren<Transform>()) if (t.name == "Battant") t.localRotation = Quaternion.Euler(0f, -55f, 0f);
        c.Mur('N', -4.4f, "S:Passage_Secret", false);
        var lueur = new GameObject("Lueur de l'escalier secret").AddComponent<Light>();
        lueur.transform.SetParent(racine.transform, false);
        lueur.transform.localPosition = new Vector3(-4.4f, 1.1f, 6.0f);
        lueur.type = LightType.Point; lueur.color = new Color(1f, 0.66f, 0.36f); lueur.intensity = 1.6f; lueur.range = 4.5f;
        lueur.shadows = LightShadows.None;
        c.P("V:Vie_Bougies", -2.5f, 5.7f, 30f, false);
        c.P("V:Vie_Paquetage", -6.0f, 5.6f, 100f, false);

        // L'établi des gnomes et leurs outils, à droite de la sortie.
        c.Mur('N', 4.4f, "D:Etabli");
        c.Mur('N', 4.4f, "V:Vie_Outils_Mur", false);
        c.Mur('N', 2.7f, "V:Vie_Horloge_Murale", false);
        c.P("V:Vie_Outils_Sol", 3.2f, 4.6f, 20f, false);

        // Le bivouac des lutins (côté +x) : feu de camp, paquetages, tabouret ; réserves contre le mur.
        c.P("V:Vie_Feu_Camp", 3.9f, -1.2f, 0f);
        c.P("V:Vie_Paquetage", 5.6f, -0.3f, 250f, false); c.P("V:Vie_Paquetage", 5.0f, -2.9f, 200f, false);
        c.P("V:Vie_Tabouret", 2.6f, -2.4f, 15f); c.P("V:Vie_Repas", 4.6f, 0.9f, 40f, false);
        c.Mur('E', 3.0f, "D:Bonbonne"); c.Mur('E', 2.1f, "D:Bonbonne");
        c.Mur('E', -5.4f, "D:Caisse_Gnome"); c.P("D:Caisse_Gnome", 6.0f, -5.4f, 10f, false, 0.63f);
        c.P("D:Baril", 6.0f, -3.9f, 0f);

        // Côté -x : les munitions des lutins derrière une ligne de sacs de sable tournée vers la sortie, un lampadaire.
        c.P("M:Sacs_Sable", -4.2f, 2.4f, 0f);
        c.P("D:Caisse_Grenades", -5.5f, 0.6f, 80f); c.P("D:Caisse_Gnome", -5.7f, -1.1f, 95f);
        c.Mur('W', -4.6f, "D:Caisse_Gnome"); c.P("D:Caisse_Gnome", -5.6f, -5.9f, 200f);
        c.P("V:Vie_Papiers", -3.0f, -0.6f, 0f, false); c.P("V:Vie_Tabouret_Renverse", -2.8f, 0.9f, 40f, false);
        c.P("L:Lampadaire", -5.9f, 3.6f, 0f); c.P("L:Lampadaire", 6.0f, 4.3f, 0f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    // ---------- Annexe du marchand : une cabane à outils (8 x 8 m) ----------

    static GameObject Marchand(string chemin)
    {
        var racine = new GameObject("Salle du marchand");
        var rects = new[] { R(8, 8) };
        CubeSol(racine.transform, new Vector3(0f, -0.1f, 0f), new Vector3(8f, 0.2f, 8f));
        SalleTestBuilder.PoserMarchand(racine.transform);
        var c = new Ctx { racine = racine.transform, rects = rects, principale = rects[0], hasard = new System.Random(77) };
        c.decor = new GameObject("Decor").transform;
        c.decor.SetParent(racine.transform, false);
        c.Mur('E', -1.4f, "D:Etabli");
        c.Mur('W', -1.6f, "D:Caisse_Gnome"); c.Mur('W', -2.7f, "D:Baril");
        c.P("D:Bonbonne", 3.3f, -3.3f, 200f);
        c.P("D:Lingots", -2.6f, -2.8f, 30f, false);
        var salle = racine.AddComponent<Salle>();
        Etage2Builder.Champ(salle, "compteDansLeScore", false);
        var bloquees = new List<RectInt> { new RectInt(1, 1, 3, 3), new RectInt(-4, 2, 3, 2) };
        bloquees.AddRange(c.bloquees);
        racine.AddComponent<ModeleSalle>().Definir("Annexe du marchand", ModeleSalle.Forme.Speciale, rects, bloquees.ToArray(), Vector3.zero, true);
        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    // ---------- Salle du boss : le hangar à dirigeables, vide (26 x 26 m) ----------
    // Faite sur la salle du boss de base (escalier de sortie, barrière, étoile) : pas de boss, la salle se termine dès
    // l'entrée ; l'étoile se prend au mur du fond, l'escalier mène à l'étage 4. Les grandes portes du hangar sont
    // ouvertes sur le ciel (mur de droite), des cordages pendent là où était amarré le dirigeable.
    const string SalleOrigine = "Assets/Prefabs/Salles/Etage1/Speciales/Salle_Boss.prefab";
    const int Hangar_ = 26;

    static GameObject Hangar(string chemin)
    {
        var racine = PrefabUtility.LoadPrefabContents(SalleOrigine);
        try
        {
            racine.name = "Salle du boss (hangar des dirigeables)";
            var sol = racine.transform.Find("Sol");
            if (sol != null) { sol.localScale = new Vector3(Hangar_, 0.2f, Hangar_); sol.GetComponent<Renderer>().sharedMaterial = Materiau(new Color(0.42f, 0.4f, 0.37f)); }
            var dalles = racine.transform.Find("Dalles");
            if (dalles != null) Object.DestroyImmediate(dalles.gameObject); // l'habillage de l'étage 3 dalle le sol
            var ennemis = racine.transform.Find("Ennemis");
            for (int i = ennemis.childCount - 1; i >= 0; i--) Object.DestroyImmediate(ennemis.GetChild(i).gameObject);
            // Escalier de sortie dans le coin du fond à droite, étoile au milieu du mur du fond.
            var decale = new Vector3(Hangar_ / 2f - 6.5f, 0f, Hangar_ / 2f - 6.5f);
            foreach (Transform t in racine.transform)
                if (t.name.StartsWith("Plateforme") || t.name == "Marche" || t.name.StartsWith("Rampe") || t.name == "Rambarde" || t.name.StartsWith("Barriere") || t.name.StartsWith("Sortie"))
                    t.localPosition += decale;
            var etoile = racine.transform.Find("Etoile");
            if (etoile != null) etoile.localPosition = new Vector3(0f, 1.8f, Hangar_ / 2f - 0.35f);

            var rects = new[] { R(Hangar_, Hangar_) };
            var c = new Ctx { racine = racine.transform, rects = rects, principale = rects[0], hasard = new System.Random(26) };
            c.decor = new GameObject("Hangar").transform;
            c.decor.SetParent(racine.transform, false);
            c.Bloquer(7, 9, 6, 4); // escalier de sortie
            c.Mur('E', -1f, "S:Porte_Hangar");
            foreach (var p in new[] { new Vector2(-6f, 3f), new Vector2(-1.5f, 5f), new Vector2(3f, 1.5f), new Vector2(-3f, -2.5f) })
                c.P("D:Cordages", p.x, p.y, p.x * 37f, false);
            c.P("D:Ancre", 2.5f, -4f, 120f, false);
            foreach (float t in new[] { -9f, -6.5f, 6.5f, 9f }) c.Mur('W', t, t < 0f ? "D:Caisse_Gnome" : "D:Baril");
            foreach (float t in new[] { -9.5f, -8.5f, -7.5f }) c.Mur('N', t, "D:Bonbonne");
            c.Mur('N', -5f, "D:Etagere_Pieces");
            c.Mur('S', 8f, "D:Tas_Charbon"); c.Mur('S', -8f, "D:Caisse_Gnome");
            foreach (var p in new[] { new Vector2(-12.2f, 12.2f), new Vector2(-12.2f, -12.2f), new Vector2(7.5f, -12.2f), new Vector2(-6f, 9f) })
                c.P("L:Lampadaire", p.x, p.y, 0f);

            var modele = racine.GetComponent<ModeleSalle>();
            modele.Definir("Hangar des dirigeables", ModeleSalle.Forme.Speciale, rects, c.bloquees.ToArray(), Vector3.zero, true);
            modele.PermettreRotations(0);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(chemin));
            return PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        }
        finally { PrefabUtility.UnloadPrefabContents(racine); }
    }

    // ---------- Outils ----------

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

    static GameObject Modele(string cle)
    {
        string dossier = cle[0] == 'S' ? "Structure" : cle[0] == 'L' ? "Lumieres" : cle[0] == 'M' ? "Machines" : cle[0] == 'V' ? "Vie" : "Decor";
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Modeles + dossier + "/" + cle.Substring(2) + ".prefab");
        if (p == null) Debug.LogError("Étage 3 : prefab introuvable " + cle);
        return p;
    }

    static readonly Dictionary<string, Bounds> bornes = new Dictionary<string, Bounds>();

    static Bounds BornesModele(string cle)
    {
        if (bornes.TryGetValue(cle, out var b)) return b;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Modele(cle));
        b = BornesLocales(go);
        Object.DestroyImmediate(go);
        bornes[cle] = b;
        return b;
    }

    static Bounds BornesLocales(GameObject go)
    {
        var inv = go.transform.worldToLocalMatrix;
        bool premier = true;
        var b = new Bounds(Vector3.up * 0.5f, Vector3.one);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is LineRenderer) continue;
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

    static GameObject PrefabLutin(int type) => AssetDatabase.LoadAssetAtPath<GameObject>(Etage3Builder.Dossier + "/" + Lutins[type] + ".prefab");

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
        Debug.LogWarning($"Étage 3 : pas de place libre pour un ennemi ({nom}), il est posé au mieux.");
        return meilleure;
    }

    static void Placer(GameObject prefab, Transform parent, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    static void CubeSol(Transform parent, Vector3 pos, Vector3 taille)
    {
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sol.name = "Sol";
        sol.transform.SetParent(parent, false);
        sol.transform.localPosition = pos;
        sol.transform.localScale = taille;
        sol.GetComponent<Renderer>().sharedMaterial = Materiau(new Color(0.42f, 0.4f, 0.37f));
    }

    static void Bloc(string nom, Transform parent, Vector3 pos, Vector3 taille, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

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
        if (!AssetDatabase.IsValidFolder(DossierSalles)) AssetDatabase.CreateFolder("Assets/Prefabs/Salles", "Etage3");
        if (!AssetDatabase.IsValidFolder(DossierSalles + "/Speciales")) AssetDatabase.CreateFolder(DossierSalles, "Speciales");
        if (!AssetDatabase.IsValidFolder("Assets/Data/Salles")) AssetDatabase.CreateFolder("Assets/Data", "Salles");
    }
}
