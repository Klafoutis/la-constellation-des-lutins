using UnityEngine;

// OUTIL DE TEST de la scène Test_Bonus uniquement (pas pour le jeu final).
//
// Raccourcis clavier (PC uniquement) :
//   N : fait apparaître 2 ennemis corps à corps et 1 ennemi à distance, déjà réveillés
//   B : pose un objet tiré au sort (règles de tirage) à côté du joueur 1
//   P : simule l'arrivée à un nouvel étage (l'armure se recharge)
//   J : blesse le joueur 1 de 30 (tester potions, armure, cochon)
// Affiche aussi l'état des bonus du joueur 1.
public class BonusTestPanel : MonoBehaviour
{
    [SerializeField] GameObject ennemiCorpsACorps;
    [SerializeField] GameObject ennemiDistance;
    [SerializeField] GameObject objetAuSol;
    [SerializeField] TableDeBonus table;

    int etage = 1;
    string message;
    float messageJusqua;

    void Update()
    {
        var m = LutinsManager.Instance;
        if (m == null || m.Players.Count == 0) return;
        var p1 = m.Players[0];

        if (Input.GetKeyDown(KeyCode.N)) Vague(p1.transform.position);
        if (Input.GetKeyDown(KeyCode.B)) PoserAleatoire(p1);
        if (Input.GetKeyDown(KeyCode.P))
        {
            etage++;
            GameEvents.RaiseRoomEntered(etage, 1);
            Afficher($"Nouvel étage ({etage}) : armure rechargée");
        }
        if (Input.GetKeyDown(KeyCode.J)) p1.TakeDamage(30f);
    }

    void Vague(Vector3 autour)
    {
        var positions = new[] { new Vector3(4f, 0f, 4f), new Vector3(-4f, 0f, 4f), new Vector3(0f, 0f, 7f) };
        for (int i = 0; i < positions.Length; i++)
        {
            var prefab = i < 2 ? ennemiCorpsACorps : ennemiDistance;
            if (prefab == null) continue;
            var go = Instantiate(prefab, autour + positions[i] + Vector3.up * 0.1f, Quaternion.identity);
            var e = go.GetComponent<Ennemi>();
            if (e != null) e.Reveiller();
        }
        Afficher("Vague d'ennemis");
    }

    void PoserAleatoire(PlayerStats p)
    {
        var item = TirageBonus.Tirer(table);
        if (item == null || objetAuSol == null) { Afficher("Plus aucun objet ne peut tomber"); return; }
        var go = Instantiate(objetAuSol, p.transform.position + p.transform.forward * 1.5f, Quaternion.identity);
        go.GetComponent<ObjetAuSol>().Definir(item);
        Afficher("Tiré au sort : " + item.displayName);
    }

    void Afficher(string texte)
    {
        message = texte;
        messageJusqua = Time.unscaledTime + 2.5f;
    }

    void OnGUI()
    {
        var m = LutinsManager.Instance;
        if (m == null || m.Players.Count == 0) return;
        var p = m.Players[0];
        var b = p.GetComponent<LutinBonus>();
        GUI.Box(new Rect(Screen.width - 330, 10, 320, 170), "");
        GUILayout.BeginArea(new Rect(Screen.width - 320, 15, 300, 160));
        GUILayout.Label($"P1 vie {p.Health:0}/{p.MaxHealth:0}  ·  armure {p.Armor:0}/{p.MaxArmor:0}{(p.ArmorSetComplete ? " (set complet)" : "")}");
        GUILayout.Label($"Poids {p.TotalWeight:0.#} ({p.Tier})  ·  arme palier {(b != null ? b.PalierArme : 0)}");
        GUILayout.Label($"Objets : {p.Items.Count}  ·  ralentissement ennemis {EffetsBonus.RalentissementAttaquesEnnemis * 100f:0} %");
        GUILayout.Label("N ennemis · B objet aléatoire · P étage · J -30 PV");
        if (Time.unscaledTime < messageJusqua) GUILayout.Label(message);
        GUILayout.EndArea();
    }
}
