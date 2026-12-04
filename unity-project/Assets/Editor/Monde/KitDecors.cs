using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Kit de décors modulaire de la créa (fiche « Kit de décors modulaire ») : matériaux des pièces d'un étage
// à partir de ses textures, quand elles existent. Sinon : null, et le constructeur garde ses couleurs provisoires.
// - Textures : Assets/Textures/Decors/Etage{n}/E{n}_Sol_A.png, E{n}_Mur_A.png, E{n}_MurBas_A.png, E{n}_Barriere.png,
//   E{n}_Marche.png, E{n}_Bord.png (256 px par unité : une dalle de sol de 512 px couvre 2 × 2 unités).
// - Variantes : E{n}_Sol_B … E{n}_Sol_F, E{n}_Barriere_B, etc. Elles alternent d'une pièce à l'autre
//   (deux murs voisins ne sont jamais identiques), selon les règles du LISEZMOI de chaque étage (_Apercu~).
// - Les pièces sont des cubes étirés : la répétition (tiling) suit leur taille, d'où un matériau par taille,
//   rangé dans Assets/Materials/Monde/Kit (régénéré à chaque construction).
// - Les barrières sont des PNG transparents : matériau Standard en mode Cutout, ou Fade pour une lueur
//   semi-transparente (barrière laser de l'étage 3).
public static class KitDecors
{
    const string DossierTextures = "Assets/Textures/Decors";
    const string DossierMateriaux = "Assets/Materials/Monde/Kit";

    // Teinte multipliée à tout le kit d'un étage, pour l'accorder à la lumière du jeu.
    // Étage 4 : le marbre clair paraissait presque blanc sous la lumière de la tour ; un peu plus sombre et
    // un peu plus lavande, il retrouve les couleurs de l'aperçu de la créa.
    static Color Luminosite(int etage) => etage == 4 ? new Color(0.8f, 0.77f, 0.9f) : Color.white;

    // ---------- Règles de placement (LISEZMOI de la créa) ----------

    // Sols de remplissage, un par salle, dans l'ordre des salles.
    // Étages 2 et 3 : A partout (un peu de B mélangé case par case). Étage 4 : A, B et D (marbre uni).
    static readonly Dictionary<int, string[]> Remplissage = new Dictionary<int, string[]>
    {
        { 2, new[] { "Sol_A" } },
        { 3, new[] { "Sol_A" } },
        { 4, new[] { "Sol_A", "Sol_B", "Sol_D" } },
    };

    // Sols mélangés case par case dans le remplissage, et part des cases concernées.
    static readonly Dictionary<int, (string[] sols, double part)> Melange = new Dictionary<int, (string[], double)>
    {
        { 2, (new[] { "Sol_B" }, 0.25) },
        { 3, (new[] { "Sol_B" }, 0.25) },
        { 4, (new[] { "Sol_A", "Sol_B", "Sol_D" }, 0.4) },
    };

    // Familles de murs hauts : un mur prend toutes ses variantes dans une même famille.
    // Étage 2 : côté maison (A, C, F) deux fois sur trois, côté mine (B, D, E) sinon.
    static readonly Dictionary<int, string[][]> FamillesDeMurs = new Dictionary<int, string[][]>
    {
        { 2, new[] { new[] { "Mur_A", "Mur_C", "Mur_F" }, new[] { "Mur_A", "Mur_C", "Mur_F" }, new[] { "Mur_B", "Mur_D", "Mur_E" } } },
    };

    // Barrières semi-transparentes (matériau Fade au lieu de Cutout).
    static readonly HashSet<string> Translucides = new HashSet<string> { "E3_Barriere_C" };

    // Dalle posée par-dessus le sol d'une salle : pièce du kit et position locale de son centre (unités).
    public struct DalleDecor
    {
        public Material materiau;
        public Vector2 position;
        public bool auDessus; // posée un peu plus haut (grande étoile, qui chevauche quatre cases)
        public bool tournee;  // tournée de 90° (rails dans l'autre sens)
    }

