using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Banque de salles de l'étage 1 (20 salles de combat + marchand + boss + décor du hall d'entrée) et son asset
// BanqueSalles, utilisés par GenerateurEtage.
// Chaque salle est un prefab dans Assets/Prefabs/Salles/Etage1/ : ModeleSalle (forme, zones bloquées) +
// Salle + sol + contenu (ennemis de l'étage 1, statues dormantes couvertes de mousse, obstacles provisoires
// en primitives). Les murs et les portes ne sont PAS dans le prefab : le générateur les construit.
//
// Un prefab qui existe déjà n'est jamais écrasé par « Construire » : les salles ont été retouchées à la main
// (modèles Blender et KayKit, éclairage, braseros invocateurs…). Penser à garder ModeleSalle à jour (rectangles,
// zones bloquées). Le menu « Reconstruire (écrase) » a été retiré : il aurait remis les primitives provisoires.
// La banque existante n'est pas modifiée non plus (liste des salles, matériaux) : la Salle des feux en a été
// retirée à la main et n'est plus construite, l'Escalier monumental aussi (18/12 : ses marches ne collaient plus avec le sol).
// Menu : Monde > Construire la banque de salles de l'étage 1.
public static class BanqueSallesEtage1Builder
{
    const string DossierSalles = "Assets/Prefabs/Salles/Etage1";
    const string CheminBanque = "Assets/Data/Salles/BanqueSalles_Etage1.asset";

    // Index des types dans le bestiaire de l'étage 1 (Etage1Builder.Creer).
    const int Feu = 0, Bouclier = 1, Epees = 2, Fronde = 3;

    static readonly Color SolPierre = new Color(0.42f, 0.47f, 0.4f);
    static readonly Color SolClair = new Color(0.52f, 0.54f, 0.5f);
    static readonly Color Pierre = new Color(0.62f, 0.61f, 0.58f);
    static readonly Color PierreFoncee = new Color(0.45f, 0.44f, 0.42f);
    static readonly Color Bois = new Color(0.5f, 0.33f, 0.18f);
    static readonly Color BoisFonce = new Color(0.36f, 0.23f, 0.12f);
    static readonly Color Fer = new Color(0.35f, 0.35f, 0.38f);
    static readonly Color Braise = new Color(1f, 0.5f, 0.15f);
    static readonly Color Eau = new Color(0.3f, 0.5f, 0.75f);
    static readonly Color Haie = new Color(0.25f, 0.45f, 0.2f);
    static readonly Color Noir = new Color(0.02f, 0.02f, 0.03f);
    static readonly Color Mousse = new Color(0.33f, 0.5f, 0.22f);
    static readonly Color Or = new Color(0.85f, 0.7f, 0.3f);
    static readonly Color Tissu = new Color(0.55f, 0.15f, 0.15f);

    [MenuItem("Monde/Construire la banque de salles de l'étage 1")]
    public static void Menu()
    {
        Construire(false);
        Debug.Log("Étage 1 : banque de salles prête (" + CheminBanque + "). Les prefabs existants n'ont pas été touchés.");
    }

    public static BanqueSalles Construire(bool ecraser)
    {
        Dossiers();
        var bestiaire = Etage1Builder.Creer();
        var specs = Specs();
        var modeles = new List<ModeleSalle>();
        for (int i = 0; i < specs.Count; i++)
        {
            if (specs[i].nom == "Salle des feux") continue; // retirée de l'étage 1
            string chemin = $"{DossierSalles}/{i + 1:00}_{NomFichier(specs[i].nom)}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null || ecraser) prefab = CreerSalle(specs[i], i, bestiaire, chemin);
            modeles.Add(prefab.GetComponent<ModeleSalle>());
        }

        string cheminMarchand = DossierSalles + "/Speciales/Salle_Marchand.prefab";
        var marchand = AssetDatabase.LoadAssetAtPath<GameObject>(cheminMarchand);
        if (marchand == null || ecraser) marchand = CreerMarchand(cheminMarchand);
        string cheminBoss = DossierSalles + "/Speciales/Salle_Boss.prefab";
        var boss = AssetDatabase.LoadAssetAtPath<GameObject>(cheminBoss);
        if (boss == null || ecraser) boss = CreerBoss(cheminBoss);
        string cheminHall = DossierSalles + "/Speciales/Hall_d_entree.prefab";
        var hall = AssetDatabase.LoadAssetAtPath<GameObject>(cheminHall);
        if (hall == null || ecraser) hall = CreerHall(cheminHall, bestiaire);

        var banque = AssetDatabase.LoadAssetAtPath<BanqueSalles>(CheminBanque);
        if (banque != null && !ecraser) return banque; // banque déjà réglée à la main : on n'y touche pas
        if (banque == null)
        {
            banque = ScriptableObject.CreateInstance<BanqueSalles>();
            AssetDatabase.CreateAsset(banque, CheminBanque);
        }
        banque.etage = 1;
        banque.salles = modeles;
        banque.nombreATirer = 10;
        banque.salleMarchand = marchand.GetComponent<ModeleSalle>();
        banque.salleBoss = boss.GetComponent<ModeleSalle>();
        banque.decorDepart = hall;
        banque.sol = Materiau(new Color(0.38f, 0.42f, 0.37f));
        banque.murHaut = Materiau(new Color(0.5f, 0.5f, 0.56f));
        banque.murBas = Materiau(new Color(0.58f, 0.58f, 0.62f));
        banque.porteBois = Materiau(new Color(0.45f, 0.28f, 0.14f));
        banque.grille = Materiau(new Color(0.2f, 0.2f, 0.22f));
        banque.planches = Materiau(new Color(0.6f, 0.42f, 0.22f));
        banque.chaine = Materiau(new Color(0.55f, 0.55f, 0.6f));
        banque.noir = Materiau(Noir);
        banque.masse = Roche(new Color(0.11f, 0.105f, 0.12f));
        EditorUtility.SetDirty(banque);
        AssetDatabase.SaveAssets();
        return banque;
    }

