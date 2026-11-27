using UnityEngine;

// États d'un ennemi causés par les objets bonus (ajouté automatiquement par Ennemi) :
//   - brûlure (sauce piquante) : dégâts de feu dans le temps, NON cumulable (un nouveau coup relance la durée) ;
//   - magie astrale (marteau astral) : dégâts dans le temps, cumulable avec la brûlure.
//     Les deux sont décalés pour que leurs chiffres s'affichent l'un après l'autre ;
//   - gel (couronne de pierre de lune) : ralentit déplacement et attaques, cumulable entre couronnes.
[DisallowMultipleComponent]
public class EtatsEnnemi : MonoBehaviour
{
    Ennemi ennemi;
    ReglagesBonus R;

    float brulureDps, brulureFin, brulureProchain;
    PlayerStats brulureSource;
    float astralDps, astralFin, astralProchain;
    PlayerStats astralSource;
    float gel, gelFin;

    public bool Brule => Time.time < brulureFin;
    public bool Astral => Time.time < astralFin;
    public bool Gele => Time.time < gelFin;
    public float MultiplicateurVitesse => Gele ? 1f - gel : 1f;

    void Awake()
    {
        ennemi = GetComponent<Ennemi>();
        R = ReglagesBonus.Charger();
    }

    public void Bruler(float dps, PlayerStats source)
    {
        if (dps <= 0f) return;
        if (!Brule) { brulureProchain = Time.time + R.intervalleDot; brulureDps = 0f; }
        brulureDps = Mathf.Max(brulureDps, dps); // non cumulable : on garde la plus forte
        brulureFin = Time.time + R.dureeBrulure;
        brulureSource = source;
    }

    public void InfuserAstral(float dps, PlayerStats source)
    {
        if (dps <= 0f) return;
        if (!Astral) { astralProchain = Time.time + R.intervalleDot + R.decalageAstral; astralDps = 0f; }
        astralDps = Mathf.Max(astralDps, dps);
        astralFin = Time.time + R.dureeAstral;
        astralSource = source;
    }

    // ralentissement : 0.2 = 20 % plus lent. Les couronnes s'additionnent (calculé par le lutin).
    public void Geler(float ralentissement, float degatsGlace, PlayerStats source)
    {
        if (ralentissement <= 0f) return;
        gel = Mathf.Min(R.gelMax, Mathf.Max(Gele ? gel : 0f, ralentissement));
        gelFin = Time.time + R.dureeGel;
        if (degatsGlace > 0f && ennemi != null) ennemi.TakeHit(degatsGlace, source, NombreDeDegats.CouleurGlace);
    }

    void Update()
    {
        if (ennemi == null || ennemi.EstMort) return;
        float pas = Mathf.Max(0.05f, R.intervalleDot);

        while (Time.time < brulureFin + 0.001f && Time.time >= brulureProchain && !ennemi.EstMort)
        {
            brulureProchain += pas;
            ennemi.TakeHit(brulureDps * pas, brulureSource, NombreDeDegats.CouleurFeu);
        }
        while (Time.time < astralFin + 0.001f && Time.time >= astralProchain && !ennemi.EstMort)
        {
            astralProchain += pas;
            ennemi.TakeHit(astralDps * pas, astralSource, NombreDeDegats.CouleurAstral);
        }
    }
}