    // Dalles décoratives d'une salle de côté « taille » (pièces uniques ou par plaques, d'après le LISEZMOI).
    // Étage 3 : la trappe (F) au centre, une flaque (E) ailleurs, et une plaque de lianes (C) une salle sur deux.
    // Étage 4 : la grande étoile (C) au centre, et une ou deux dalles fendues (E).
    // Étage 2 : le tapis rond (C) au centre ; une salle sur deux, un coin de galerie de mine en terre battue (F)
    // traversé par une voie de rails (E), et une ou deux dalles de plancher arraché (D) pour la transition.
    // (Maquette de la créa : la pièce unique du centre chevauche les quatre cases du milieu.)
    public static List<DalleDecor> DallesDeSalle(int etage, int salle, float taille)
    {
        var dalles = new List<DalleDecor>();
        int cases = Mathf.FloorToInt(taille / 2f);
        if (cases < 3) return dalles;
        var hasard = new System.Random(etage * 1000 + salle);
        var prises = new HashSet<Vector2Int>();
        Vector2 Centre(Vector2Int c) => new Vector2(-taille * 0.5f + 1f + 2f * c.x, -taille * 0.5f + 1f + 2f * c.y);

        // Une case libre au hasard, hors du centre (où se tiennent ennemis, objets et marchand).
        Vector2Int CaseLibre()
        {
            for (int essai = 0; essai < 50; essai++)
            {
                var c = new Vector2Int(hasard.Next(cases), hasard.Next(cases));
                bool auCentre = Mathf.Abs(c.x - (cases - 1) * 0.5f) < 1.5f && Mathf.Abs(c.y - (cases - 1) * 0.5f) < 1.5f;
                if (!auCentre && !prises.Contains(c)) return c;
            }
            return new Vector2Int(0, 0);
        }
        void Poser(string piece, Vector2Int c, bool tournee = false)
        {
            var m = Materiau(etage, piece, 1f, 1f);
            if (m == null) return;
            prises.Add(c);
            dalles.Add(new DalleDecor { materiau = m, position = Centre(c), tournee = tournee });
        }

        // Pièce unique au centre de la salle, posée un peu plus haut ; les quatre cases dessous restent au sol de base.
        void PoserAuCentre(string piece)
        {
            var m = Materiau(etage, piece, 1f, 1f);
            if (m == null) return;
            dalles.Add(new DalleDecor { materiau = m, position = Vector2.zero, auDessus = true });
            int mi = cases / 2;
            prises.Add(new Vector2Int(mi - 1, mi - 1)); prises.Add(new Vector2Int(mi, mi - 1));
            prises.Add(new Vector2Int(mi - 1, mi)); prises.Add(new Vector2Int(mi, mi));
        }

        if (etage == 2)
        {
            PoserAuCentre("Sol_C");
            if (salle % 2 == 1)
            {
                // Galerie : bande de 2 × 3 cases le long d'un bord, rails sur la rangée intérieure, dans la longueur.
                bool lelongDeX = hasard.Next(2) == 0;        // bande le long d'un mur parallèle à X, sinon à Z
                int bord = hasard.Next(2) == 0 ? 0 : cases - 2; // côté de la salle
                int debut = hasard.Next(cases - 2);
                int rails = bord == 0 ? 1 : 0;               // rangée intérieure de la bande
                Vector2Int Case(int u, int v) => lelongDeX ? new Vector2Int(u, v) : new Vector2Int(v, u);
                for (int u = debut; u < debut + 3; u++)
                    for (int v = 0; v < 2; v++)
                        Poser(v == rails ? "Sol_E" : "Sol_F", Case(u, bord + v), lelongDeX);
                // Plancher arraché contre la galerie, au bout de la voie.
                int bout = debut + 3 < cases ? debut + 3 : debut - 1;
                var transition = Case(bout, bord + rails);
                if (!prises.Contains(transition)) Poser("Sol_D", transition);
                if (hasard.Next(2) == 0)
                {
                    var autre = Case(bout, bord + 1 - rails);
                    if (!prises.Contains(autre)) Poser("Sol_D", autre);
                }
            }
        }
        else if (etage == 3)
        {
            PoserAuCentre("Sol_F");
            Poser("Sol_E", CaseLibre());
            for (int k = 0; k < 1 + hasard.Next(2); k++) Poser("Sol_D", CaseLibre()); // tôles cassées
            if (salle % 2 == 1)
            {
                // Plaque de lianes : deux ou trois cases voisines.
                var c = CaseLibre();
                Poser("Sol_C", c);
                var dir = hasard.Next(2) == 0 ? Vector2Int.right : Vector2Int.up;
                for (int k = 1; k <= 1 + hasard.Next(2); k++)
                {
                    var v = c + dir * k;
                    if (v.x < cases && v.y < cases && !prises.Contains(v)) Poser("Sol_C", v);
                }
            }
        }
        else if (etage == 4)
        {
            PoserAuCentre("Sol_C");
            for (int k = 0; k < 1 + hasard.Next(2); k++) Poser("Sol_E", CaseLibre());
        }

        // Mélange des sols de remplissage case par case, pour casser la répétition (règle Melange).
        string base_ = SolDeSalle(etage, salle);
        var autres = new List<string>();
        double part = 0.3;
        if (Melange.TryGetValue(etage, out var melange))
        {
            foreach (var p in melange.sols) if (p != base_ && Existe(etage, p)) autres.Add(p);
            part = melange.part;
        }
        else foreach (var p in new[] { "Sol_A", "Sol_B" }) if (p != base_ && Existe(etage, p)) autres.Add(p);
        if (autres.Count > 0)
            for (int x = 0; x < cases; x++)
                for (int y = 0; y < cases; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (prises.Contains(c) || hasard.NextDouble() >= part) continue;
                    Poser(autres[hasard.Next(autres.Count)], c);
                }
        return dalles;
    }

