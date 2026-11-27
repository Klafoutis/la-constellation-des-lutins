using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Crée les objets bonus du Google Sheet « Liste des bonus — La constellation des lutins » :
//   - un ItemData par objet (Assets/Data/Bonus), avec des valeurs PROVISOIRES à équilibrer ;
//   - des modèles provisoires en formes simples (Assets/Prefabs/Bonus) : un prefab au sol par objet,
//     un prefab « porté » (petite copie, imbriquée) pour le voir sur le lutin, et les prefabs des effets
//     (cochon, hibou, joyau, bombe) ;
//   - la table de tirage (Assets/Data/Bonus/TableDeBonus.asset) et les réglages (Assets/Resources/ReglagesBonus.asset) ;
//   - les emplacements Pieds / Cou / Poignet / Visage et le composant LutinBonus sur le prefab du lutin ;
//   - la scène de test Assets/Scenes/Test_Bonus.unity.
//
// Relançable sans rien écraser : un ItemData ou un prefab qui existe déjà est gardé tel quel.
// Pour remplacer un modèle provisoire : ouvrir son prefab dans Assets/Prefabs/Bonus et mettre le vrai
// modèle à la place des formes (le prefab « porté » suit automatiquement, il contient le prefab au sol).
//
// Menu : Lutins > Créer les objets bonus (provisoires).
public static class BonusBuilder
{
    const string DossierData = "Assets/Data/Bonus";
    const string DossierPrefabs = "Assets/Prefabs/Bonus";
    const string DossierPortes = "Assets/Prefabs/Bonus/Portes";
    const string DossierMateriaux = "Assets/Materials/Bonus";
    const string ReglagesPath = "Assets/Resources/ReglagesBonus.asset";
    const string TablePath = "Assets/Data/Bonus/TableDeBonus.asset";
    const string LutinPrefabPath = "Assets/Prefabs/Lutin/Lutin.prefab";
    const string CataloguePath = "Assets/Settings/CatalogueObjetsVisibles.asset";
    const string ScenePath = "Assets/Scenes/Test_Bonus.unity";

    // ---------- Couleurs provisoires ----------
    static readonly Color Bois = new Color(0.55f, 0.36f, 0.2f);
    static readonly Color Fer = new Color(0.45f, 0.47f, 0.5f);
    static readonly Color Acier = new Color(0.82f, 0.85f, 0.9f);
    static readonly Color Astral = new Color(0.3f, 0.25f, 0.85f);
    static readonly Color Etoile = new Color(1f, 0.9f, 0.3f);
    static readonly Color Or = new Color(0.95f, 0.75f, 0.2f);
    static readonly Color Verre = new Color(0.8f, 0.9f, 0.95f);
    static readonly Color Rouge = new Color(0.85f, 0.15f, 0.12f);
    static readonly Color Vert = new Color(0.25f, 0.65f, 0.25f);
    static readonly Color Bleu = new Color(0.2f, 0.45f, 0.95f);
    static readonly Color Blanc = new Color(0.95f, 0.95f, 0.95f);
    static readonly Color Noir = new Color(0.1f, 0.1f, 0.12f);
    static readonly Color Cuir = new Color(0.45f, 0.28f, 0.15f);
    static readonly Color Rose = new Color(1f, 0.55f, 0.75f);
    static readonly Color Jambon = new Color(0.85f, 0.45f, 0.4f);

    // Une forme du modèle provisoire.
    struct P
    {
        public PrimitiveType t; public Vector3 pos, taille, rot; public Color c;
        public P(PrimitiveType t, Vector3 pos, Vector3 taille, Color c, Vector3 rot = default)
        { this.t = t; this.pos = pos; this.taille = taille; this.c = c; this.rot = rot; }
    }

    static P Cube(float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0, float ry = 0, float rz = 0) =>
        new P(PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, new Vector3(rx, ry, rz));
    static P Sphere(float x, float y, float z, float sx, float sy, float sz, Color c) =>
        new P(PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(sx, sy, sz), c);
    static P Cyl(float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0, float ry = 0, float rz = 0) =>
        new P(PrimitiveType.Cylinder, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, new Vector3(rx, ry, rz));
    static P Caps(float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0, float ry = 0, float rz = 0) =>
        new P(PrimitiveType.Capsule, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, new Vector3(rx, ry, rz));

    // Description d'un objet du tableur.
    class Def
    {
        public string id, nom, description, groupe;
        public BonusCategorie cat;
        public float poids, rarete = 1f;
        public int max = 1;
        public string requis;
        public bool consommable, siBlesse;
        public (ItemEffect e, float v)[] effets;
        public P[] modele;
        public Emplacement? porte; // null = pas de modèle sur le lutin (potion, compagnon…)
        public string effetPrefab;  // nom du prefab d'effet (Cochon, Hibou, Joyau, Bombe)
    }