    // ---------- Les 20 salles ----------

    class Spec
    {
        public string nom;
        public ModeleSalle.Forme forme;
        public RectInt[] rects;
        public int[] ennemis; // nombre par type : feu, bouclier, épées, fronde
        public System.Action<Ctx> decor;
        public int vagues = 1;  // > 1 : les ennemis arrivent par vagues (salle des feux)
        public Vector3 coffre;
    }

    static RectInt R(int largeur, int profondeur) => new RectInt(-largeur / 2, -profondeur / 2, largeur, profondeur);
    static int[] N(int feu, int bouclier, int epees, int fronde) => new[] { feu, bouclier, epees, fronde };

    static List<Spec> Specs() => new List<Spec>
    {
        new Spec { nom = "Hall des gardiens", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(10, 14) }, ennemis = N(0, 2, 3, 1),
            decor = c => { c.SocleEtStatue(Epees, -3.5f, -3f); c.SocleEtStatue(Bouclier, 3.5f, -3f); c.SocleEtStatue(Fronde, 0f, 4.5f); } },

        new Spec { nom = "Galerie des frondeurs", forme = ModeleSalle.Forme.Fine, rects = new[] { R(6, 24) }, ennemis = N(0, 0, 1, 4),
            decor = c => { c.Niche(Fronde, -2.2f, -5f, 1); c.Niche(Epees, 2.2f, 6f, -1); } },