    // ---------- Pièces ----------

    // Vrai si l'étage a son kit (au moins le sol et le mur).
    public static bool Existe(int etage) => Texture(etage, "Sol_A") != null && Texture(etage, "Mur_A") != null;

    // Sol de largeur × profondeur unités (vu du dessus). salle : numéro de la salle (sol de remplissage
    // choisi d'après les règles de l'étage) ; -1 : sol simple (palier de départ).
    public static Material Sol(int etage, float largeur, float profondeur, int salle = -1) =>
        Materiau(etage, salle >= 0 ? SolDeSalle(etage, salle) : "Sol_A", largeur / 2f, profondeur / 2f);

    // Sols de remplissage présents pour cet étage (règle du LISEZMOI, sinon A et B).
    static List<string> SolsDeRemplissage(int etage)
    {
        var liste = new List<string>();
        var regle = Remplissage.TryGetValue(etage, out var r) ? r : new[] { "Sol_A", "Sol_B" };
        foreach (var p in regle) if (Existe(etage, p) && !liste.Contains(p)) liste.Add(p);
        return liste;
    }

    static string SolDeSalle(int etage, int salle)
    {
        if (!Remplissage.TryGetValue(etage, out var regle)) regle = new[] { "Sol_A", "Sol_B" };
        var liste = new List<string>();
        foreach (var p in regle) if (Existe(etage, p)) liste.Add(p);
        return liste.Count > 0 ? liste[salle % liste.Count] : "Sol_A";
    }

    // Segments d'un mur de « longueur » unités : un segment par texture (2 unités environ), chacun sa variante,
    // tirées au hasard sans deux segments voisins identiques. La variante A (la plus sobre) revient plus souvent,
    // pour que les motifs (vitrail, engrenages, labo…) restent des accents.
    public static List<Material> SegmentsDeMur(int etage, float longueur, bool haut, int graine)
    {
        var segments = new List<Material>();
        var liste = Variantes(etage, haut ? "Mur" : "MurBas");
        if (liste.Count == 0) return segments;
        int n = Mathf.Max(1, Mathf.RoundToInt(longueur / 2f));
        var hasard = new System.Random(etage * 7919 + graine * 31 + (haut ? 1 : 0));
        if (haut && FamillesDeMurs.TryGetValue(etage, out var familles))
        {
            var famille = new List<string>();
            foreach (var p in familles[hasard.Next(familles.Length)]) if (liste.Contains(p)) famille.Add(p);
            if (famille.Count > 0) liste = famille;
        }
        string precedent = null;
        for (int k = 0; k < n; k++)
        {
            string piece;
            int essais = 0;
            do
            {
                // Poids : le mur A (le plus sobre) compte triple pour les murs hauts ; les murs bas se mélangent librement.
                int total = liste.Count + (haut && liste[0] == "Mur_A" ? 2 : 0);
                int t = hasard.Next(total);
                piece = t < liste.Count ? liste[t] : liste[0];
            } while (piece == precedent && liste.Count > 1 && ++essais < 20);
            precedent = piece;
            segments.Add(Materiau(etage, piece, 1f, 1f));
        }
        return segments;
    }

