using System.Collections.Generic;
using UnityEngine;

// Tirage au sort des bonus, en respectant les règles du Google Sheet (ItemData.regles) :
//   - nombre maximum par partie (ex. jambonneau : 2, en deux objets « normal » puis « doré ») ;
//   - objet requis (marteau en acier après le marteau en fer, astral après l'acier) ;
//   - groupe exclusif (chaussures / jambes robotiques : l'un pris, l'autre ne tombe plus) ;
//   - potion : seulement si un lutin n'a pas toute sa vie.
// L'historique est remis à zéro à chaque nouvelle partie (LutinsManager.Awake).
public static class TirageBonus
{
    static readonly Dictionary<ItemData, int> apparus = new Dictionary<ItemData, int>();
    static readonly HashSet<ItemData> pris = new HashSet<ItemData>();
    static readonly HashSet<string> groupesPris = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void NouvellePartie()
    {
        apparus.Clear();
        pris.Clear();
        groupesPris.Clear();
    }

    public static int Apparitions(ItemData item) => item != null && apparus.TryGetValue(item, out int n) ? n : 0;
    public static bool DejaPris(ItemData item) => item != null && pris.Contains(item);

    public static bool PeutTomber(ItemData item)
    {
        if (item == null) return false;
        var r = item.regles;
        if (r == null) return true;
        if (r.maxParPartie > 0 && Apparitions(item) >= r.maxParPartie) return false;
        if (r.requis != null && !pris.Contains(r.requis)) return false;
        if (!string.IsNullOrEmpty(r.groupeExclusif) && groupesPris.Contains(r.groupeExclusif)) return false;
        if (r.seulementSiBlesse && !UnLutinBlesse()) return false;
        return true;
    }

    // Tire un objet au hasard parmi ceux qui peuvent tomber (selon leur rareté). Null si aucun.
    public static ItemData Tirer(TableDeBonus table)
    {
        if (table == null || table.objets == null) return null;
        float total = 0f;
        foreach (var item in table.objets)
            if (PeutTomber(item)) total += Rarete(item);
        if (total <= 0f) return null;

        float tirage = Random.value * total;
        ItemData dernier = null;
        foreach (var item in table.objets)
        {
            if (!PeutTomber(item)) continue;
            dernier = item;
            tirage -= Rarete(item);
            if (tirage <= 0f) return item;
        }
        return dernier;
    }

    public static void NoterApparu(ItemData item)
    {
        if (item == null) return;
        apparus[item] = Apparitions(item) + 1;
    }

    public static void NoterPris(ItemData item)
    {
        if (item == null) return;
        pris.Add(item);
        if (item.regles != null && !string.IsNullOrEmpty(item.regles.groupeExclusif))
            groupesPris.Add(item.regles.groupeExclusif);
    }

    static float Rarete(ItemData item) => item.regles != null ? Mathf.Max(0f, item.regles.rarete) : 1f;

    static bool UnLutinBlesse()
    {
        var m = LutinsManager.Instance;
        if (m == null) return true;
        foreach (var p in m.Players)
            if (p != null && !p.IsDead && p.Health < p.MaxHealth) return true;
        return false;
    }
}
