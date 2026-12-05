using System.Collections.Generic;
using UnityEngine;

// Éclairage d'un étage habillé : tant qu'un lutin est dans une zone de l'étage, la lumière globale
// (directionnelle) devient une faible lueur froide de lune et l'ambiance une nuit bleutée (on y voit encore) ;
// les torches et lumières des salles font les flaques chaudes. Tout est rendu en quittant l'étage.
// Réglages dans HabillageEtage (section Lumières).
public class EclairageEtage : MonoBehaviour
{
    HabillageEtage habillage;
    BrouillardEtage brouillard;
    bool actif;
    float absentDepuis;

    // Sauvegarde de l'éclairage global (un seul étage l'applique à la fois).
    static EclairageEtage proprietaire;
    static UnityEngine.Rendering.AmbientMode modeAvant;
    static Color ambianceAvant, horizonAvant, solAvant;
    static float intensiteAvant;
    static int pixelsAvant;
    static readonly List<Light> soleils = new List<Light>();
    static readonly List<(Color c, float i)> soleilsAvant = new List<(Color, float)>();

    public void Configurer(HabillageEtage h)
    {
        habillage = h;
        brouillard = GetComponent<BrouillardEtage>();
    }

    void Update()
    {
        if (habillage == null) return;
        if (brouillard == null) brouillard = GetComponent<BrouillardEtage>();
        bool present = brouillard != null && brouillard.LutinPresent;
        if (present) absentDepuis = 0f; else absentDepuis += Time.unscaledDeltaTime;
        // Un lutin sur un seuil de porte n'est dans aucune zone : on attend un peu avant de rallumer.
        if (present && !actif) Appliquer();
        else if (!present && actif && absentDepuis > 1.5f) Rendre();
    }

    void OnDisable() { if (actif) Rendre(); }

    void Appliquer()
    {
        if (proprietaire != null && proprietaire != this) proprietaire.Rendre();
        proprietaire = this;
        actif = true;
        modeAvant = RenderSettings.ambientMode;
        ambianceAvant = RenderSettings.ambientSkyColor;
        horizonAvant = RenderSettings.ambientEquatorColor;
        solAvant = RenderSettings.ambientGroundColor;
        intensiteAvant = RenderSettings.ambientIntensity;
        pixelsAvant = QualitySettings.pixelLightCount;
        soleils.Clear();
        soleilsAvant.Clear();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && l.enabled)
            {
                soleils.Add(l);
                soleilsAvant.Add((l.color, l.intensity));
                l.color = habillage.couleurLune;
                l.intensity = habillage.intensiteLune;
            }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = habillage.ambiance;
        RenderSettings.ambientEquatorColor = habillage.ambianceHorizon;
        RenderSettings.ambientGroundColor = habillage.ambianceSol;
        RenderSettings.ambientIntensity = 1f;
        QualitySettings.pixelLightCount = Mathf.Max(pixelsAvant, habillage.lumieresParPixel);
    }

    void Rendre()
    {
        actif = false;
        if (proprietaire != this) return;
        proprietaire = null;
        RenderSettings.ambientMode = modeAvant;
        RenderSettings.ambientSkyColor = ambianceAvant;
        RenderSettings.ambientEquatorColor = horizonAvant;
        RenderSettings.ambientGroundColor = solAvant;
        RenderSettings.ambientIntensity = intensiteAvant;
        QualitySettings.pixelLightCount = pixelsAvant;
        for (int i = 0; i < soleils.Count; i++)
            if (soleils[i] != null) { soleils[i].color = soleilsAvant[i].c; soleils[i].intensity = soleilsAvant[i].i; }
        soleils.Clear();
        soleilsAvant.Clear();
    }
}