    // Mur haut (3) ou bas (1) de « longueur » unités, texture vue de face. numero : rang du mur dans
    // l'étage, pour alterner les variantes (deux murs consécutifs ne sont jamais identiques).
    public static Material Mur(int etage, float longueur, bool haut, int numero = 0) =>
        Materiau(etage, Choisir(etage, haut ? "Mur" : "MurBas", numero), longueur / 2f, 1f);

    // Barrière d'un passage (1,6 × 1) : une texture entière, trous découpés. numero : variante (toutes mélangées).
    // teinte : porte du boss (toujours la barrière de base, teintée).
    public static Material Barriere(int etage, int numero = 0, Color? teinte = null) =>
        Materiau(etage, teinte.HasValue ? Choisir(etage, "Barriere", 0) : Choisir(etage, "Barriere", numero), 1f, 1f, teinte);

    // Marche de « hauteur » : la face avant (2 × 0,25 par texture) se répète sur la hauteur.
    public static Material Marche(int etage, float hauteur, int numero = 0) => Materiau(etage, Choisir(etage, "Marche", numero), 1f, hauteur / 0.25f);

    // Plateforme de l'escalier (2 × 2 × 1) : reprend le sol.
    public static Material Plateforme(int etage) => Materiau(etage, "Sol_A", 1f, 1f);

    // Rambarde ou bord (texture 2 × 0,5).
    public static Material Bord(int etage, float longueur, float hauteur, int numero = 0) =>
        Materiau(etage, Choisir(etage, "Bord", numero), longueur / 2f, hauteur / 0.5f);

    // Pilier (texture 0,5 × 3) de « hauteur » unités. numero : variante (toutes mélangées).
    public static Material Pilier(int etage, float hauteur, int numero = 0)
    {
        var liste = Variantes(etage, "Pilier");
        if (liste.Count == 0) return null;
        return Materiau(etage, liste[((numero % liste.Count) + liste.Count) % liste.Count], 1f, hauteur / 3f);
    }

    // Dessus des murs : couleur unie prise au haut de la texture du mur (bande du chaperon), sinon null.
    public static Color? CouleurChaperon(int etage)
    {
        var t = Texture(etage, "Mur_A");
        if (t == null) return null;
        return Pixel(t, 0.5f, 0.97f) * Luminosite(etage);
    }

    // ---------- Variantes ----------

    // Variantes présentes d'une pièce : « Mur_A, Mur_B… » ou « Marche, Marche_B… ».
    static List<string> Variantes(int etage, string piece)
    {
        var liste = new List<string>();
        if (Existe(etage, piece + "_A")) liste.Add(piece + "_A");
        else if (Existe(etage, piece)) liste.Add(piece);
        else return liste;
        for (char c = 'B'; c <= 'Z'; c++)
        {
            if (!Existe(etage, piece + "_" + c)) break;
            liste.Add(piece + "_" + c);
        }
        return liste;
    }

    static string Choisir(int etage, string piece, int numero)
    {
        var liste = Variantes(etage, piece);
        if (liste.Count == 0) return piece;
        return liste[((numero % liste.Count) + liste.Count) % liste.Count];
    }

    static bool Existe(int etage, string piece) => AssetImporter.GetAtPath(Chemin(etage, piece)) != null;

    static string Chemin(int etage, string piece) => $"{DossierTextures}/Etage{etage}/E{etage}_{piece}.png";

    // ---------- Fabrication ----------

    const string CheminCube = "Assets/Materials/Monde/Kit/CubeKit.asset";

    // Cube de côté 1 dont les quatre faces latérales ont la texture à l'endroit (haut de l'image en haut,
    // gauche à gauche vu de l'extérieur). Dessus : u selon X, v selon Z. Enregistré dans le dossier du kit.
    public static Mesh CubeKit()
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(CheminCube);
        if (mesh != null) return mesh;
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
        if (!AssetDatabase.IsValidFolder(DossierMateriaux)) AssetDatabase.CreateFolder("Assets/Materials/Monde", "Kit");