    static Def D(string id, string nom, BonusCategorie cat, float poids, string description, P[] modele, params (ItemEffect, float)[] effets) =>
        new Def { id = id, nom = nom, cat = cat, poids = poids, description = description, modele = modele, effets = effets };

    // VALEURS PROVISOIRES. Repères : vie 100, épée 20 dégâts, jauge de poids 25, paliers normal à 7 et lourd à 15.
    static List<Def> Definitions()
    {
        var M = BonusCategorie.Arme;
        var l = new List<Def>();

        // 1-3 Marteaux : l'arme passe au palier supérieur (bois → fer → acier → astral).
        l.Add(D("marteau_fer", "Marteau en fer", M, 3f, "Forge l'arme en fer : +6 dégâts",
            Marteau(Fer), (ItemEffect.WeaponTier, 1), (ItemEffect.AttackDamage, 6)));
        l[l.Count - 1].porte = Emplacement.CeintureGauche;
        var acier = D("marteau_acier", "Marteau en acier", M, 4f, "Forge l'arme en acier : +6 dégâts",
            Marteau(Acier), (ItemEffect.WeaponTier, 2), (ItemEffect.AttackDamage, 6));
        acier.requis = "marteau_fer"; acier.porte = Emplacement.CeintureGauche; l.Add(acier);
        var astral = D("marteau_astral", "Marteau astral", M, 4f, "Arme astrale : +6 dégâts et magie astrale",
            Etoiles(Marteau(Acier)), (ItemEffect.WeaponTier, 3), (ItemEffect.AttackDamage, 6), (ItemEffect.AstralDot, 3));
        astral.requis = "marteau_acier"; astral.porte = Emplacement.CeintureGauche; l.Add(astral);

        // 4 Potions (bues au ramassage, ne tombent que si un lutin est blessé).
        var petite = D("potion_petite", "Petite potion de soin", BonusCategorie.Soin, 0f, "Rend 25 PV", Fiole(Rouge, 0.7f), (ItemEffect.Heal, 25));
        petite.consommable = true; petite.siBlesse = true; petite.max = 0; l.Add(petite);
        var grande = D("potion_grande", "Grande potion de soin", BonusCategorie.Soin, 0f, "Rend 50 PV", Fiole(Rouge, 1.1f), (ItemEffect.Heal, 50));
        grande.consommable = true; grande.siBlesse = true; grande.max = 0; grande.rarete = 0.5f; l.Add(grande);

        // 5 Jambonneau : 2 max par partie, le premier normal, le second en or.
        var jambon = D("jambonneau", "Jambonneau", BonusCategorie.Special, 3f, "Le lutin grandit ; les objets suivants pèsent 15 % de moins",
            Jambonneau(Jambon), (ItemEffect.Growth, 0.12f), (ItemEffect.WeightGain, -0.15f));
        jambon.porte = Emplacement.CeintureDroite; l.Add(jambon);
        var jambonOr = D("jambonneau_or", "Jambonneau doré", BonusCategorie.Special, 3f, "Le lutin grandit encore ; les objets suivants pèsent 15 % de moins",
            Jambonneau(Or), (ItemEffect.Growth, 0.12f), (ItemEffect.WeightGain, -0.15f));
        jambonOr.requis = "jambonneau"; jambonOr.porte = Emplacement.CeintureDroite; l.Add(jambonOr);

        // 6 Sauce piquante (non cumulable).
        var sauce = D("sauce_piquante", "Sauce piquante", BonusCategorie.Elementaire, 1f, "Chaque coup brûle l'ennemi",
            new[] { Cyl(0, 0.25f, 0, 0.18f, 0.22f, 0.18f, Rouge), Cyl(0, 0.52f, 0, 0.08f, 0.06f, 0.08f, Vert) }, (ItemEffect.FireDamage, 5));
        sauce.porte = Emplacement.CeintureDroite; l.Add(sauce);

        // 7 Chaussures / Jambes robotiques : même effet, sans poids, l'une exclut l'autre.
        var chaussures = D("chaussures", "Chaussures", BonusCategorie.Mobilite, 0f, "+15 % de vitesse de déplacement",
            new[] { Cube(-0.12f, 0.08f, 0.03f, 0.16f, 0.14f, 0.3f, Cuir), Cube(0.12f, 0.08f, 0.03f, 0.16f, 0.14f, 0.3f, Cuir) }, (ItemEffect.MoveSpeed, 0.15f));
        chaussures.groupe = "vitesse_pieds"; chaussures.porte = Emplacement.Pieds; l.Add(chaussures);
        var robot = D("jambes_robotiques", "Jambes robotiques", BonusCategorie.Mobilite, 0f, "+15 % de vitesse de déplacement",
            new[] { Cyl(-0.12f, 0.15f, 0, 0.1f, 0.15f, 0.1f, Acier), Cyl(0.12f, 0.15f, 0, 0.1f, 0.15f, 0.1f, Acier), Cube(0, 0.03f, 0.05f, 0.4f, 0.06f, 0.2f, Fer) }, (ItemEffect.MoveSpeed, 0.15f));
        robot.groupe = "vitesse_pieds"; robot.porte = Emplacement.Pieds; l.Add(robot);

        // 8 Plumes de chapeau : 3 couleurs, chacune ne tombe qu'une fois.
        foreach (var (suffixe, nom, c) in new[] { ("rouge", "rouge", Rouge), ("bleue", "bleue", Bleu), ("verte", "verte", Vert) })
        {
            var plume = D("plume_" + suffixe, "Plume " + nom, BonusCategorie.Attaque, 1f, "+15 % de vitesse d'attaque",
                new[] { Caps(0, 0.3f, 0, 0.08f, 0.25f, 0.03f, c, 0, 0, 20), Cyl(-0.04f, 0.08f, 0, 0.015f, 0.08f, 0.015f, Blanc, 0, 0, 20) }, (ItemEffect.AttackSpeed, 0.15f));
            plume.porte = Emplacement.Tete; l.Add(plume);
        }

        // 9 Huile de girafe.
        l.Add(D("huile_girafe", "Huile de girafe", BonusCategorie.Attaque, 2f, "+0,5 de portée d'attaque",
            new[] { Cyl(0, 0.2f, 0, 0.16f, 0.18f, 0.16f, Or), Sphere(0.08f, 0.25f, 0.05f, 0.06f, 0.06f, 0.06f, Cuir), Sphere(-0.07f, 0.15f, 0.06f, 0.06f, 0.06f, 0.06f, Cuir), Cyl(0, 0.42f, 0, 0.06f, 0.05f, 0.06f, Bois) },
            (ItemEffect.AttackRange, 0.5f)));

        // 10 Pendentif à l'œil.
        var pendentif = D("pendentif_oeil", "Pendentif à l'œil", BonusCategorie.Defense, 2f, "Ralentit les attaques de tous les ennemis",
            new[] { Cyl(0, 0.3f, 0, 0.35f, 0.03f, 0.35f, Or, 90), Sphere(0, 0.3f, -0.02f, 0.22f, 0.22f, 0.08f, Blanc), Sphere(0, 0.3f, -0.06f, 0.1f, 0.1f, 0.05f, Noir) },
            (ItemEffect.EnemyAttackSlow, 0.2f));
        pendentif.porte = Emplacement.Cou; l.Add(pendentif);

        // 11 Vie max : trois visuels pour le même effet.
        l.Add(D("fleur_jaune", "Fleur jaune", BonusCategorie.Defense, 2f, "+20 vie max",
            new[] { Cyl(0, 0.15f, 0, 0.03f, 0.15f, 0.03f, Vert), Sphere(0, 0.35f, 0, 0.2f, 0.08f, 0.2f, Etoile), Sphere(0, 0.37f, 0, 0.08f, 0.06f, 0.08f, Cuir) }, (ItemEffect.MaxHealth, 20)));
        l.Add(D("sang_demon", "Sang de démon", BonusCategorie.Defense, 2f, "+20 vie max", Fiole(new Color(0.4f, 0.02f, 0.05f), 0.85f), (ItemEffect.MaxHealth, 20)));
        l.Add(D("cristal_rose", "Cristal rose", BonusCategorie.Defense, 2f, "+20 vie max",
            new[] { Cube(0, 0.3f, 0, 0.18f, 0.4f, 0.18f, Rose, 0, 45, 0), Cube(0.12f, 0.18f, 0, 0.1f, 0.22f, 0.1f, Rose, 0, 45, 25) }, (ItemEffect.MaxHealth, 20)));

        // 12 Champignon du bras.
        l.Add(D("champignon_bras", "Champignon du bras", BonusCategorie.Attaque, 3f, "Portée très augmentée, attaque beaucoup plus lente",
            new[] { Cyl(0, 0.15f, 0, 0.12f, 0.15f, 0.12f, Blanc), Sphere(0, 0.33f, 0, 0.4f, 0.2f, 0.4f, Rouge), Sphere(0.1f, 0.4f, 0.08f, 0.06f, 0.04f, 0.06f, Blanc) },
            (ItemEffect.AttackRange, 1.5f), (ItemEffect.AttackSpeed, -0.45f), (ItemEffect.ArmGrowth, 0.8f)));

        // 13 Armure : 4 pièces, 1 point d'armure chacune ; le set complet est très rare (voulu).
        var arm = new (string id, string nom, float poids, P[] m, Emplacement e)[]
        {
            ("armure_jambieres", "Jambières", 3f, new[] { Cyl(-0.1f, 0.18f, 0, 0.12f, 0.18f, 0.12f, Fer), Cyl(0.1f, 0.18f, 0, 0.12f, 0.18f, 0.12f, Fer) }, Emplacement.Pieds),
            ("armure_gantelets", "Gantelets", 2f, new[] { Cube(-0.12f, 0.1f, 0, 0.14f, 0.2f, 0.14f, Fer), Cube(0.12f, 0.1f, 0, 0.14f, 0.2f, 0.14f, Fer) }, Emplacement.Poignet),
            ("armure_plastron", "Plastron", 4f, new[] { Cube(0, 0.25f, 0, 0.45f, 0.45f, 0.18f, Fer), Cube(0, 0.35f, -0.1f, 0.3f, 0.1f, 0.05f, Acier) }, Emplacement.Cou),
            ("armure_casque", "Casque", 3f, new[] { Sphere(0, 0.2f, 0, 0.38f, 0.32f, 0.38f, Fer), Cube(0, 0.08f, 0, 0.42f, 0.04f, 0.42f, Acier) }, Emplacement.Tete),
        };
        foreach (var a in arm)
        {
            var d = D(a.id, a.nom, BonusCategorie.Defense, a.poids, "+1 armure (annule un coup, rendue à chaque étage). Les 4 pièces : le poids ne ralentit plus",
                a.m, (ItemEffect.Armor, 1));
            d.rarete = 0.5f; d.porte = a.e; l.Add(d);
        }

        // 14 Sacoche de bombes.
        var sacoche = D("sacoche_bombes", "Sacoche de bombes", BonusCategorie.Esquive, 2f, "Lâche une bombe à chaque esquive (ne blesse pas l'autre joueur)",
            new[] { Cube(0, 0.15f, 0, 0.35f, 0.25f, 0.2f, Cuir), Sphere(-0.08f, 0.3f, 0, 0.12f, 0.12f, 0.12f, Noir), Sphere(0.08f, 0.31f, 0, 0.12f, 0.12f, 0.12f, Noir) },
            (ItemEffect.BombOnDodge, 15));
        sacoche.porte = Emplacement.CeintureDroite; sacoche.effetPrefab = "Bombe"; l.Add(sacoche);

        // 15 Lunettes de soleil (pour le style).
        var lunettes = D("lunettes_soleil", "Lunettes de soleil", BonusCategorie.Special, 0.5f, "Aucun effet : pour le style",
            new[] { Cyl(-0.1f, 0.2f, 0, 0.14f, 0.02f, 0.14f, Noir, 90), Cyl(0.1f, 0.2f, 0, 0.14f, 0.02f, 0.14f, Noir, 90), Cube(0, 0.22f, 0, 0.08f, 0.02f, 0.02f, Noir) });
        lunettes.porte = Emplacement.Visage; l.Add(lunettes);

        // 16 Poudre blanche.
        l.Add(D("poudre_blanche", "Poudre blanche", BonusCategorie.Special, 1f, "−20 vie max ; +25 % vitesse d'attaque, +15 % vitesse",
            new[] { Cube(0, 0.08f, 0, 0.25f, 0.12f, 0.2f, Blanc), Cube(0, 0.16f, 0, 0.1f, 0.06f, 0.05f, Blanc) },
            (ItemEffect.MaxHealth, -20), (ItemEffect.AttackSpeed, 0.25f), (ItemEffect.MoveSpeed, 0.15f)));

        // 17 Joyau orbital.
        var joyau = D("joyau_orbital", "Joyau orbital", BonusCategorie.Defense, 2f, "Un joyau tourne autour du lutin : détruit les projectiles, blesse les ennemis",
            new[] { Cyl(0, 0.1f, 0, 0.35f, 0.03f, 0.35f, Acier), Cube(0, 0.22f, 0, 0.18f, 0.18f, 0.18f, new Color(0.4f, 0.9f, 1f), 45, 45, 0) },
            (ItemEffect.Orbital, 8));
        joyau.porte = Emplacement.Poignet; joyau.effetPrefab = "Joyau"; l.Add(joyau);

        // 18 Carotte (cochon).
        var carotte = D("carotte", "Carotte", BonusCategorie.Compagnon, 1f, "Un cochon te suit : à ta mort, tu renais de son corps (1 fois)",
            new[] { Caps(0, 0.15f, 0, 0.12f, 0.25f, 0.12f, new Color(1f, 0.5f, 0.1f), 0, 0, 90), Cube(-0.3f, 0.15f, 0, 0.1f, 0.12f, 0.04f, Vert, 0, 0, 30) },
            (ItemEffect.CompanionPig, 1));
        carotte.effetPrefab = "Cochon"; l.Add(carotte);

        // 19 Cage (hibou).
        var cagePieces = new List<P> { Cyl(0, 0.03f, 0, 0.4f, 0.03f, 0.4f, Or), Cyl(0, 0.5f, 0, 0.4f, 0.03f, 0.4f, Or), Sphere(0, 0.25f, 0, 0.2f, 0.22f, 0.2f, new Color(0.6f, 0.45f, 0.3f)) };
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            cagePieces.Add(Cyl(Mathf.Cos(a) * 0.18f, 0.26f, Mathf.Sin(a) * 0.18f, 0.02f, 0.23f, 0.02f, Or));
        }
        var cage = D("cage_hibou", "Cage", BonusCategorie.Compagnon, 3f, "Un hibou te suit et neutralise de temps en temps les projectiles proches",
            cagePieces.ToArray(), (ItemEffect.CompanionOwl, 1));
        cage.effetPrefab = "Hibou"; l.Add(cage);

