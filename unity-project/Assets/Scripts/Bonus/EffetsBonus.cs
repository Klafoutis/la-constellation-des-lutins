using UnityEngine;

// Effets bonus qui touchent tout le monde (pendentif à l'œil).
public static class EffetsBonus
{
    // Ralentissement des attaques de tous les ennemis (boss compris), tous lutins confondus.
    // 0.15 = les attaques ennemies (annonce et récupération) durent 15 % plus longtemps.
    public static float RalentissementAttaquesEnnemis
    {
        get
        {
            var m = LutinsManager.Instance;
            if (m == null) return 0f;
            float total = 0f;
            foreach (var p in m.Players)
                if (p != null) total += Mathf.Max(0f, p.GetEffectTotal(ItemEffect.EnemyAttackSlow));
            return Mathf.Min(total, ReglagesBonus.Charger().ralentissementAttaquesMax);
        }
    }
}