        new Spec { nom = "Salle des braseros", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(12, 12) }, ennemis = N(4, 1, 0, 0),
            decor = c => { foreach (var p in new[] { (-3f, -3f), (3f, -3f), (-3f, 3f), (3f, 3f) }) c.Brasero(p.Item1, p.Item2); } },

        new Spec { nom = "Pont de pierre", forme = ModeleSalle.Forme.Fine, rects = new[] { R(8, 26) }, ennemis = N(0, 2, 0, 3),
            decor = c =>
            {
                c.Vide(new RectInt(-4, -9, 2, 18));
                c.Vide(new RectInt(2, -9, 2, 18));
                c.Bloc("Tablier du pont", PrimitiveType.Cube, 0f, 0f, new Vector3(4f, 0.02f, 18f), SolClair, false, 0.01f, false);
                c.Statue(Epees, -3f, -11f, 0f);
                c.Statue(Fronde, 3f, 11f, 180f);
            } },

        new Spec { nom = "Salle du trône vide", forme = ModeleSalle.Forme.Grande, rects = new[] { R(24, 22) }, ennemis = N(0, 3, 4, 3), coffre = new Vector3(0f, 0f, -3f),
            decor = c =>
            {
                c.Bloc("Estrade", PrimitiveType.Cube, 0f, 7.5f, new Vector3(5f, 0.3f, 3f), PierreFoncee);
                c.Bloc("Trone", PrimitiveType.Cube, 0f, 8f, new Vector3(1.6f, 1.2f, 1.2f), Or, true, 0.9f);
                c.Bloc("Dossier du trone", PrimitiveType.Cube, 0f, 8.5f, new Vector3(1.6f, 2.4f, 0.3f), Or, false, 1.5f, false);
                c.Bloc("Tapis", PrimitiveType.Cube, 0f, 0f, new Vector3(2.5f, 0.02f, 12f), Tissu, false, 0.01f, false);
                foreach (float x in new[] { -6f, 6f }) foreach (float z in new[] { -5f, 0f, 5f }) c.Colonne(x, z, 0.7f);
                c.Statue(Bouclier, -9f, 6f, 180f); c.Statue(Epees, 9f, 6f, 180f);
                c.Statue(Fronde, -9f, -6f, 0f); c.Statue(Epees, 9f, -6f, 0f);
                c.Statue(Epees, -4.5f, 9.5f, 180f); c.Statue(Bouclier, 4.5f, 9.5f, 180f);
                c.Statue(Fronde, -10.5f, 0f, 90f); c.Statue(Bouclier, 10.5f, 0f, -90f);
            } },

        new Spec { nom = "Mur de boucliers", forme = ModeleSalle.Forme.Petite, rects = new[] { R(8, 8) }, ennemis = N(0, 3, 0, 0), decor = c => { } },

        new Spec { nom = "Crypte des bâtisseurs", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(14, 10) }, ennemis = N(2, 0, 3, 0), coffre = new Vector3(0f, 0f, -2.5f),
            decor = c =>
            {
                foreach (float x in new[] { -4f, 0f, 4f }) c.Bloc("Tombeau", PrimitiveType.Cube, x, 1.5f, new Vector3(1.2f, 0.8f, 2.4f), PierreFoncee);
                c.Statue(Epees, -5.5f, -3f, 0f); c.Statue(Bouclier, 5.5f, -3f, 0f);
            } },

        new Spec { nom = "Cour intérieure", forme = ModeleSalle.Forme.Grande, rects = new[] { R(26, 20) }, ennemis = N(2, 1, 3, 3), coffre = new Vector3(0f, 0f, -4.5f),
            decor = c =>
            {
                c.Bloc("Bassin", PrimitiveType.Cylinder, 0f, 0f, new Vector3(4f, 0.6f, 4f), Pierre);
                c.Bloc("Eau", PrimitiveType.Cylinder, 0f, 0f, new Vector3(3.5f, 0.02f, 3.5f), Eau, false, 0.61f, false);
                c.Bloc("Jet", PrimitiveType.Cylinder, 0f, 0f, new Vector3(0.5f, 1.6f, 0.5f), Pierre, false, 0.8f, false);
                foreach (float x in new[] { -8f, 8f }) foreach (float z in new[] { -5f, 5f }) c.Bloc("Haie", PrimitiveType.Cube, x, z, new Vector3(5f, 1.1f, 1f), Haie);
                c.Statue(Bouclier, -10.5f, 0f, 90f); c.Statue(Epees, 10.5f, 0f, -90f); c.Statue(Fronde, 0f, 7.5f, 180f);
                c.Statue(Epees, -5f, -7.5f, 0f); c.Statue(Fronde, 5f, -7.5f, 0f);
                c.Statue(Epees, -11f, -8f, 45f); c.Statue(Bouclier, 11f, -8f, -45f);
                c.Statue(Fronde, -11f, 8f, 135f); c.Statue(Epees, 11f, 8f, -135f);
            } },

        new Spec { nom = "Armurerie", forme = ModeleSalle.Forme.Petite, rects = new[] { R(10, 10) }, ennemis = N(0, 0, 3, 0), coffre = new Vector3(0f, 0f, -1.5f),
            decor = c => { c.Ratelier(-2.2f, 2.5f); c.Ratelier(2.2f, 2.5f); c.Statue(Epees, -3f, -2.5f, 45f); } },

        new Spec { nom = "Forge éteinte", forme = ModeleSalle.Forme.EnL, rects = new[] { new RectInt(-7, -5, 14, 10), new RectInt(-7, 5, 8, 10) }, ennemis = N(4, 2, 0, 0), coffre = new Vector3(2f, 0f, -2f),
            decor = c =>
            {
                c.Bloc("Foyer", PrimitiveType.Cube, -3f, 11f, new Vector3(3f, 1.2f, 2f), PierreFoncee);
                c.Bloc("Cendres", PrimitiveType.Cube, -3f, 11f, new Vector3(2.4f, 0.05f, 1.4f), Noir, false, 1.22f, false);
                c.Bloc("Braises", PrimitiveType.Sphere, -3f, 11f, new Vector3(0.5f, 0.2f, 0.5f), Braise, false, 1.25f, false);
                c.Enclume(1.5f, 0f); c.Enclume(4f, -1.5f);
                c.Bloc("Bac", PrimitiveType.Cube, -4f, -1f, new Vector3(1.6f, 0.7f, 1f), Fer);
            } },

        new Spec { nom = "Forêt de colonnes", forme = ModeleSalle.Forme.Grande, rects = new[] { R(20, 20) }, ennemis = N(0, 2, 2, 4), coffre = new Vector3(3f, 0f, 3f),
            decor = c =>
            {
                foreach (float x in new[] { -6f, 0f, 6f }) foreach (float z in new[] { -6f, 0f, 6f }) c.Colonne(x, z, 0.8f);
                c.Statue(Bouclier, -7.5f, -7.5f, 45f); c.Statue(Fronde, 7.5f, -7.5f, -45f);
                c.Statue(Epees, -7.5f, 7.5f, 135f); c.Statue(Fronde, 7.5f, 7.5f, -135f);
                c.Statue(Epees, -3f, 0f, 90f); c.Statue(Bouclier, 3f, 0f, -90f);
                c.Statue(Fronde, 0f, -8.5f, 0f); c.Statue(Epees, 0f, 8.5f, 180f);
            } },

        new Spec { nom = "Escalier monumental", forme = ModeleSalle.Forme.LargeCouloir, rects = new[] { R(12, 24) }, ennemis = N(0, 1, 3, 2), coffre = new Vector3(0f, 0f, 3f),
            decor = c =>
            {
                // Marches peintes au sol (provisoire : la vraie verticalité viendra avec les modèles).
                for (int k = 0; k < 6; k++) c.Bloc("Marche", PrimitiveType.Cube, 0f, -9f + k * 0.8f, new Vector3(7f, 0.02f, 0.4f), PierreFoncee, false, 0.01f, false);
                for (int k = 0; k < 6; k++) c.Bloc("Marche", PrimitiveType.Cube, 0f, 5f + k * 0.8f, new Vector3(7f, 0.02f, 0.4f), PierreFoncee, false, 0.01f, false);
                c.Bloc("Palier", PrimitiveType.Cube, 0f, 0f, new Vector3(9f, 0.02f, 6f), SolClair, false, 0.01f, false);
                c.Bloc("Rampe", PrimitiveType.Cube, -4f, -6.5f, new Vector3(0.4f, 0.9f, 5f), Pierre);
                c.Bloc("Rampe", PrimitiveType.Cube, 4f, 7.5f, new Vector3(0.4f, 0.9f, 5f), Pierre);
                c.Statue(Epees, -4.5f, 0f, 90f); c.Statue(Fronde, 4.5f, 0f, -90f);
            } },

        new Spec { nom = "Chapelle", forme = ModeleSalle.Forme.EnL, rects = new[] { new RectInt(-6, -8, 12, 16), new RectInt(6, -8, 10, 8) }, ennemis = N(2, 1, 2, 2), coffre = new Vector3(0f, 0f, 3f),
            decor = c =>
            {
                foreach (float x in new[] { -2.5f, 2.5f }) foreach (float z in new[] { -4.5f, -2f, 0.5f }) c.Bloc("Banc", PrimitiveType.Cube, x, z, new Vector3(3f, 0.5f, 0.6f), Bois);
                c.Bloc("Autel", PrimitiveType.Cube, 0f, 5.5f, new Vector3(3f, 1f, 1.2f), Pierre);
                c.Bloc("Nappe", PrimitiveType.Cube, 0f, 5.5f, new Vector3(3.1f, 0.05f, 0.8f), Tissu, false, 1.02f, false);
                c.Statue(Bouclier, -4f, 6f, 180f); c.Statue(Epees, 4f, 6f, 180f); c.Statue(Fronde, 12f, -5f, -90f);
            } },

        new Spec { nom = "Salle d'armes", forme = ModeleSalle.Forme.Moyenne, rects = new[] { R(14, 12) }, ennemis = N(0, 1, 4, 1),
            decor = c => { foreach (float x in new[] { -3f, 3f }) foreach (float z in new[] { -2f, 2f }) c.Mannequin(x, z); } },

        new Spec { nom = "Puits de lumière", forme = ModeleSalle.Forme.Petite, rects = new[] { R(10, 10) }, ennemis = N(2, 0, 0, 1), coffre = new Vector3(0f, 0f, -2.5f),
            decor = c =>
            {
                c.Brasero(0f, 0f);
                var lumiere = new GameObject("Lumiere du puits").AddComponent<Light>();
                lumiere.transform.SetParent(c.decor, false);
                lumiere.transform.localPosition = new Vector3(0f, 5f, 0f);
                lumiere.type = LightType.Point;
                lumiere.range = 9f;
                lumiere.intensity = 1.6f;
                lumiere.color = new Color(1f, 0.92f, 0.7f);
                c.Statue(Fronde, -3f, 3f, 135f);
            } },

        new Spec { nom = "Bibliothèque de pierre", forme = ModeleSalle.Forme.Fine, rects = new[] { R(10, 22) }, ennemis = N(0, 1, 2, 2), coffre = new Vector3(0f, 0f, -8f),
            decor = c =>
            {
                c.Rayonnage(-2f, -5f); c.Rayonnage(2f, -1f); c.Rayonnage(-2f, 3f); c.Rayonnage(2f, 7f);
                c.Statue(Epees, 3f, -8f, 0f); c.Statue(Fronde, -3f, 8.5f, 180f); c.Statue(Bouclier, 2.5f, 3f, -90f);
            } },

        new Spec { nom = "Antichambre", forme = ModeleSalle.Forme.Petite, rects = new[] { R(8, 8) }, ennemis = N(0, 1, 1, 0),
            decor = c => { c.Statue(Epees, -2.3f, 2.3f, 135f); c.Statue(Fronde, 2.3f, 2.3f, -135f); } },

        new Spec { nom = "Galerie des héros", forme = ModeleSalle.Forme.Grande, rects = new[] { R(28, 16) }, ennemis = N(0, 2, 5, 2),
            decor = c =>
            {
                c.SocleEtStatue(Bouclier, -9f, 5f); c.SocleEtStatue(Epees, 0f, 5f); c.SocleEtStatue(Fronde, 9f, 5f);
                c.Bloc("Socle vide", PrimitiveType.Cube, -4.5f, -5f, new Vector3(1.4f, 0.5f, 1.4f), Pierre);
                c.Bloc("Socle vide", PrimitiveType.Cube, 4.5f, -5f, new Vector3(1.4f, 0.5f, 1.4f), Pierre);
                c.Statue(Epees, -4.5f, -5f, 0f, 0.5f); c.Statue(Bouclier, 4.5f, -5f, 0f, 0.5f);
                c.Statue(Fronde, -12f, -5.5f, 45f); c.Statue(Epees, 12f, -5.5f, -45f);
                c.Statue(Bouclier, -12f, 5.5f, 135f); c.Statue(Epees, 12f, 5.5f, -135f);
                c.Bloc("Tapis", PrimitiveType.Cube, 0f, 0f, new Vector3(22f, 0.02f, 2.5f), Tissu, false, 0.01f, false);
            } },

        new Spec { nom = "Salle des feux", forme = ModeleSalle.Forme.Grande, rects = new[] { R(22, 22) }, ennemis = N(9, 0, 0, 0), vagues = 3,
            decor = c =>
            {
                foreach (var p in new[] { (-9f, -9f, 45f), (9f, -9f, -45f), (-9f, 9f, 135f), (9f, 9f, -135f) }) c.Statue(Feu, p.Item1, p.Item2, p.Item3);
                c.Brasero(-9f, 0f); c.Brasero(9f, 0f);
            } },

        new Spec { nom = "Rempart couvert", forme = ModeleSalle.Forme.Fine, rects = new[] { R(6, 28) }, ennemis = N(0, 1, 1, 3), coffre = new Vector3(0f, 0f, -6f),
            decor = c =>
            {
                for (int k = 0; k < 7; k++) c.Bloc("Créneau", PrimitiveType.Cube, 2.75f, -12f + k * 4f, new Vector3(0.5f, 0.5f, 1.2f), Pierre, false, 0.25f, false);
                c.Bloc("Portique de la cloche", PrimitiveType.Cube, 0f, 11.5f, new Vector3(2f, 0.2f, 0.2f), BoisFonce, false, 2.6f, false);
                c.Bloc("Montant", PrimitiveType.Cube, -1f, 11.5f, new Vector3(0.2f, 2.6f, 0.2f), BoisFonce);
                c.Bloc("Montant", PrimitiveType.Cube, 1f, 11.5f, new Vector3(0.2f, 2.6f, 0.2f), BoisFonce);
                c.Bloc("Cloche", PrimitiveType.Sphere, 0f, 11.5f, new Vector3(0.9f, 1.1f, 0.9f), Or, false, 1.8f, false);
                c.Bloquer(-1, 11, 2, 1);
                c.Statue(Bouclier, -2f, -10f, 0f); c.Statue(Fronde, -2f, 5f, 90f);
            } },
    };

    // ---------- Fabrication d'une salle ----------

    class Ctx
    {
        public Transform racine, decor;
        public readonly List<RectInt> bloquees = new List<RectInt>();
        public readonly List<Vector2> occupees = new List<Vector2>(); // statues (pour espacer les ennemis)
        public BestiaireEtage bestiaire;

        public GameObject Bloc(string nom, PrimitiveType type, float x, float z, Vector3 taille, Color couleur,
                               bool collider = true, float y = float.NaN, bool bloque = true)
        {
            var echelle = type == PrimitiveType.Cylinder ? new Vector3(taille.x, taille.y * 0.5f, taille.z) : taille;
            var go = Prim(type, nom, decor, new Vector3(x, float.IsNaN(y) ? taille.y * 0.5f : y, z), echelle, collider);
            Etage2Builder.Teinte(go, couleur);
            if (bloque) Bloquer(x, z, taille.x, taille.z);
            return go;
        }

        public void Bloquer(float x, float z, float sx, float sz)
        {
            int x0 = Mathf.FloorToInt(x - sx * 0.5f), x1 = Mathf.CeilToInt(x + sx * 0.5f);
            int z0 = Mathf.FloorToInt(z - sz * 0.5f), z1 = Mathf.CeilToInt(z + sz * 0.5f);
            bloquees.Add(new RectInt(x0, z0, Mathf.Max(1, x1 - x0), Mathf.Max(1, z1 - z0)));
        }

        public void Bloquer(int x, int z, int w, int h) => bloquees.Add(new RectInt(x, z, w, h));

        // Statue dormante (décor destructible couvert de mousse), éventuellement sur un socle.
        public void Statue(int type, float x, float z, float yaw, float socle = 0f)
        {
            var s = StatueDormante(bestiaire.types[type], decor);
            s.transform.localPosition = new Vector3(x, socle, z);
            s.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Bloquer(x, z, 1.4f, 1.4f);
            occupees.Add(new Vector2(x, z));
        }

        public void SocleEtStatue(int type, float x, float z)
        {
            Bloc("Socle", PrimitiveType.Cube, x, z, new Vector3(1.4f, 0.4f, 1.4f), Pierre);
            Statue(type, x, z, z > 0f ? 180f : 0f, 0.4f);
        }

        // Statue dans une niche, contre un mur long (côté = +1 : niche à gauche, la statue regarde vers +x).
        public void Niche(int type, float x, float z, int cote)
        {
            Bloc("Niche", PrimitiveType.Cube, x - cote * 0.55f, z, new Vector3(0.4f, 2.6f, 1.8f), PierreFoncee, true, 1.3f);
            Statue(type, x, z, cote > 0 ? 90f : -90f);
        }

        public void Brasero(float x, float z)
        {
            Bloc("Brasero", PrimitiveType.Cylinder, x, z, new Vector3(0.9f, 0.9f, 0.9f), Fer);
            Bloc("Feu du brasero", PrimitiveType.Sphere, x, z, new Vector3(0.7f, 0.45f, 0.7f), Braise, false, 0.95f, false);
        }

        public void Colonne(float x, float z, float rayon)
        {
            Bloc("Colonne", PrimitiveType.Cylinder, x, z, new Vector3(rayon * 2f, 3f, rayon * 2f), Pierre);
            Bloc("Base", PrimitiveType.Cube, x, z, new Vector3(rayon * 2.4f, 0.3f, rayon * 2.4f), PierreFoncee, false, 0.15f, false);
        }

        public void Ratelier(float x, float z)
        {
            Bloc("Ratelier", PrimitiveType.Cube, x, z, new Vector3(1.8f, 1.4f, 0.4f), BoisFonce);
            for (int k = -1; k <= 1; k++)
                Bloc("Lance", PrimitiveType.Cylinder, x + k * 0.5f, z - 0.25f, new Vector3(0.08f, 2f, 0.08f), Fer, false, 1f, false);
        }

        public void Enclume(float x, float z)
        {
            Bloc("Billot", PrimitiveType.Cylinder, x, z, new Vector3(0.7f, 0.5f, 0.7f), BoisFonce);
            Bloc("Enclume", PrimitiveType.Cube, x, z, new Vector3(0.9f, 0.3f, 0.45f), Fer, false, 0.65f, false);
        }

        public void Mannequin(float x, float z)
        {
            Bloc("Poteau", PrimitiveType.Cylinder, x, z, new Vector3(0.45f, 1.3f, 0.45f), Bois);
            Bloc("Tete", PrimitiveType.Sphere, x, z, new Vector3(0.45f, 0.45f, 0.45f), new Color(0.8f, 0.72f, 0.5f), false, 1.5f, false);
            Bloc("Bras", PrimitiveType.Cube, x, z, new Vector3(1.1f, 0.12f, 0.12f), Bois, false, 1.05f, false);
        }

        public void Rayonnage(float x, float z)
        {
            Bloc("Rayonnage", PrimitiveType.Cube, x, z, new Vector3(4f, 2.2f, 0.8f), PierreFoncee);
            for (int k = 0; k < 3; k++)
                Bloc("Livres", PrimitiveType.Cube, x, z, new Vector3(3.6f, 0.35f, 0.85f), k == 1 ? Tissu : Bois, false, 0.5f + k * 0.6f, false);
        }

        // Vide (provisoire) : trou noir au sol, bloqué par un mur invisible.
        public void Vide(RectInt r)
        {
            var go = Bloc("Vide", PrimitiveType.Cube, r.center.x, r.center.y, new Vector3(r.width, 0.02f, r.height), Noir, false, 0.01f, false);
            var bloque = new GameObject("Bord du vide (invisible)").AddComponent<BoxCollider>();
            bloque.transform.SetParent(decor, false);
            bloque.transform.localPosition = new Vector3(r.center.x, 1f, r.center.y);
            bloque.size = new Vector3(r.width, 2f, r.height);
            bloquees.Add(r);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    static GameObject CreerSalle(Spec s, int index, BestiaireEtage bestiaire, string chemin)
    {
        var racine = new GameObject(s.nom);
        var c = new Ctx { racine = racine.transform, bestiaire = bestiaire };
        Sol(racine.transform, s.rects);
        c.decor = new GameObject("Decor").transform;
        c.decor.SetParent(racine.transform, false);
        s.decor(c);

        var ennemis = new GameObject("Ennemis").transform;
        ennemis.SetParent(racine.transform, false);
        var hasard = new System.Random(1000 + index);
        var places = new List<Vector2>(c.occupees);
        var types = new List<int>();
        for (int t = 0; t < s.ennemis.Length; t++) for (int k = 0; k < s.ennemis[t]; k++) types.Add(t);

        if (s.vagues > 1)
        {
            // Par vagues : grilles au sol, d'où sortent les flammes (une par ennemi, réparties en vagues égales).
            var vagues = new Transform[s.vagues];
            var grilles = new[] { new Vector2(-6f, -6f), new Vector2(6f, 6f), new Vector2(0f, 0f), new Vector2(-6f, 6f), new Vector2(6f, -6f), new Vector2(0f, -7f), new Vector2(0f, 7f), new Vector2(-5f, 0f), new Vector2(5f, 0f) };
            for (int v = 0; v < s.vagues; v++)
            {
                vagues[v] = new GameObject("Vague " + (v + 1)).transform;
                vagues[v].SetParent(ennemis, false);
            }
            for (int k = 0; k < types.Count; k++)
            {
                var g = grilles[k % grilles.Length];
                Grille(c, g.x, g.y);
                Placer(bestiaire.types[types[k]], vagues[Mathf.Min(k * s.vagues / types.Count, s.vagues - 1)], new Vector3(g.x, 0f, g.y), (float)hasard.NextDouble() * 360f);
            }
            racine.AddComponent<VaguesEnnemis>().Definir(vagues);
        }
        else
        {
            foreach (var t in types)
            {
                var p = PlaceLibre(s.rects, c.bloquees, places, hasard, s.nom);
                places.Add(p);
                // Tourné vers le centre de la salle (on peut entrer par n'importe quel côté).
                float yaw = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg;
                Placer(bestiaire.types[t], ennemis, new Vector3(p.x, 0f, p.y), yaw);
            }
        }

        racine.AddComponent<Salle>();
        racine.AddComponent<ModeleSalle>().Definir(s.nom, s.forme, s.rects, c.bloquees.ToArray(), s.coffre, false);
        return Sauver(racine, chemin);
    }

    static void Grille(Ctx c, float x, float z)
    {
        c.Bloc("Grille au sol", PrimitiveType.Cube, x, z, new Vector3(1.6f, 0.03f, 1.6f), Noir, false, 0.015f, false);
        for (int k = -2; k <= 2; k++)
            c.Bloc("Barreau", PrimitiveType.Cube, x + k * 0.3f, z, new Vector3(0.06f, 0.05f, 1.6f), Fer, false, 0.03f, false);
        c.Bloc("Lueur", PrimitiveType.Cube, x, z, new Vector3(1.2f, 0.01f, 1.2f), Braise, false, 0.005f, false);
    }

    // Place d'un ennemi : dans la salle (à 2 m des murs, 1,5 dans une salle fine), hors des zones bloquées,
    // à au moins 1,8 m des autres.
    static Vector2 PlaceLibre(RectInt[] rects, List<RectInt> bloquees, List<Vector2> prises, System.Random hasard, string nom)
    {
        Vector2 meilleure = Vector2.zero;
        for (int essai = 0; essai < 400; essai++)
        {
            var r = rects[hasard.Next(rects.Length)];
            float marge = Mathf.Min(r.width, r.height) < 8 ? 1.5f : 2f;
            float x = Mathf.Lerp(r.xMin + marge, r.xMax - marge, (float)hasard.NextDouble());
            float z = Mathf.Lerp(r.yMin + marge, r.yMax - marge, (float)hasard.NextDouble());
            var p = new Vector2(Mathf.Round(x * 2f) * 0.5f, Mathf.Round(z * 2f) * 0.5f);
            meilleure = p;
            bool ok = true;
            foreach (var b in bloquees)
                if (p.x > b.xMin - 0.8f && p.x < b.xMax + 0.8f && p.y > b.yMin - 0.8f && p.y < b.yMax + 0.8f) { ok = false; break; }
            if (ok) foreach (var q in prises) if (Vector2.Distance(p, q) < 1.8f) { ok = false; break; }
            if (ok) return p;
        }
        Debug.LogWarning($"Banque de salles : pas de place libre pour un ennemi ({nom}), il est posé au mieux.");
        return meilleure;
    }

    static void Placer(GameObject prefab, Transform parent, Vector3 pos, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // Statue dormante : copie du visuel d'un ennemi statue (sans comportement), teintée de mousse,
    // avec une boîte de collision et quelques points de vie (StatueDormante).
    static GameObject StatueDormante(GameObject prefabEnnemi, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabEnnemi);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Statue dormante (" + prefabEnnemi.name.Replace("Statue_", "") + ")";
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        var comportements = go.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = comportements.Length - 1; i >= 0; i--) Object.DestroyImmediate(comportements[i]);
        foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

        var bornes = new Bounds(Vector3.up * 0.8f, Vector3.one * 0.8f);
        bool premier = true;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = Moussu(mats[i]);
            r.sharedMaterials = mats;
            if (premier) { bornes = r.bounds; premier = false; }
            else bornes.Encapsulate(r.bounds);
        }
        var boite = go.AddComponent<BoxCollider>();
        boite.center = bornes.center;
        boite.size = bornes.size;
        go.AddComponent<StatueDormante>();
        go.transform.SetParent(parent, false);
        return go;
    }

    static Material Moussu(Material m)
    {
        Color c = m != null && m.HasProperty("_Color") ? m.color : Pierre;
        return Materiau(Color.Lerp(c, Mousse, 0.5f) * 0.9f);
    }

    // ---------- Salles spéciales ----------

    static GameObject CreerMarchand(string chemin)
    {
        var racine = new GameObject("Salle du marchand");
        var rects = new[] { R(10, 8) };
        Sol(racine.transform, rects);
        SalleTestBuilder.PoserMarchand(racine.transform);
        var salle = racine.AddComponent<Salle>();
        Etage2Builder.Champ(salle, "compteDansLeScore", false);
        racine.AddComponent<ModeleSalle>().Definir("Salle du marchand", ModeleSalle.Forme.Speciale, rects,
            new[] { new RectInt(1, 1, 3, 3), new RectInt(-4, 2, 3, 2) }, Vector3.zero, true);
        return Sauver(racine, chemin);
    }

    // Décor du hall d'entrée (départ de l'étage, 16 × 16 m, sans combat). Le sol et les murs sont construits par
    // le générateur ; ici seulement le décor, centré sur le hall, sortie vers +z local (le générateur le tourne
    // vers le cap). Au fond (-z), la grande porte d'entrée double, fermée : c'est par là que les lutins sont entrés.
    // Elle est sur le mur côté caméra (coupé à 1 m) : elle est coupée un peu plus haut, à 1,4 m.
    static GameObject CreerHall(string chemin, BestiaireEtage bestiaire)
    {
        var racine = new GameObject("Hall d'entrée");
        var c = new Ctx { racine = racine.transform, decor = racine.transform, bestiaire = bestiaire };

        // Grande porte d'entrée (double, fermée) et son encadrement.
        foreach (float x in new[] { -2.5f, 2.5f })
            c.Bloc("Montant de la grande porte", PrimitiveType.Cube, x, -7.7f, new Vector3(0.9f, 1.6f, 0.9f), PierreFoncee);
        foreach (int cote in new[] { -1, 1 })
        {
            c.Bloc("Battant de la grande porte", PrimitiveType.Cube, cote * 1.02f, -7.75f, new Vector3(2f, 1.4f, 0.35f), BoisFonce);
            foreach (float y in new[] { 0.35f, 1.05f })
                c.Bloc("Ferrure", PrimitiveType.Cube, cote * 1.02f, -7.55f, new Vector3(1.9f, 0.1f, 0.06f), Fer, false, y, false);
            c.Bloc("Anneau", PrimitiveType.Sphere, cote * 0.3f, -7.52f, new Vector3(0.22f, 0.22f, 0.1f), Or, false, 0.8f, false);
        }
        // Jour qui passe sous la porte.
        c.Bloc("Filet de jour", PrimitiveType.Cube, 0f, -7.35f, new Vector3(3.6f, 0.01f, 0.35f), new Color(1f, 0.93f, 0.75f), false, 0.012f, false);

        // Dallage central et tapis jusqu'à la sortie.
        c.Bloc("Dallage", PrimitiveType.Cube, 0f, 0.5f, new Vector3(4f, 0.02f, 15f), SolClair, false, 0.01f, false);
        c.Bloc("Tapis", PrimitiveType.Cube, 0f, 0.5f, new Vector3(2.2f, 0.02f, 14f), Tissu, false, 0.025f, false);

        // Deux rangées de colonnes, avec des bannières tournées vers l'allée.
        foreach (int cote in new[] { -1, 1 })
            foreach (float z in new[] { -4f, 0f, 4f })
            {
                c.Colonne(cote * 4.5f, z, 0.6f);
                c.Bloc("Banniere", PrimitiveType.Cube, cote * 3.82f, z, new Vector3(0.06f, 1.2f, 0.7f), Tissu, false, 1.9f, false);
            }

        // Braseros allumés : deux à la sortie (avec leur lumière), deux près de la grande porte.
        foreach (int cote in new[] { -1, 1 })
        {
            c.Brasero(cote * 2.8f, 6.2f);
            var lumiere = new GameObject("Lumiere du brasero").AddComponent<Light>();
            lumiere.transform.SetParent(c.decor, false);
            lumiere.transform.localPosition = new Vector3(cote * 2.8f, 1.6f, 6.2f);
            lumiere.type = LightType.Point;
            lumiere.range = 6f;
            lumiere.intensity = 1.4f;
            lumiere.color = new Color(1f, 0.6f, 0.25f);
            c.Brasero(cote * 4f, -6.4f);
        }

        // Statues moussues le long des murs, et un peu de bazar près de l'entrée.
        c.Statue(Bouclier, -6.8f, -2f, 90f); c.Statue(Epees, -6.8f, 2f, 90f);
        c.Statue(Epees, 6.8f, -2f, -90f); c.Statue(Bouclier, 6.8f, 2f, -90f);
        c.Bloc("Tonneau", PrimitiveType.Cylinder, -6.8f, -6.8f, new Vector3(0.7f, 0.9f, 0.7f), Bois);
        c.Bloc("Tonneau", PrimitiveType.Cylinder, -5.9f, -7.1f, new Vector3(0.7f, 0.9f, 0.7f), Bois);
        c.Bloc("Caisse", PrimitiveType.Cube, 6.7f, -6.8f, new Vector3(0.9f, 0.9f, 0.9f), Bois);

        return Sauver(racine, chemin);
    }

    static GameObject CreerBoss(string chemin)
    {
        var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Boss.prefab");
        if (bossPrefab == null) bossPrefab = DemoBuilder.PrefabBoss();
        var racine = new GameObject("Salle du boss");
        var rects = new[] { R(12, 12) };
        Sol(racine.transform, rects);
        var ennemis = new GameObject("Ennemis").transform;
        ennemis.SetParent(racine.transform, false);
        Placer(bossPrefab, ennemis, new Vector3(0f, 0f, 2.5f), 180f);
        SalleTestBuilder.PoserEscalierEtEtoile(racine.transform, 1);
        racine.AddComponent<Salle>();
        racine.AddComponent<ModeleSalle>().Definir("Salle du boss", ModeleSalle.Forme.Speciale, rects,
            new[] { new RectInt(1, 3, 5, 3) }, Vector3.zero, true);
        return Sauver(racine, chemin);
    }

    // ---------- Utilitaires ----------

    static void Sol(Transform parent, RectInt[] rects)
    {
        foreach (var r in rects)
        {
            var sol = Prim(PrimitiveType.Cube, "Sol", parent, new Vector3(r.center.x, -0.1f, r.center.y), new Vector3(r.width, 0.2f, r.height), true);
            Etage2Builder.Teinte(sol, SolPierre);
        }
    }

    static GameObject Prim(PrimitiveType type, string nom, Transform parent, Vector3 pos, Vector3 echelle, bool collider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = echelle;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // Roche autour des salles : dessinée en fond (sans profondeur), voir BrouillardEtage.
    static Material Roche(Color couleur)
    {
        const string path = "Assets/Materials/Monde/Roche_fond.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Monde/Roche (fond)"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = couleur;
        EditorUtility.SetDirty(mat);
        return mat;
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

    static GameObject Sauver(GameObject racine, string chemin)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, chemin);
        Object.DestroyImmediate(racine);
        return prefab;
    }

    static string NomFichier(string nom)
    {
        var s = nom.Replace(' ', '_').Replace('\'', '_');
        string avec = "àâäéèêëîïôöùûüç", sans = "aaaeeeeiioouuuc";
        for (int i = 0; i < avec.Length; i++) s = s.Replace(avec[i], sans[i]);
        return s;
    }

    static void Dossiers()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Salles")) AssetDatabase.CreateFolder("Assets/Prefabs", "Salles");
        if (!AssetDatabase.IsValidFolder(DossierSalles)) AssetDatabase.CreateFolder("Assets/Prefabs/Salles", "Etage1");
        if (!AssetDatabase.IsValidFolder(DossierSalles + "/Speciales")) AssetDatabase.CreateFolder(DossierSalles, "Speciales");
        if (!AssetDatabase.IsValidFolder("Assets/Data/Salles")) AssetDatabase.CreateFolder("Assets/Data", "Salles");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
    }
}
