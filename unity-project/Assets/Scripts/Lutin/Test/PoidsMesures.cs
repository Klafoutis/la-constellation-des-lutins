using System.Collections.Generic;
using System.Text;
using UnityEngine;

// OUTIL DE TEST (T22, équilibrage du poids) : pas pour le jeu final.
//
// Mesure, pour chaque lutin et chaque palier de poids : le temps passé, la distance parcourue,
// les esquives, les dégâts reçus et les dégâts évités grâce à l'esquive.
// Sert à vérifier pendant les tests avec des joueurs que chaque palier se ressent vraiment.
//   P : écrit le résumé dans la console (à copier dans les notes de test)
//   R : remet les mesures à zéro (nouveau joueur testé)
public class PoidsMesures : MonoBehaviour
{
    class Mesure
    {
        public float temps, distance, degatsRecus, degatsEvites;
        public int esquives;
    }

    class Suivi
    {
        public PlayerStats stats;
        public Vector3 dernierePosition;
        public readonly Mesure[] parPalier = { new Mesure(), new Mesure(), new Mesure() };
    }

    readonly List<Suivi> suivis = new List<Suivi>();
    GUIStyle style;

    void OnEnable() => LutinsManager.PlayerJoined += Suivre;
    void OnDisable() => LutinsManager.PlayerJoined -= Suivre;

    void Start()
    {
        // Lutins déjà présents avant que ce script ne s'abonne.
        if (LutinsManager.Instance != null)
            foreach (var p in LutinsManager.Instance.Players) Suivre(p);
    }

    void Suivre(PlayerStats stats)
    {
        foreach (var s in suivis) if (s.stats == stats) return;
        var suivi = new Suivi { stats = stats, dernierePosition = stats.transform.position };
        suivis.Add(suivi);

        stats.Damaged += (p, montant) => Courante(suivi).degatsRecus += montant;
        stats.DamageAvoided += (p, montant) => Courante(suivi).degatsEvites += montant;
        var controller = stats.GetComponent<LutinController>();
        if (controller != null) controller.Dodged += (c, palier) => suivi.parPalier[(int)palier].esquives++;
    }

    static Mesure Courante(Suivi s) => s.parPalier[(int)s.stats.Tier];

    void Update()
    {
        foreach (var s in suivis)
        {
            if (s.stats == null) continue;
            Vector3 pos = s.stats.transform.position;
            if (!s.stats.IsDead)
            {
                var m = Courante(s);
                m.temps += Time.deltaTime;
                Vector3 d = pos - s.dernierePosition;
                d.y = 0f;
                m.distance += d.magnitude;
            }
            s.dernierePosition = pos;
        }

        if (Input.GetKeyDown(KeyCode.P)) Debug.Log(Resume());
        if (Input.GetKeyDown(KeyCode.R))
        {
            foreach (var s in suivis)
                for (int i = 0; i < 3; i++) s.parPalier[i] = new Mesure();
            Debug.Log("Mesures de poids remises à zéro");
        }
    }

    string Resume()
    {
        var sb = new StringBuilder("Mesures de poids (P pour copier, R pour remettre à zéro)\n");
        foreach (var s in suivis)
        {
            if (s.stats == null) continue;
            sb.Append($"P{s.stats.PlayerIndex} — poids {s.stats.TotalWeight:0.#}");
            if (GameSettings.MaxWeight > 0f) sb.Append($" / {GameSettings.MaxWeight:0.#}");
            sb.Append($" ({s.stats.Tier})\n");
            for (int i = 0; i < 3; i++)
            {
                var m = s.parPalier[i];
                if (m.temps <= 0f) continue;
                float vitesse = m.distance / m.temps;
                sb.Append($"   {(WeightTier)i,-6} : {m.temps:0}s · {vitesse:0.0} u/s moy. · {m.esquives} esquives · " +
                          $"{m.degatsRecus:0} dégâts reçus · {m.degatsEvites:0} évités\n");
            }
        }
        return sb.ToString();
    }

    void OnGUI()
    {
        if (suivis.Count == 0) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 18 };
        GUILayout.BeginArea(new Rect(20, Screen.height - 260, 1100, 240), GUI.skin.box);
        GUILayout.Label(Resume(), style);
        GUILayout.EndArea();
    }
}
