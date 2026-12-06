using System.Collections.Generic;
using UnityEngine;

// Ce que le lutin peut viser automatiquement (ennemis, braseros invocateurs…).
public interface ICible
{
    Transform transform { get; }
    bool EstMort { get; }
    float Rayon { get; }
    float Hauteur { get; }
}

// Cibles qui ne sont pas des ennemis (braseros invocateurs…) : elles s'inscrivent ici tant qu'on peut les viser.
public static class Cibles
{
    static readonly List<ICible> autres = new List<ICible>();
    public static IReadOnlyList<ICible> Autres => autres;
    public static void Ajouter(ICible c) { if (c != null && !autres.Contains(c)) autres.Add(c); }
    public static void Retirer(ICible c) => autres.Remove(c);

    // Encore là (objet Unity non détruit) et pas mort.
    public static bool Valide(ICible c) => c != null && (c as Object) != null && !c.EstMort;
}
