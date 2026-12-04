using UnityEditor;
using UnityEngine;

// Kit de décors modulaire de la créa (fiche « Kit de décors modulaire ») : matériaux des pièces d'un étage
// à partir de ses textures, quand elles existent. Sinon : null, et le constructeur garde ses couleurs provisoires.
// - Textures : Assets/Textures/Decors/Etage{n}/E{n}_Sol_A.png, E{n}_Mur_A.png, E{n}_MurBas_A.png, E{n}_Barriere.png,
//   E{n}_Marche.png, E{n}_Bord.png (256 px par unité : une dalle de sol de 512 px couvre 2 × 2 unités).
// - Les pièces sont des cubes étirés : la répétition (tiling) suit leur taille, d'où un matériau par taille,
//   rangé dans Assets/Materials/Monde/Kit (régénéré à chaque construction).
// - La barrière est le seul PNG transparent : matériau Standard en mode Cutout.
public static class KitDecors
{
    const string DossierTextures = "Assets/Textures/Decors";
    const string DossierMateriaux = "Assets/Materials/Monde/Kit";
    const float PixelsParUnite = 256f;

    // Teinte multipliée à tout le kit d'un étage, pour l'accorder à la lumière du jeu.
    // Étage 4 : le marbre clair paraissait presque blanc sous la lumière de la tour ; un peu plus sombre et
    // un peu plus lavande, il retrouve les couleurs de l'aperçu de la créa.
    static Color Luminosite(int etage) => etage == 4 ? new Color(0.8f, 0.77f, 0.9f) : Color.white;

    // Vrai si l'étage a son kit (au moins le sol et le mur).
    public static bool Existe(int etage) => Texture(etage, "Sol_A") != null && Texture(etage, "Mur_A") != null;

    // Sol de largeur × profondeur unités (vu du dessus). variante : E{n}_Sol_B s'il existe (une salle sur deux).
    public static Material Sol(int etage, float largeur, float profondeur, bool variante = false) =>
        Materiau(etage, Variante(etage, "Sol", variante), largeur / 2f, profondeur / 2f);

    // Mur haut (3) ou bas (1) de « longueur » unités, texture vue de face.
    // variante : E{n}_Mur_B s'il existe.
    public static Material Mur(int etage, float longueur, bool haut, bool variante = false) =>
        haut ? Materiau(etage, Variante(etage, "Mur", variante), longueur / 2f, 1f) : Materiau(etage, "MurBas_A", longueur / 2f, 1f);

    static string Variante(int etage, string piece, bool variante) =>
        variante && AssetImporter.GetAtPath($"{DossierTextures}/Etage{etage}/E{etage}_{piece}_B.png") != null ? piece + "_B" : piece + "_A";

    // Barrière d'un passage (1,6 × 1) : une texture entière, trous découpés. teinte : porte du boss.
    public static Material Barriere(int etage, Color? teinte = null) =>
        Materiau(etage, "Barriere", 1f, 1f, true, teinte);

    // Marche de « hauteur » : la face avant (2 × 0,25 par texture) se répète sur la hauteur.
    public static Material Marche(int etage, float hauteur) => Materiau(etage, "Marche", 1f, hauteur / 0.25f);

    // Plateforme de l'escalier (2 × 2 × 1) : reprend le sol.
    public static Material Plateforme(int etage) => Materiau(etage, "Sol_A", 1f, 1f);

    // Rambarde ou bord (texture 2 × 0,5).
    public static Material Bord(int etage, float longueur, float hauteur) => Materiau(etage, "Bord", longueur / 2f, hauteur / 0.5f);

    // Dessus des murs : couleur unie prise au haut de la texture du mur (bande du chaperon), sinon null.
    public static Color? CouleurChaperon(int etage)
    {
        var t = Texture(etage, "Mur_A");
        if (t == null) return null;
        return Pixel(t, 0.5f, 0.97f) * Luminosite(etage);
    }

    // ---------- Fabrication ----------

    static Material Materiau(int etage, string piece, float repetX, float repetY, bool decoupe = false, Color? teinte = null)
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
        mat.SetFloat("_Glossiness", 0.15f); // marbre, pierre, bois : peu de reflets
        if (decoupe)
        {
            // Mode Cutout du shader Standard.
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
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static string Arrondi(float v) => (Mathf.Round(v * 100f) / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');

    // Texture d'une pièce, avec les réglages d'import attendus (répétée, transparence pour la barrière).
    static Texture2D Texture(int etage, string piece)
    {
        string chemin = $"{DossierTextures}/Etage{etage}/E{etage}_{piece}.png";
        var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (imp == null) return null;
        bool alpha = piece == "Barriere";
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
