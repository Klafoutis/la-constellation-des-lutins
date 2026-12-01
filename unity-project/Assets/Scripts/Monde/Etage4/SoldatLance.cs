using System.Collections.Generic;
using UnityEngine;

// Étage 4 — grand soldat en armure à l'air divin, avec une grande lance.
// Tank : beaucoup de vie, lent, il ne recule presque pas et n'est jamais sonné.
// Attaque circulaire : à portée, il ramène sa lance à l'horizontale sur le côté (annonce), puis fait
// un tour complet sur lui-même en balayant tout autour de lui. Chaque lutin est touché au moment où la
// lance passe sur lui (une fois par tour). On l'évite en sortant du cercle pendant l'annonce, ou en esquivant.
public class SoldatLance : Ennemi
{
    [Header("Lance")]
    [Tooltip("Pivot de la lance (enfant, au centre du soldat) : tourne pendant le balayage")]
    [SerializeField] Transform lance;
    [Tooltip("Rayon balayé par la lance autour du soldat")]
    [SerializeField] float rayonBalayage = 2.6f;
    [Tooltip("Durée d'un tour complet (s)")]
    [SerializeField] float dureeTour = 0.55f;
    [Tooltip("Nombre de tours enchaînés")]
    [SerializeField, Range(1, 3)] int tours = 1;
    [Tooltip("Angle de la lance ramenée en arrière pendant l'annonce (degrés)")]
    [SerializeField] float angleArmer = 70f;

    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();
    bool enBalayage;
    float t, tPreparation;
    int tour;
    Vector3 avantDepart;     // direction de la lance au début du tour
    Quaternion reposLance = Quaternion.identity;

    void Reset()
    {
        vieMax = 130f;
        degats = 14f;
        vitesse = 1.4f;
        portee = 2f;
        dureePreparation = 0.9f;
        dureeRecuperation = 1.6f;
        forceRecul = 0.5f;
        dureeEtourdi = 0f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (lance != null) reposLance = lance.localRotation;
    }

    protected override void Attaquer()
    {
        enBalayage = true;
        tour = 0;
        DebutTour();
        LutinCamera.Shake(0.1f);
    }

    void DebutTour()
    {
        t = 0f;
        touches.Clear();
        // La lance part de sa position armée (sur le côté gauche, un peu en arrière).
        avantDepart = Quaternion.Euler(0f, -angleArmer - 90f, 0f) * Plat(transform.forward).normalized;
    }

    protected override Vector3 Comportement()
    {
        if (!enBalayage)
        {
            var deplacement = base.Comportement();
            MettreAJourLance(-1f);
            return deplacement;
        }

        t += Time.deltaTime;
        float duree = dureeTour * MultiplicateurDureeAttaque;
        float k = Mathf.Clamp01(t / Mathf.Max(0.01f, duree));
        float balaye = k * 360f; // angle déjà parcouru, dans le sens des aiguilles d'une montre
        Balayer(balaye);
        MettreAJourLance(balaye);

        if (k >= 1f)
        {
            tour++;
            if (tour < tours) DebutTour();
            else
            {
                enBalayage = false;
                Changer(Phase.Recuperation, dureeRecuperation * MultiplicateurDureeAttaque);
            }
        }
        return Vector3.zero;
    }

    // Touche les lutins dans le cercle dès que la lance est passée sur eux.
    void Balayer(float balaye)
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || touches.Contains(p)) continue;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) > Hauteur) continue;
            d.y = 0f;
            if (d.magnitude > rayonBalayage + 0.35f) continue;
            float angle = Vector3.SignedAngle(avantDepart, d, Vector3.up);
            if (angle < 0f) angle += 360f;
            if (angle > balaye) continue;
            touches.Add(p);
            if (!p.IsInvincible) p.TakeDamage(Degats, transform.position); // esquivé : la lance passe
        }
    }

    // Visuel provisoire. balaye < 0 : hors balayage (lance au repos, ou ramenée en arrière pendant l'annonce).
    void MettreAJourLance(float balaye)
    {
        if (lance == null) return;
        if (balaye >= 0f)
        {
            Vector3 dir = Quaternion.Euler(0f, balaye, 0f) * avantDepart;
            Vector3 local = transform.InverseTransformDirection(dir);
            lance.localRotation = Quaternion.LookRotation(local, Vector3.up);
            return;
        }
        bool prepare = phase == Phase.Preparation;
        tPreparation = prepare ? tPreparation + Time.deltaTime : 0f;
        float k = prepare ? Mathf.Clamp01(tPreparation / Mathf.Max(0.01f, dureePreparation * MultiplicateurDureeAttaque)) : 0f;
        Quaternion armee = Quaternion.Euler(0f, -angleArmer - 90f, 0f);
        Quaternion voulue = prepare ? Quaternion.Slerp(reposLance, armee, k) : reposLance;
        lance.localRotation = prepare ? voulue : Quaternion.Slerp(lance.localRotation, voulue, 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    protected override void OnMort()
    {
        enBalayage = false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rayonBalayage);
    }
}