        // 20 Gros caillou.
        l.Add(D("gros_caillou", "Gros caillou", BonusCategorie.Special, 5f, "Aucun effet, juste lourd",
            new[] { Sphere(0, 0.22f, 0, 0.6f, 0.45f, 0.5f, new Color(0.45f, 0.45f, 0.45f)), Sphere(0.15f, 0.3f, 0.1f, 0.3f, 0.25f, 0.3f, new Color(0.5f, 0.5f, 0.5f)) }));

        // 21 Couronne de pierre de lune (cumulable : jusqu'à 3 par partie).
        var couronne = D("couronne_lune", "Couronne de pierre de lune", BonusCategorie.Elementaire, 2f, "Les coups gèlent et ralentissent les ennemis (cumulable)",
            new[] { Cyl(0, 0.1f, 0, 0.38f, 0.08f, 0.38f, Acier), Sphere(0, 0.2f, -0.18f, 0.14f, 0.14f, 0.08f, new Color(0.8f, 0.9f, 1f)) },
            (ItemEffect.FrostSlow, 0.25f));
        couronne.max = 3; couronne.porte = Emplacement.Tete; l.Add(couronne);

        return l;
    }

    static P[] Marteau(Color tete) => new[]
    {
        Cyl(0, 0.25f, 0, 0.06f, 0.25f, 0.06f, Bois),
        Cube(0, 0.52f, 0, 0.35f, 0.16f, 0.16f, tete),
    };

    static P[] Etoiles(P[] baseModele)
    {
        var l = new List<P>(baseModele);
        l[1] = Cube(0, 0.52f, 0, 0.35f, 0.16f, 0.16f, Astral);
        l.Add(Cube(-0.1f, 0.6f, -0.08f, 0.05f, 0.05f, 0.05f, Etoile, 45, 45, 0));
        l.Add(Cube(0.08f, 0.5f, -0.08f, 0.05f, 0.05f, 0.05f, Etoile, 45, 45, 0));
        l.Add(Cube(0.15f, 0.58f, 0.08f, 0.05f, 0.05f, 0.05f, Etoile, 45, 45, 0));
        return l.ToArray();
    }

    static P[] Fiole(Color liquide, float k) => new[]
    {
        Sphere(0, 0.15f * k, 0, 0.28f * k, 0.28f * k, 0.28f * k, liquide),
        Cyl(0, 0.33f * k, 0, 0.09f * k, 0.08f * k, 0.09f * k, Verre),
        Cyl(0, 0.43f * k, 0, 0.1f * k, 0.03f * k, 0.1f * k, Bois),
    };

    static P[] Jambonneau(Color viande) => new[]
    {
        Sphere(0, 0.2f, 0, 0.45f, 0.35f, 0.35f, viande),
        Cyl(0.32f, 0.2f, 0, 0.06f, 0.15f, 0.06f, Blanc, 0, 0, 90),
        Sphere(0.46f, 0.2f, 0, 0.1f, 0.1f, 0.1f, Blanc),
    };

    // ---------- Menu ----------

    [MenuItem("Lutins/Créer les objets bonus (provisoires)")]
    public static void BuildAll()
    {
        Dossier(DossierData);
        Dossier(DossierPortes);
        Dossier(DossierMateriaux);
        Dossier("Assets/Resources");

        if (AssetDatabase.LoadAssetAtPath<ReglagesBonus>(ReglagesPath) == null)
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ReglagesBonus>(), ReglagesPath);

        var effets = new Dictionary<string, GameObject>
        {
            { "Cochon", PrefabCochon() },
            { "Hibou", PrefabHibou() },
            { "Joyau", PrefabJoyau() },
            { "Bombe", PrefabBombe() },
        };

        var defs = Definitions();
        var items = new Dictionary<string, ItemData>();
        var portes = new Dictionary<ItemData, (GameObject, Emplacement)>();
        foreach (var d in defs)
        {
            var sol = PrefabModele(DossierPrefabs + "/" + Nom(d.id) + ".prefab", Nom(d.id), d.modele);
            var item = Item(d, sol, d.effetPrefab != null ? effets[d.effetPrefab] : null);
            items[d.id] = item;
            if (d.porte.HasValue) portes[item] = (PrefabPorte(d.id, sol), d.porte.Value);
        }
        // Les objets requis sont reliés une fois tous les ItemData créés.
        foreach (var d in defs)
        {
            if (d.requis == null) continue;
            var item = items[d.id];
            if (item.regles.requis == null) { item.regles.requis = items[d.requis]; EditorUtility.SetDirty(item); }
        }

        var table = AssetDatabase.LoadAssetAtPath<TableDeBonus>(TablePath);
        if (table == null)
        {
            table = ScriptableObject.CreateInstance<TableDeBonus>();
            AssetDatabase.CreateAsset(table, TablePath);
        }
        var liste = new List<ItemData>(table.objets ?? new ItemData[0]);
        foreach (var d in defs) if (!liste.Contains(items[d.id])) liste.Add(items[d.id]);
        table.objets = liste.ToArray();
        EditorUtility.SetDirty(table);

        RemplirCatalogue(portes);
        PreparerLutin();
        AssetDatabase.SaveAssets();
        ConstruireScene(defs, items, table);
        Debug.Log($"Bonus : {defs.Count} objets, modèles provisoires et scène Test_Bonus créés.");
    }

    // ---------- ItemData ----------

    static ItemData Item(Def d, GameObject sol, GameObject effet)
    {
        string path = $"{DossierData}/{Nom(d.id)}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item != null)
        {
            // Déjà créé : on garde les valeurs (peut-être équilibrées à la main), on complète seulement les visuels.
            if (item.modeleAuSol == null) item.modeleAuSol = sol;
            if (item.prefabEffet == null) item.prefabEffet = effet;
            EditorUtility.SetDirty(item);
            return item;
        }

        item = ScriptableObject.CreateInstance<ItemData>();
        item.id = d.id;
        item.displayName = d.nom;
        item.categorie = d.cat;
        item.description = d.description;
        item.weight = d.poids;
        item.consommable = d.consommable;
        var effets = d.effets ?? new (ItemEffect, float)[0];
        if (effets.Length > 0) { item.effect = effets[0].e; item.effectValue = effets[0].v; }
        var autres = new List<ItemModifier>();
        for (int i = 1; i < effets.Length; i++) autres.Add(new ItemModifier { effect = effets[i].e, value = effets[i].v });
        item.autresEffets = autres.ToArray();
        item.modeleAuSol = sol;
        item.prefabEffet = effet;
        item.regles = new RegleDeTirage
        {
            maxParPartie = d.max,
            groupeExclusif = d.groupe,
            seulementSiBlesse = d.siBlesse,
            rarete = d.rarete,
        };
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    // ---------- Prefabs ----------

    // Modèle au sol : formes simples sous une racine vide, posées sur le sol (y = 0).
    static GameObject PrefabModele(string path, string nom, P[] pieces)
    {
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existant != null) return existant;
        var root = new GameObject(nom);
        int i = 0;
        foreach (var p in pieces)
        {
            var go = GameObject.CreatePrimitive(p.t);
            go.name = "Forme " + (++i);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = p.pos;
            go.transform.localScale = p.taille;
            go.transform.localRotation = Quaternion.Euler(p.rot);
            go.GetComponent<Renderer>().sharedMaterial = Materiau(p.c);
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // Modèle porté sur le lutin : contient le prefab au sol, réduit et centré sur l'emplacement.
    static GameObject PrefabPorte(string id, GameObject sol)
    {
        string path = $"{DossierPortes}/{Nom(id)}_Porte.prefab";
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existant != null) return existant;
        var root = new GameObject(Nom(id) + "_Porte");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(sol, root.transform);
        inst.transform.localScale = Vector3.one * 0.45f;
        inst.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject PrefabEffet(string nom, P[] pieces, System.Type composant)
    {
        string path = DossierPrefabs + "/Effets/" + nom + ".prefab";
        Dossier(DossierPrefabs + "/Effets");
        var existant = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existant != null) return existant;
        PrefabModele(path, nom, pieces);
        var root = PrefabUtility.LoadPrefabContents(path);
        root.AddComponent(composant);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject PrefabCochon() => PrefabEffet("Cochon", new[]
    {
        Caps(0, 0.3f, 0, 0.45f, 0.35f, 0.45f, Rose, 90, 0, 0),
        Sphere(0, 0.38f, 0.32f, 0.3f, 0.28f, 0.28f, Rose),
        Cyl(0, 0.36f, 0.47f, 0.12f, 0.03f, 0.1f, new Color(0.9f, 0.4f, 0.55f), 90, 0, 0),
        Cube(-0.1f, 0.54f, 0.3f, 0.07f, 0.1f, 0.04f, Rose, 0, 0, 20),
        Cube(0.1f, 0.54f, 0.3f, 0.07f, 0.1f, 0.04f, Rose, 0, 0, -20),
        Cyl(-0.12f, 0.08f, 0.15f, 0.08f, 0.08f, 0.08f, Rose), Cyl(0.12f, 0.08f, 0.15f, 0.08f, 0.08f, 0.08f, Rose),
        Cyl(-0.12f, 0.08f, -0.15f, 0.08f, 0.08f, 0.08f, Rose), Cyl(0.12f, 0.08f, -0.15f, 0.08f, 0.08f, 0.08f, Rose),
    }, typeof(Cochon));

    static GameObject PrefabHibou() => PrefabEffet("Hibou", new[]
    {
        Sphere(0, 0, 0, 0.35f, 0.4f, 0.32f, new Color(0.6f, 0.45f, 0.3f)),
        Sphere(-0.08f, 0.08f, 0.14f, 0.12f, 0.12f, 0.05f, Etoile), Sphere(0.08f, 0.08f, 0.14f, 0.12f, 0.12f, 0.05f, Etoile),
        Sphere(-0.08f, 0.08f, 0.16f, 0.05f, 0.05f, 0.03f, Noir), Sphere(0.08f, 0.08f, 0.16f, 0.05f, 0.05f, 0.03f, Noir),
        Cube(-0.19f, -0.02f, 0, 0.05f, 0.25f, 0.2f, new Color(0.5f, 0.35f, 0.22f)), Cube(0.19f, -0.02f, 0, 0.05f, 0.25f, 0.2f, new Color(0.5f, 0.35f, 0.22f)),
    }, typeof(Hibou));

    static GameObject PrefabJoyau() => PrefabEffet("Joyau", new[]
    {
        Cube(0, 0, 0, 0.22f, 0.22f, 0.22f, new Color(0.4f, 0.9f, 1f), 45, 0, 45),
    }, typeof(JoyauOrbital));

    static GameObject PrefabBombe() => PrefabEffet("Bombe", new[]
    {
        Sphere(0, 0.15f, 0, 0.3f, 0.3f, 0.3f, Noir),
        Cyl(0, 0.33f, 0, 0.03f, 0.05f, 0.03f, Bois),
    }, typeof(Bombe));

    // ---------- Lutin ----------

    static void RemplirCatalogue(Dictionary<ItemData, (GameObject modele, Emplacement e)> portes)
    {
        var cat = AssetDatabase.LoadAssetAtPath<CatalogueObjetsVisibles>(CataloguePath);
        if (cat == null)
        {
            Dossier("Assets/Settings");
            cat = ScriptableObject.CreateInstance<CatalogueObjetsVisibles>();
            AssetDatabase.CreateAsset(cat, CataloguePath);
        }
        var entrees = new List<CatalogueObjetsVisibles.Entree>(cat.entrees ?? new CatalogueObjetsVisibles.Entree[0]);
        foreach (var kv in portes)
        {
            if (entrees.Exists(e => e != null && e.objet == kv.Key)) continue; // entrée déjà faite (peut-être à la main)
            entrees.Add(new CatalogueObjetsVisibles.Entree { objet = kv.Key, modele = kv.Value.modele, emplacement = kv.Value.e });
        }
        cat.entrees = entrees.ToArray();
        EditorUtility.SetDirty(cat);
    }

    // Ajoute au prefab du lutin le composant LutinBonus et les nouveaux emplacements (sans reconstruire le prefab).
    static void PreparerLutin()
    {
        var root = PrefabUtility.LoadPrefabContents(LutinPrefabPath);
        if (root.GetComponent<LutinBonus>() == null) root.AddComponent<LutinBonus>();

        var objets = root.GetComponent<LutinObjetsVisibles>();
        var visuel = root.transform.Find("Visuel");
        if (objets != null && visuel != null)
        {
            var so = new SerializedObject(objets);
            var points = so.FindProperty("points");
            var nouveaux = new (Emplacement e, Vector3 pos)[]
            {
                (Emplacement.Pieds, new Vector3(0f, -0.58f, 0.05f)),
                (Emplacement.Cou, new Vector3(0f, 0.3f, 0.3f)),
                (Emplacement.Poignet, new Vector3(0.4f, -0.05f, 0.1f)),
                (Emplacement.Visage, new Vector3(0f, 0.3f, 0.34f)),
            };
            foreach (var n in nouveaux)
            {
                bool existe = false;
                for (int i = 0; i < points.arraySize; i++)
                    if (points.GetArrayElementAtIndex(i).FindPropertyRelative("emplacement").enumValueIndex == (int)n.e) existe = true;
                if (existe) continue;
                var ancre = new GameObject("Emplacement_" + n.e).transform;
                ancre.SetParent(visuel, false);
                ancre.localPosition = n.pos;
                points.arraySize++;
                var p = points.GetArrayElementAtIndex(points.arraySize - 1);
                p.FindPropertyRelative("emplacement").enumValueIndex = (int)n.e;
                p.FindPropertyRelative("ancre").objectReferenceValue = ancre;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        PrefabUtility.SaveAsPrefabAsset(root, LutinPrefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ---------- Scène de test ----------

    static void ConstruireScene(List<Def> defs, Dictionary<string, ItemData> items, TableDeBonus table)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // La nouvelle scène décharge les assets en mémoire : on recharge les objets et la table.
        table = AssetDatabase.LoadAssetAtPath<TableDeBonus>(TablePath);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.2f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<LutinCamera>();
        camGo.transform.SetPositionAndRotation(new Vector3(-12f, 14f, -12f), Quaternion.Euler(40f, 45f, 0f));

        var niveau = new GameObject("Niveau").transform;
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sol.name = "Sol";
        sol.transform.SetParent(niveau, false);
        sol.transform.localPosition = new Vector3(0f, -0.5f, 4f);
        sol.transform.localScale = new Vector3(30f, 1f, 30f);
        sol.GetComponent<Renderer>().sharedMaterial = Materiau(new Color(0.35f, 0.45f, 0.35f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f;
            var mur = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mur.name = "Mur";
            mur.transform.SetParent(niveau, false);
            mur.transform.localPosition = new Vector3(0f, 0f, 4f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.5f, 15f);
            mur.transform.localRotation = Quaternion.Euler(0f, a, 0f);
            mur.transform.localScale = new Vector3(30f, 1f, 1f);
            mur.GetComponent<Renderer>().sharedMaterial = Materiau(new Color(0.5f, 0.5f, 0.55f));
        }

        var depart = new GameObject("Depart").transform;
        depart.position = new Vector3(0f, 0.1f, -6f);
        var manager = new GameObject("LutinsManager").AddComponent<LutinsManager>();
        Champ(manager, "lutinPrefab", AssetDatabase.LoadAssetAtPath<PlayerStats>(LutinPrefabPath));
        Champ(manager, "settings", AssetDatabase.LoadAssetAtPath<LutinSettings>("Assets/Settings/LutinSettings.asset"));
        Champ(manager, "spawnPoint", depart);
        var so = new SerializedObject(manager);
        var mats = so.FindProperty("playerMaterials");
        mats.arraySize = 2;
        mats.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player1.mat");
        mats.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Player2.mat");
        so.ApplyModifiedPropertiesWithoutUndo();

        // Tous les objets bonus, en grille, avec leur nom au-dessus (hors salle : ils se ramassent tout de suite).
        var objetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/ObjetAuSol.prefab");
        var vitrine = new GameObject("Vitrine des bonus").transform;
        var rotationTexte = Quaternion.Euler(40f, 45f, 0f);
        const int colonnes = 7;
        for (int i = 0; i < defs.Count; i++)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>($"{DossierData}/{Nom(defs[i].id)}.asset");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(objetPrefab, vitrine);
            go.name = "Bonus " + item.displayName;
            go.transform.position = new Vector3(-7.5f + (i % colonnes) * 2.5f, 0f, -2f + (i / colonnes) * 2.5f);
            Champ(go.GetComponent<ObjetAuSol>(), "objet", item);
            Etiquette(go.transform, item.displayName, rotationTexte);
        }

        // Objet tiré au sort dans la table (règles de tirage).
        var aleatoire = (GameObject)PrefabUtility.InstantiatePrefab(objetPrefab, vitrine);
        aleatoire.name = "Bonus aléatoire";
        aleatoire.transform.position = new Vector3(3f, 0f, -6f);
        Champ(aleatoire.GetComponent<ObjetAuSol>(), "tirageAleatoire", table);
        Etiquette(aleatoire.transform, "Tirage aléatoire", rotationTexte);

        var tests = new GameObject("Tests");
        tests.AddComponent<LutinTestPanel>();
        var panneau = tests.AddComponent<BonusTestPanel>();
        Champ(panneau, "ennemiCorpsACorps", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Ennemi_CorpsACorps.prefab"));
        Champ(panneau, "ennemiDistance", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Monde/Ennemi_Distance.prefab"));
        Champ(panneau, "objetAuSol", objetPrefab);
        Champ(panneau, "table", table);

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void Etiquette(Transform parent, string texte, Quaternion rotation)
    {
        var go = new GameObject("Nom");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        go.transform.rotation = rotation;
        var t = go.AddComponent<TextMeshPro>();
        t.text = texte;
        t.fontSize = 2.2f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.95f, 0.8f);
        t.rectTransform.sizeDelta = new Vector2(2.4f, 0.8f);
    }

    // ---------- Utilitaires ----------

    static string Nom(string id)
    {
        var mots = id.Split('_');
        for (int i = 0; i < mots.Length; i++) mots[i] = char.ToUpperInvariant(mots[i][0]) + mots[i].Substring(1);
        return string.Join("", mots);
    }

    static Material Materiau(Color c)
    {
        string path = DossierMateriaux + "/Provisoire_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Standard")) { color = c };
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void Champ(Object cible, string champ, Object valeur)
    {
        var so = new SerializedObject(cible);
        var prop = so.FindProperty(champ);
        if (prop == null) { Debug.LogError($"Champ {champ} introuvable sur {cible}"); return; }
        prop.objectReferenceValue = valeur;
        so.ApplyModifiedPropertiesWithoutUndo();
        // Instance de prefab dans la scène : la modification doit être enregistrée comme « override ».
        if (PrefabUtility.IsPartOfPrefabInstance(cible)) PrefabUtility.RecordPrefabInstancePropertyModifications(cible);
    }

    static void Dossier(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        Dossier(path.Substring(0, slash));
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