        const float d = 0.5f;
        // Chaque face : bas-gauche, bas-droite, haut-droite, haut-gauche, vus de l'extérieur.
        var faces = new[]
        {
            new[] { new Vector3(-d, -d, -d), new Vector3(d, -d, -d), new Vector3(d, d, -d), new Vector3(-d, d, -d) }, // -Z
            new[] { new Vector3(d, -d, d), new Vector3(-d, -d, d), new Vector3(-d, d, d), new Vector3(d, d, d) },     // +Z
            new[] { new Vector3(d, -d, -d), new Vector3(d, -d, d), new Vector3(d, d, d), new Vector3(d, d, -d) },     // +X
            new[] { new Vector3(-d, -d, d), new Vector3(-d, -d, -d), new Vector3(-d, d, -d), new Vector3(-d, d, d) }, // -X
            new[] { new Vector3(-d, d, -d), new Vector3(d, d, -d), new Vector3(d, d, d), new Vector3(-d, d, d) },     // +Y
            new[] { new Vector3(-d, -d, d), new Vector3(d, -d, d), new Vector3(d, -d, -d), new Vector3(-d, -d, -d) }, // -Y
        };
        var sommets = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        foreach (var f in faces)
        {
            int i = sommets.Count;
            sommets.AddRange(f);
            uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(0f, 1f));
            triangles.AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
        }
        mesh = new Mesh { name = "CubeKit" };
        mesh.SetVertices(sommets);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, CheminCube);
        return mesh;
    }

    static Material Materiau(int etage, string piece, float repetX, float repetY, Color? teinte = null)
    {
        var tex = Texture(etage, piece);
        if (tex == null) return null;
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Monde")) AssetDatabase.CreateFolder("Assets/Materials", "Monde");
        if (!AssetDatabase.IsValidFolder(DossierMateriaux)) AssetDatabase.CreateFolder("Assets/Materials/Monde", "Kit");

        string suffixe = $"{Arrondi(repetX)}x{Arrondi(repetY)}" + (teinte.HasValue ? "_" + ColorUtility.ToHtmlStringRGB(teinte.Value) : "");
        string chemin = $"{DossierMateriaux}/E{etage}_{piece}_{suffixe}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        mat.mainTexture = tex;
        mat.mainTextureScale = new Vector2(repetX, repetY);
        mat.color = (teinte ?? Color.white) * Luminosite(etage);
        mat.SetFloat("_Glossiness", 0.15f); // marbre, pierre, métal peint : peu de reflets
        if (piece.StartsWith("Barriere"))
        {
            if (Translucides.Contains($"E{etage}_{piece}")) ModeFade(mat);
            else ModeCutout(mat);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Mode Cutout du shader Standard : trous nets.
    static void ModeCutout(Material mat)
    {
        mat.SetFloat("_Mode", 1f);
        mat.SetFloat("_Cutoff", 0.5f);
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        mat.SetInt("_ZWrite", 1);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
    }

    // Mode Fade du shader Standard : lueur semi-transparente.
    static void ModeFade(Material mat)
    {
        mat.SetFloat("_Mode", 2f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }

    static string Arrondi(float v) => (Mathf.Round(v * 100f) / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');

    // Texture d'une pièce, avec les réglages d'import attendus (répétée, transparence pour les barrières).
    static Texture2D Texture(int etage, string piece)
    {
        string chemin = Chemin(etage, piece);
        var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (imp == null) return null;
        bool alpha = piece.StartsWith("Barriere");
        if (imp.wrapMode != TextureWrapMode.Repeat || imp.alphaIsTransparency != alpha || imp.isReadable != (piece == "Mur_A"))
        {
            imp.textureType = TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.alphaIsTransparency = alpha;
            imp.isReadable = piece == "Mur_A"; // pour lire la couleur du chaperon
            imp.anisoLevel = 4; // sols vus de biais
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    static Color Pixel(Texture2D t, float u, float v)
    {
        try { return t.GetPixelBilinear(u, v); }
        catch (System.Exception) { return new Color(0.65f, 0.6f, 0.85f); }
    }
}
