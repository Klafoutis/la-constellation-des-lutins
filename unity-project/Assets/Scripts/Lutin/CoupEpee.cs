using UnityEngine;

// Balayage provisoire de l'épée (fait par le code), partagé par le lutin (LutinAttack)
// et le petit gobelin à l'épée de l'étage 2 (GobelinEpee) : ils frappent avec le même mouvement.
// Combo de 3 coups : droite → gauche, puis gauche → droite, puis le 3e part de plus haut.
// Quand de vraies animations sont branchées, ce balayage est coupé (LutinAnimator / GobelinEpee).
public static class CoupEpee
{
    // Pose de l'épée au repos (pivot de l'épée, rotation locale).
    public static readonly Quaternion Repos = Quaternion.Euler(55f, 15f, 0f);

    // progression : 0 = début de la préparation, 1 = fin de la frappe.
    public static Quaternion Pose(int combo, float progression)
    {
        float swing = Mathf.Clamp01(progression);
        swing = 1f - (1f - swing) * (1f - swing);
        float from = combo == 1 ? -85f : 85f;
        if (combo == 2) from = 110f;
        return Quaternion.Euler(combo == 2 ? 20f : 0f, Mathf.Lerp(from, -from, swing), 0f);
    }
}
