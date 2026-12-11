using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// OUTIL DE TEST : en mode Play, régénère l'étage avec plusieurs seeds et vérifie chaque plan :
// pas de chevauchement entre zones (salles, couloirs), 10 salles + boss, marchand, portes de chaque salle.
// Menu : Monde > Vérifier la génération de l'étage (en Play). Résultat dans la console.
// Version douce (PC peu puissants, carte graphique intégrée) : une seed par image, l'étage précédent est vraiment
// détruit avant le suivant et la mémoire est libérée toutes les 5 seeds (en une seule image, 30 étages restaient en
// mémoire et la carte graphique saturait : Unity plantait). Le second menu vérifie les étages 1 et 2 à la suite.
public static class VerifierGeneration
{
    const string Etage1 = "Assets/Data/Salles/BanqueSalles_Etage1.asset";
    const string Etage2 = "Assets/Data/Salles/BanqueSalles_Etage2.asset";

    [MenuItem("Monde/Vérifier la génération de l'étage (en Play)")]
    public static void Menu() => Lancer(30, null);

    [MenuItem("Monde/Vérifier la génération des étages 1 et 2 (en Play)")]
    public static void MenuDeux() => Lancer(30, new[] { Etage1, Etage2 });

    // ---------- Vérification progressive ----------
    static GenerateurEtage gen;
    static BanqueSalles banqueDeDepart;
    static string[] banques;
    static int indexBanque, k, erreurs, seedDeDepart, nombre, attente;
    static StringBuilder rapport;
    static readonly System.Reflection.FieldInfo ChampBanque =
        typeof(GenerateurEtage).GetField("banque", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    public static bool EnCours => gen != null;

    public static void Lancer(int nombreDeSeeds, string[] cheminsBanques)
    {
        if (!Application.isPlaying) { Debug.Log("À lancer en mode Play (scène Demo_Etage1)."); return; }
        if (EnCours) { Debug.Log("Vérification déjà en cours."); return; }
        gen = Object.FindFirstObjectByType<GenerateurEtage>();
        if (gen == null) { Debug.Log("Pas de GenerateurEtage dans la scène."); return; }
        banqueDeDepart = gen.Banque;
        seedDeDepart = gen.Seed;
        banques = cheminsBanques;
        nombre = nombreDeSeeds;
        indexBanque = 0; k = 0; erreurs = 0; attente = 0;
        rapport = new StringBuilder();
        if (!ChoisirBanque()) { Arreter(); return; }
        EditorApplication.update += Pas;
    }

    static bool ChoisirBanque()
    {
        if (banques == null) { rapport.AppendLine($"— {gen.Banque.name}"); return true; }
        var b = AssetDatabase.LoadAssetAtPath<BanqueSalles>(banques[indexBanque]);
        if (b == null) { Debug.LogWarning("Banque absente : " + banques[indexBanque]); return false; }
        ChampBanque.SetValue(gen, b);
        rapport.AppendLine($"— {b.name}");
        return true;
    }

    static void Pas()
    {
        if (!Application.isPlaying || gen == null) { Arreter(); return; }
        if (attente-- > 0) return;                       // laisse Unity détruire l'étage précédent
        int seed = k == 0 ? seedDeDepart : 1000 + k * 7777;
        var t0 = Time.realtimeSinceStartup;
        gen.Generer(seed);
        float ms = (Time.realtimeSinceStartup - t0) * 1000f;
        var probleme = Probleme(gen);
        if (probleme != null) { erreurs++; rapport.AppendLine($"seed {seed} : ÉCHEC — {probleme}"); }
        else if (k < 3) rapport.AppendLine($"seed {seed} : ok ({gen.Zones.Count} zones, {ms:0} ms)");
        k++;
        attente = 1;
        if (k % 5 == 0) { Resources.UnloadUnusedAssets(); System.GC.Collect(); attente = 3; }
        if (k < nombre) return;
        k = 0;
        indexBanque++;
        if (banques != null && indexBanque < banques.Length && ChoisirBanque()) return;
        Arreter();
    }

    static void Arreter()
    {
        EditorApplication.update -= Pas;
        if (gen != null)
        {
            int n = banques != null ? banques.Length : 1;
            ChampBanque.SetValue(gen, banqueDeDepart);
            if (Application.isPlaying) gen.Generer(seedDeDepart);
            Resources.UnloadUnusedAssets();
            Debug.Log($"Vérification de {nombre} seeds x {n} étage(s) : {erreurs} échec(s).\n" + rapport);
        }
        gen = null;
    }

    // Version d'origine (tout dans la même image) : réservée aux PC puissants.

    public static string Verifier(int nombreDeSeeds)
    {
        if (!Application.isPlaying) return "À lancer en mode Play (scène Demo_Etage1).";
        var g = Object.FindFirstObjectByType<GenerateurEtage>();
        if (g == null) return "Pas de GenerateurEtage dans la scène.";
        int seedDeDepart = g.Seed;
        var rapport = new StringBuilder();
        int erreurs = 0;
        for (int k = 0; k < nombreDeSeeds; k++)
        {
            int seed = k == 0 ? seedDeDepart : 1000 + k * 7777;
            var t0 = Time.realtimeSinceStartup;
            g.Generer(seed);
            float ms = (Time.realtimeSinceStartup - t0) * 1000f;
            var probleme = Probleme(g);
            if (probleme != null) { erreurs++; rapport.AppendLine($"seed {seed} : ÉCHEC — {probleme}"); }
            else if (k < 5) rapport.AppendLine($"seed {seed} : ok ({g.Zones.Count} zones, {ms:0} ms)");
        }
        g.Generer(seedDeDepart);
        rapport.Insert(0, $"Vérification de {nombreDeSeeds} seeds : {erreurs} échec(s).\n");
        return rapport.ToString();
    }

    static string Probleme(GenerateurEtage g)
    {
        var etage = g.GetComponent<Etage>();
        if (!g.Genere) return "pas généré";
        if (etage.Salles.Count != g.Banque.nombreATirer + 1) return $"{etage.Salles.Count} salles au lieu de {g.Banque.nombreATirer + 1}";
        if (etage.SalleDuMarchand == null) return "pas de marchand";
        var noms = new HashSet<string>();
        foreach (var s in etage.Salles) if (!noms.Add(s.name)) return "salle en double : " + s.name;

        var zones = g.Zones;
        for (int i = 0; i < zones.Count; i++)
            for (int j = i + 1; j < zones.Count; j++)
            {
                bool voisines = zones[i].Voisines.Contains(zones[j]);
                foreach (var a in zones[i].Rectangles)
                    foreach (var b in zones[j].Rectangles)
                    {
                        if (Chevauche(a, b, 0)) return $"{zones[i].name} chevauche {zones[j].name}";
                        if (!voisines && Chevauche(a, b, 1)) return $"{zones[i].name} colle à {zones[j].name} sans passage";
                    }
            }

        // Portes : chaque salle de combat a une entrée (ouverte) et au moins une sortie (fermée au départ).
        for (int i = 0; i < etage.Salles.Count; i++)
        {
            var s = etage.Salles[i];
            var portes = s.GetComponentsInChildren<Porte>(true);
            bool boss = i == etage.Salles.Count - 1;
            int attendu = boss ? 2 : (i == etage.Salles.Count - 2 ? 3 : 2); // boss : entrée + barrière de l'escalier
            if (portes.Length != attendu) return $"{s.name} : {portes.Length} portes au lieu de {attendu}";
            if (!portes[0].EstOuverte) return $"{s.name} : entrée fermée";
            for (int p = 1; p < portes.Length && !boss; p++) if (portes[p].EstOuverte) return $"{s.name} : sortie ouverte avant le combat";
        }
        var sortie = etage.Salles[etage.Salles.Count - 1].GetComponentInChildren<SortieEtage>();
        if (sortie == null) return "pas d'escalier dans la salle du boss";

        // Cap : la salle du boss est la plus avancée, et les portes de sortie ne reculent jamais.
        var cap = new Vector3(g.Cap.x, 0f, g.Cap.y);
        float Avance(Component c) => Vector3.Dot(g.transform.InverseTransformPoint(c.transform.position), cap);
        var salleBoss = etage.Salles[etage.Salles.Count - 1];
        for (int i = 0; i < etage.Salles.Count - 1; i++)
            if (Avance(etage.Salles[i]) >= Avance(salleBoss)) return $"{etage.Salles[i].name} est plus loin que le boss dans le sens du cap";
        for (int i = 0; i < etage.Salles.Count - 1; i++)
            foreach (var p in etage.Salles[i].GetComponentsInChildren<Porte>(true))
                if (p.name == "Porte sortie" && Vector3.Dot(g.transform.InverseTransformDirection(p.transform.forward), cap) < -0.5f)
                    return $"{etage.Salles[i].name} : sortie vers l'arrière";
        if (g.transform.Find("Etage genere (seed " + g.Seed + ")/Masse de mur") == null) return "pas de masse de mur";
        return null;
    }

    static bool Chevauche(RectInt a, RectInt b, int marge) =>
        a.xMin - marge < b.xMax && b.xMin < a.xMax + marge && a.yMin - marge < b.yMax && b.yMin < a.yMax + marge;
}
