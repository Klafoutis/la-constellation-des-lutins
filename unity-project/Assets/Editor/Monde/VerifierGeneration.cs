using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// OUTIL DE TEST : en mode Play, régénère l'étage avec plusieurs seeds et vérifie chaque plan :
// pas de chevauchement entre zones (salles, couloirs), 10 salles + boss, marchand, portes de chaque salle.
// Menu : Monde > Vérifier la génération de l'étage (en Play). Résultat dans la console.
public static class VerifierGeneration
{
    [MenuItem("Monde/Vérifier la génération de l'étage (en Play)")]
    public static void Menu() => Debug.Log(Verifier(30));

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
