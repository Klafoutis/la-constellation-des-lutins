using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Boss de l'étage 1, en deux phases sur une seule barre de vie.
//  Phase 1 — le dragon de pierre (wyvern géante, statue animée par l'étoile sertie dans son thorax) :
//   - entre deux attaques, il ne reste jamais planté : il tourne autour du lutin à pas chassés, tête basse, en le
//     fixant, grogne et souffle de la fumée par les naseaux ; il enchaîne parfois deux attaques ;
//   - souffle : il inspire (annonce : cône au sol), puis crache un cône de feu droit devant lui ;
//   - feu au ciel : il crache vers le haut, trois flammes retombent (points de chute marqués au sol) et chaque
//     flamme fait jaillir un élémentaire de feu (nombre d'élémentaires vivants limité) ;
//   - queue : il tourne le dos au lutin, lève la queue puis l'abat (coup vertical : la queue et sa masse frappent) ;
//   - charge : il gratte le sol, baisse les cornes (annonce : couloir au sol) puis fonce en ligne droite ; à la fin
//     de sa course il reste un instant essoufflé (fenêtre pour le frapper) ;
//   - piétinement : il se dresse ailes ouvertes (annonce : disque au sol) et retombe : onde de choc autour de lui.
//   Pour la jouabilité, son corps se frappe sur toute sa taille (zones de coup sur les os, posées par le builder).
//   À 75 % de vie, la pierre se fissure (maillage abîmé, le feu brille dans les fissures).
//  À 50 % : il vacille et explose en mille morceaux ; l'étoile s'arrache de son thorax et vole jusqu'à la main du
//  magicien qui surgit des débris et se tourne vers les lutins ; dialogue (partie en pause).
//  Phase 2 — le magicien (frère mal-aimé de la magicienne, l'étoile augmente ses pouvoirs) :
//   - colonne : il touche le sol, une colonne de roche jaillit et file en ligne droite jusqu'à l'endroit du lutin ;
//   - invocation : deux statues au hasard sortent du sol (pas d'autres tant que les deux sont debout) ;
//   - dague : il court (jambes très rapides) jusqu'au lutin, sort une dague de sa cape et frappe en combo de 3 coups.
//  Mort : il s'effondre, dernières paroles (dialogue), puis il part en fumée ; l'étoile rejoint le mur de la salle.
public class BossEtage1 : BossBase
{
    enum Etat { Sommeil, Intro, Attente, Souffle, Ciel, Queue, Charge, Course, Pietinement, Brisure, Apparition, Dialogue, Colonne, Invocation, Ruee, Dague, Repos }

    [Header("Dragon (phase 1)")]
    [SerializeField] GameObject dragon;
    [SerializeField] Animator animDragon;
    [SerializeField] Renderer corpsNeuf, corpsAbime;
    [Tooltip("Os de la tête (le feu sort de la gueule)")]
    [SerializeField] Transform teteDragon;
    [Tooltip("Os du bout de la queue (masse)")]
    [SerializeField] Transform masseQueue;
    [Tooltip("Os du milieu de la queue (la queue frappe sur toute sa longueur)")]
    [SerializeField] Transform milieuQueue;
    [SerializeField] string nomDragon = "Le dragon de pierre";
    [SerializeField] float vitesseDragon = 2.2f;
    [SerializeField] float rotationDragon = 60f;
    [SerializeField] float rayonDragon = 2.4f, hauteurDragon = 7f;
    [SerializeField] float porteeSouffle = 11f, angleSouffle = 26f, degatsSouffle = 7f;
    [SerializeField] float degatsFlamme = 14f, rayonFlamme = 1.6f;
    [SerializeField] float degatsQueue = 22f, rayonQueue = 3.2f;
    [Tooltip("Charge : vitesse de course, dégâts au contact, durée maximale de la course")]
    [SerializeField] float vitesseCharge = 13f, degatsCharge = 20f, dureeCourse = 1.3f;
    [Tooltip("Piétinement : rayon de l'onde de choc (centrée devant ses pattes) et dégâts")]
    [SerializeField] float rayonPietinement = 5f, degatsPietinement = 18f;
    [Tooltip("Pas chassés autour du lutin entre deux attaques (distance qu'il cherche à garder)")]
    [SerializeField] float vitesseRode = 1.6f, distanceRode = 7f;
    [SerializeField] Ennemi elementaire;
    [SerializeField] int maxElementaires = 4;
    [SerializeField] Material materiauFeu;

    [Header("Étoile (sertie dans le dragon, puis dans la main du magicien)")]
    [SerializeField] EtoileMagicien etoile;
    [Tooltip("Main gauche du magicien (os hand.l)")]
    [SerializeField] Transform mainMagicien;
    [SerializeField] float tailleEtoileMain = 0.6f;

    [Header("Magicien (phase 2)")]
    [SerializeField] GameObject magicien;
    [SerializeField] Animator animMagicien;
    [SerializeField] Renderer corpsMagicien;
    [Tooltip("Dague (cachée sous la cape hors du combo)")]
    [SerializeField] GameObject dague;
    [SerializeField] string nomMagicien = "Le magicien";
    [SerializeField] float vitesseMagicien = 6.5f;
    [SerializeField] float rotationMagicien = 540f;
    [SerializeField] float rayonMagicien = 0.45f, hauteurMagicien = 1.9f;
    [SerializeField] float degatsColonne = 16f, vitesseColonne = 12f;
    [SerializeField] GameObject modelePic;
    [SerializeField] Ennemi[] statues = new Ennemi[0];
    [SerializeField] float degatsDague = 9f;

    [Header("Dialogues (textes provisoires, à écrire avec Roman)")]
    [SerializeField] DialogueBoss.Replique[] repliques = new DialogueBoss.Replique[0];
    [Tooltip("Dernières paroles du magicien, quand il tombe")]
    [SerializeField] DialogueBoss.Replique[] repliquesMort = new DialogueBoss.Replique[0];

    Etat etat = Etat.Intro;
    float t, dureeRepos = 1f, recharge;
    bool phase2, abime, impact;
    int coupsDague;
    bool solJoue, grogne;
    Etat derniere, avantDerniere;
    Vector3 pointColonne, dirCharge;
    ParticleSystem souffle;
    Transform cone, ligne, cercle, couloir;
    float sensRode = 1f, changerSens, attenteVoulue;
    bool elan, pause;     // magicien : petit bond rapide, ou court arrêt face aux lutins
    float porteeCourse;   // distance de la charge en cours, arrêtée avant le mur

    [Header("Place dans la salle")]
    [Tooltip("Distance gardée entre le centre du dragon et les murs (il ne dépasse pas, queue comprise)")]
    [SerializeField] float margeDragon = 7f;   // bout de la queue à ~6,8 m du centre
    [Tooltip("Magicien : vitesse de ses pas chassés entre les attaques (il est rarement immobile)")]
    [SerializeField] float vitesseEsquive = 3f;
    readonly List<Ennemi> elementaires = new List<Ennemi>();
    readonly List<Ennemi> invoquees = new List<Ennemi>();
    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();
    float prochainTick;

    public override string NomAffiche => phase2 ? nomMagicien : nomDragon;
    // Roman : le dragon est toujours ciblé, sauf quand des élémentaires sont à portée.
    public override bool CiblePrioritaire => !phase2Visuel;
    protected override bool Invulnerable => etat == Etat.Sommeil || etat == Etat.Brisure || etat == Etat.Apparition || etat == Etat.Dialogue;
    protected override float PlancherVie => phase2 ? float.MinValue : vieDepart * 0.5f;
    public override float[] SeuilsPhases => seuils;
    static readonly float[] seuils = { 0.5f };
    public override int PhaseActuelle => phase2 ? 1 : 0;
    // Le pendentif à l'œil ralentit aussi le boss ; le gel ralentit ses déplacements.
    float Ralenti => (1f + EffetsBonus.RalentissementAttaquesEnnemis) / Mathf.Max(0.1f, MultiplicateurVitesse);

    void Reset()
    {
        vieMax = 900f;
        degats = 20f;
        forceRecul = 0f;
        dureeEtourdi = 0f;
    }

    protected override void Awake()
    {
        base.Awake();
        if (magicien != null) magicien.SetActive(false);
        if (dague != null) dague.SetActive(false);
        if (corpsAbime != null) corpsAbime.enabled = false;
        if (corpsNeuf != null) rendu = corpsNeuf;
        Gabarit(rayonDragon, hauteurDragon);
        float gueule = teteDragon != null ? transform.InverseTransformPoint(teteDragon.position).z + 1f : 4f;
        cone = EffetsBoss.Cone(transform, porteeSouffle, angleSouffle, gueule);
        cercle = EffetsBoss.Cone(transform, rayonPietinement - 1.5f, 180f, 1.5f + rayonDragon * 0.5f);
        cercle.name = "Annonce piétinement";
        couloir = EffetsBoss.Ligne(transform);
        ligne = EffetsBoss.Ligne(transform);
        CreerZonesDeCoup();
    }

    // ---------------- Zones de coup du dragon ----------------
    // Roman : le dragon doit se toucher facilement. Les coups des lutins frappent à mi-hauteur d'un lutin : chaque
    // partie du corps (os) projette donc une colonne (capsule déclencheur) du sol jusqu'au-dessus de l'os, qui suit
    // l'animation. Rayons dans le monde, multipliés par elargirZones.
    [Header("Zones de coup (dragon)")]
    [SerializeField] float elargirZones = 1.15f;
    static readonly (string os, float rayon, float avance)[] ZonesCorps =
    {
        ("Torse", 1.9f, 0.5f), ("Bassin", 1.8f, 0.5f), ("Cou1", 1.2f, 0.5f), ("Cou2", 1.1f, 0.5f), ("Cou3", 1.0f, 0.5f),
        ("Tete", 1.3f, 1.1f), ("Queue1", 1.2f, 0.5f), ("Queue2", 1.05f, 0.5f), ("Queue3", 0.9f, 0.5f), ("Queue4", 0.8f, 0.5f),
        ("Queue5", 0.9f, 0.3f), ("CuisseG", 1.1f, 0.5f), ("CuisseD", 1.1f, 0.5f), ("MainG", 0.9f, 0f), ("MainD", 0.9f, 0f),
    };
    readonly List<(Transform os, Vector3 local, CapsuleCollider zone, float rayon)> zones = new List<(Transform, Vector3, CapsuleCollider, float)>();

    void CreerZonesDeCoup()
    {
        if (dragon == null) return;
        var tous = dragon.GetComponentsInChildren<Transform>(true);
        foreach (var (nom, rayon, avance) in ZonesCorps)
        {
            Transform os = null;
            foreach (var t in tous) if (t.name == nom) { os = t; break; }
            if (os == null) continue;
            // point de la zone : vers le milieu de l'os (vers son premier enfant), ou devant lui (tête : la gueule)
            Vector3 local = Vector3.zero;
            if (os.childCount > 0 && nom != "Tete") local = os.InverseTransformPoint(os.GetChild(0).position) * avance;
            else if (nom == "Tete" && teteDragon != null) local = os.InverseTransformDirection(transform.forward) * (avance / Mathf.Max(0.01f, os.lossyScale.x));
            var go = new GameObject("Zone de coup " + nom);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var c = go.AddComponent<CapsuleCollider>();
            c.isTrigger = true;
            c.direction = 1;
            zones.Add((os, local, c, rayon * elargirZones));
        }
        PlacerZones();
    }

    void LateUpdate()
    {
        if (zones.Count > 0) PlacerZones();
        // jet du rugissement : la gueule crache vers le haut, quelle que soit la pose de la tête
        if (souffle != null) souffle.transform.localRotation = Quaternion.identity;
        if (jetAuCiel && souffle != null) souffle.transform.rotation = Quaternion.LookRotation(Vector3.up + transform.forward * 0.3f, -transform.forward);
    }

    bool jetAuCiel;
    void JetAuCiel(bool oui)
    {
        if (oui == jetAuCiel || souffle == null) return;
        jetAuCiel = oui;
        if (oui) souffle.Play(); else souffle.Stop();
    }

    void PlacerZones()
    {
        bool actives = !phase2Visuel && !EstMort;
        float sol = transform.position.y;
        foreach (var (os, local, zone, rayon) in zones)
        {
            if (zone == null) continue;
            if (zone.enabled != actives) zone.enabled = actives;
            if (!actives || os == null) continue;
            Vector3 p = os.TransformPoint(local);
            float h = Mathf.Max(2f * rayon, p.y - sol + rayon);
            zone.transform.SetPositionAndRotation(new Vector3(p.x, sol + h * 0.5f, p.z), Quaternion.identity);
            zone.radius = rayon;
            zone.height = h;
        }
    }

    void Gabarit(float rayon, float hauteur)
    {
        corps.radius = rayon;
        corps.height = hauteur;
        corps.center = new Vector3(0f, hauteur * 0.5f + corps.skinWidth, 0f);
    }

    public override void Reveiller()
    {
        bool premier = !EstReveille;
        base.Reveiller();
        if (!premier || !EstReveille) return;
        t = 0f;
        // Salle du trésor : il dort encore, la salle est dans le noir, jusqu'à ce qu'un lutin ait fait quelques pas.
        tresor = Salle != null ? Salle.GetComponentInChildren<SalleTresor>() : null;
        if (tresor != null && !tresor.Allumee) { etat = Etat.Sommeil; return; }
        etat = Etat.Intro;
        Declencher("Rugir");
        LutinCamera.Shake(0.5f);
    }

    SalleTresor tresor;
    [Tooltip("Salle du trésor : distance parcourue dans la salle (depuis le mur d'entrée) qui réveille le dragon")]
    [SerializeField] float pasAvantReveil = 2.6f;

    bool LutinAvance()
    {
        var m = LutinsManager.Instance;
        if (m == null || Salle == null) return true;
        var rects = Salle.GetComponent<ModeleSalle>();
        float bord = rects != null && rects.Rectangles.Length > 0 ? rects.Rectangles[0].yMin : -12f;
        foreach (var p in m.Players)
            if (p != null && !p.IsDead && Salle.transform.InverseTransformPoint(p.transform.position).z > bord + pasAvantReveil) return true;
        return false;
    }

    void SeReveiller()
    {
        tresor.Allumer(transform.position);
        etat = Etat.Intro; t = -0.6f;          // clip Réveil (2,2 s) + petite marge avant la première attaque
        Declencher("Reveil");
        LutinCamera.Shake(0.3f);
    }

    Animator Anim => phase2 ? animMagicien : animDragon;
    void Declencher(string nom) { var a = Anim; if (a != null && a.isActiveAndEnabled) a.SetTrigger(nom); }
    void Vitesse(float v) { var a = Anim; if (a != null && a.isActiveAndEnabled) a.SetFloat("Vitesse", v); }
    void Lateral(bool oui) { if (!phase2 && animDragon != null && animDragon.isActiveAndEnabled) animDragon.SetBool("Lateral", oui); }

    protected override Vector3 Comportement()
    {
        t += Time.deltaTime / Ralenti;
        recharge -= Time.deltaTime;
        elementaires.RemoveAll(e => e == null || e.EstMort);
        invoquees.RemoveAll(e => e == null || e.EstMort);
        if (!phase2 && !abime && vie <= vieDepart * 0.75f) Abimer();
        if (!phase2 && vie <= vieDepart * 0.5f && etat != Etat.Brisure && etat != Etat.Apparition && etat != Etat.Dialogue)
            Briser();

        Vector3 vers = cible != null ? Plat(cible.transform.position - transform.position) : transform.forward;
        float dist = vers.magnitude;
        Vector3 v = Vector3.zero;
        switch (etat)
        {
            case Etat.Sommeil:
                if (LutinAvance()) SeReveiller();
                return Vector3.zero;

            case Etat.Intro:
                // Roman (14/12) : en rugissant au début du combat, il crache un jet de feu vers le ciel (sans dégâts).
                JetAuCiel(souffle != null && t >= 0.75f && t < 1.8f);
                if (t >= 2.2f) { JetAuCiel(false); Repos(0.2f); }
                break;

            case Etat.Attente:
                v = phase2 ? AttenteMagicien(vers, dist) : AttenteDragon(vers, dist);
                break;

            // ---------------- Dragon ----------------
            case Etat.Souffle:
                if (t < 0.8f) TournerVers(vers, rotationDragon * 1.5f);
                cone.gameObject.SetActive(t < 0.87f);
                if (t < 0.87f) EffetsBoss.Pulser(cone, t / 0.87f);
                if (t >= 0.87f && t < 2.0f)
                {
                    if (!souffle.isEmitting) souffle.Play();
                    if (Time.time >= prochainTick) { prochainTick = Time.time + 0.3f; BlesserCone(); }
                }
                else if (souffle.isEmitting) souffle.Stop();
                if (t >= 2.6f) Enchainer(0.6f);
                break;

            case Etat.Ciel:
                if (t < 0.7f) TournerVers(vers, rotationDragon);
                if (!impact && t >= 0.87f) { impact = true; CracherAuCiel(); }
                if (t >= 2.2f) Repos(0.7f);
                break;

            case Etat.Queue:
                if (t < 0.7f) TournerVers(-vers, 220f);          // il tourne le dos au lutin
                if (!impact && t >= 1.0f) { impact = true; AbattreQueue(); }
                if (t >= 1.9f) Enchainer(0.7f);
                break;

            case Etat.Charge:
                // Il gratte le sol et baisse les cornes : le couloir de sa course s'affiche au sol.
                if (t < 0.75f) { TournerVers(vers, rotationDragon * 2f); dirCharge = transform.forward; }
                // Roman : il ne fonce plus jusqu'au mur (sa queue passait à travers) : la course s'arrête à margeDragon du mur.
                porteeCourse = Mathf.Min(vitesseCharge * dureeCourse * 0.8f, PlaceDevant(dirCharge));
                EffetsBoss.Viser(couloir, transform.position, transform.position + dirCharge * (porteeCourse + rayonDragon));
                couloir.localScale = new Vector3(rayonDragon * 2f, couloir.localScale.y, 1f);
                EffetsBoss.Pulser(couloir, Mathf.Clamp01(t / 0.9f));
                if (t >= 0.9f)
                {
                    couloir.gameObject.SetActive(false);
                    if (porteeCourse < 3f) { Repos(0.3f); attenteVoulue = 0f; break; }   // trop près du mur : il renonce
                    Debut(Etat.Course); touches.Clear(); Vitesse(2f); LutinCamera.Shake(0.3f);
                }
                break;

            case Etat.Course:
            {
                // Il fonce ; les lutins qu'il percute sont projetés. Il ralentit sur la fin et reste essoufflé.
                float k = Mathf.Clamp01(t / dureeCourse);
                if (cible != null && k < 0.4f) dirCharge = Vector3.RotateTowards(dirCharge, vers.normalized, 0.25f * Time.deltaTime, 0f);
                transform.rotation = Quaternion.LookRotation(dirCharge, Vector3.up);
                float reste = PlaceDevant(dirCharge);
                // freine sur les 2 derniers mètres avant la limite
                v = dirCharge * vitesseCharge * Mathf.Lerp(1f, 0.35f, k * k) * Mathf.Clamp01(reste / 2f + 0.15f) * MultiplicateurVitesse;
                if (reste <= 0.2f) t = dureeCourse;
                BlesserLutinsAutour(transform.position + dirCharge * rayonDragon * 1.2f, rayonDragon * 0.9f, degatsCharge * FacteurDifficulte, touches);
                if (Time.frameCount % 6 == 0) FumeeEteinte.Creer(transform.position - dirCharge * rayonDragon, 1.2f, 0f);
                if (t >= dureeCourse || (t > 0.25f && corps.velocity.sqrMagnitude < 4f))
                {
                    Vitesse(0f);
                    LutinCamera.Shake(0.5f);
                    ImpactsGobelins.Pave(transform.position + dirCharge * rayonDragon, 2f);
                    Repos(1.3f, false);   // essoufflé : il ne bouge plus un instant (le moment de le frapper)
                }
                break;
            }

            case Etat.Pietinement:
                if (t < 0.6f) TournerVers(vers, rotationDragon);
                cercle.gameObject.SetActive(t < 1.0f);
                if (t < 1.0f) EffetsBoss.Pulser(cercle, t);
                if (!impact && t >= 1.0f) { impact = true; Pietiner(); }
                if (t >= 2.0f) Enchainer(0.6f);
                break;

            case Etat.Brisure:
                if (t >= 1.6f) Exploser();
                break;

            case Etat.Apparition:
                // Le magicien grandit au milieu des débris et se tourne vers les lutins.
                if (magicien != null) magicien.transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, Mathf.Clamp01(t / 1.2f));
                TournerVers(vers, 300f);
                if (t >= 1.5f)
                {
                    if (vers.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vers, Vector3.up);
                    etat = Etat.Dialogue;
                    DialogueBoss.Ouvrir(repliques, () => { phase2 = true; Repos(0.5f); });
                }
                break;

            case Etat.Dialogue:
                break;

            // ---------------- Magicien ----------------
            case Etat.Colonne:
                if (t < 0.5f)
                {
                    TournerVers(vers, rotationMagicien);
                    if (cible != null) pointColonne = cible.transform.position;
                    EffetsBoss.Viser(ligne, transform.position, pointColonne);
                }
                if (!solJoue && t >= 0.55f) { solJoue = true; Declencher("Sol"); }   // le geste du clip frappe ~0,15 s après
                if (!impact && t >= 0.7f)
                {
                    impact = true;
                    ligne.gameObject.SetActive(false);
                    ColonneDeRoche.Lancer(transform.position + transform.forward * 0.8f, pointColonne, vitesseColonne,
                        degatsColonne * FacteurDifficulte, modelePic);
                }
                if (t >= 1.4f) Repos(0.9f);
                break;

            case Etat.Invocation:
                if (!impact && t >= 0.8f) { impact = true; Invoquer(); }
                if (t >= 1.5f) Repos(0.8f);
                break;

            case Etat.Ruee:
                TournerVers(vers, rotationMagicien);
                Vitesse(1f);
                if (dist <= 1.7f) { Vitesse(0f); Debut(Etat.Dague); coupsDague = 0; if (dague != null) dague.SetActive(true); Declencher("Dague"); break; }
                if (t >= 2.4f) { Vitesse(0f); Repos(0.4f); break; }
                v = vers.normalized * vitesseMagicien * 1.15f * MultiplicateurVitesse;   // ruée un peu plus rapide
                break;

            case Etat.Dague:
            {
                // Trois coups (clips KayKit enchaînés : 0,30 / 0,64 / 1,22 s) ; il avance un peu à chaque coup.
                float[] coups = { 0.30f, 0.64f, 1.22f };
                if (t < 0.3f) TournerVers(vers, rotationMagicien * 0.5f);
                if (coupsDague < 3 && t >= coups[coupsDague])
                {
                    BlesserLutinsAutour(transform.position + transform.forward * 1.0f, 1.1f, degatsDague * FacteurDifficulte);
                    coupsDague++;
                }
                if (coupsDague < 3 && t >= coups[coupsDague] - 0.12f) v = transform.forward * 3.5f;
                if (t >= 1.75f) { if (dague != null) dague.SetActive(false); Repos(0.7f); }
                break;
            }

            default:   // Repos
                if (!phase2 && rodeEnRepos) v = Roder(vers, dist);
                else if (phase2) v = Esquiver(vers, dist);
                if (!phase2 && grogne && t >= 0.35f) { grogne = false; Fumer(); }
                if (t >= dureeRepos) { etat = Etat.Attente; t = 0f; attenteVoulue = phase2 ? Random.Range(0.6f, 1.3f) : Random.Range(0.5f, 1.1f); }
                break;
        }
        return v;
    }

    // Le boss n'utilise pas l'attaque de base (voir Comportement).
    protected override void Attaquer() { }

    // ---------------- Choix des attaques ----------------

    // Pas chassés autour du lutin, tête tournée vers lui, en gardant à peu près sa distance.
    Vector3 Roder(Vector3 vers, float dist)
    {
        TournerVers(vers, rotationDragon * 1.3f);
        if (cible == null) { Lateral(false); return Vector3.zero; }
        changerSens -= Time.deltaTime;
        if (changerSens <= 0f) { changerSens = Random.Range(1.5f, 3f); if (Random.value < 0.5f) sensRode = -sensRode; }
        Vector3 d = vers.normalized;
        Vector3 cote = Vector3.Cross(Vector3.up, d) * sensRode;
        float ecart = Mathf.Clamp((dist - distanceRode) / 3f, -1f, 1f);   // se rapproche ou recule doucement
        Vector3 v = (cote + d * ecart * 0.6f).normalized * vitesseRode * MultiplicateurVitesse;
        bool loin = dist > distanceRode + 4f;
        Lateral(!loin);
        Vitesse(loin ? 1f : 0f);
        if (loin) v = d * vitesseDragon * MultiplicateurVitesse;
        return GarderDansLaSalle(v, margeDragon);
    }

    // Distance libre devant le dragon avant d'arriver à margeDragon d'un mur.
    float PlaceDevant(Vector3 dir) => Salle != null ? Salle.Place(transform.position, dir, margeDragon) : 99f;

    // Vitesse corrigée pour rester à « marge » des murs : la part qui sort est retirée, et s'il est déjà trop près
    // il est ramené vers l'intérieur.
    Vector3 GarderDansLaSalle(Vector3 v, float marge)
    {
        if (Salle == null) return v;
        Vector3 p = transform.position;
        Vector3 dedans = Plat(Salle.Ramener(p, marge) - p);
        if (dedans.sqrMagnitude > 0.0001f)
        {
            Vector3 n = dedans.normalized;
            float sortant = Vector3.Dot(v, n);
            if (sortant < 0f) v -= n * sortant;
            v += n * Mathf.Min(3f, dedans.magnitude * 2f);
        }
        else if (v.sqrMagnitude > 0.0001f && Salle.Place(p, v, marge) < 0.3f)
            v *= 0.1f;
        return v;
    }

    // Magicien : il ne reste presque jamais immobile. Pas chassés rapides autour du lutin à ~6 m, changements de sens
    // fréquents et petits bonds ; il regarde où il va et se retourne d'un coup pour lancer un sort.
    Vector3 Esquiver(Vector3 vers, float dist)
    {
        if (cible == null) { Vitesse(0f); return Vector3.zero; }
        changerSens -= Time.deltaTime;
        if (changerSens <= 0f)
        {
            changerSens = Random.Range(1.0f, 1.8f);
            pause = Random.value < 0.35f;
            if (Random.value < 0.55f) sensRode = -sensRode;
            elan = !pause && Random.value < 0.15f;
        }
        if (pause) { TournerVers(vers, rotationMagicien * 0.5f); Vitesse(0f); return GarderDansLaSalle(Vector3.zero, 1.5f); }
        Vector3 d = vers.normalized;
        Vector3 cote = Vector3.Cross(Vector3.up, d) * sensRode;
        float ecart = Mathf.Clamp((dist - 6f) / 2f, -1f, 1f);
        Vector3 dir = (cote + d * ecart * 0.9f).normalized;
        if (Salle != null && Salle.Place(transform.position, dir, 1.5f) < 1f) { sensRode = -sensRode; dir = (-cote + d * ecart * 0.9f).normalized; }
        Vector3 v = GarderDansLaSalle(dir * vitesseEsquive * (elan ? 1.4f : 1f) * MultiplicateurVitesse, 1.5f);
        if (v.sqrMagnitude > 0.01f) TournerVers(v, rotationMagicien);
        Vitesse(1f);
        return v;
    }

    Vector3 AttenteDragon(Vector3 vers, float dist)
    {
        Vector3 v = Roder(vers, dist);
        if (t < attenteVoulue) return v;
        float angle = Vector3.Angle(transform.forward, vers);
        int proches = LutinsProches(rayonPietinement + 1f);
        var choix = new List<(Etat, float)>();
        if (dist < porteeSouffle && angle < 50f) choix.Add((Etat.Souffle, 0.4f));
        choix.Add((Etat.Ciel, elementaires.Count < maxElementaires ? 0.25f : 0.08f));
        if (dist < 13f) choix.Add((Etat.Queue, angle > 100f ? 0.6f : 0.2f));
        if (dist > 5.5f) choix.Add((Etat.Charge, dist > 9f ? 0.45f : 0.3f));
        if (dist < rayonPietinement + 1.5f) choix.Add((Etat.Pietinement, proches > 1 ? 0.55f : 0.35f));
        Lateral(false);
        Vitesse(0f);
        Lancer(Tirer(choix));
        return Vector3.zero;
    }

    int LutinsProches(float rayon)
    {
        var m = LutinsManager.Instance;
        if (m == null) return 0;
        int n = 0;
        foreach (var p in m.Players)
            if (p != null && !p.IsDead && Plat(p.transform.position - transform.position).magnitude < rayon) n++;
        return n;
    }

    Vector3 AttenteMagicien(Vector3 vers, float dist)
    {
        if (t < attenteVoulue) return Esquiver(vers, dist);
        Vitesse(0f);
        var choix = new List<(Etat, float)>();
        if (invoquees.Count == 0 && recharge <= 0f && statues.Length > 0) choix.Add((Etat.Invocation, 0.3f));
        choix.Add((Etat.Colonne, dist > 5f ? 0.5f : 0.3f));
        choix.Add((Etat.Ruee, dist > 5f ? 0.35f : 0.6f));
        Lancer(Tirer(choix));
        return Vector3.zero;
    }

    // Tirage pondéré ; la même attaque ne revient pas trois fois de suite.
    Etat Tirer(List<(Etat, float)> choix)
    {
        if (choix.Count > 1 && derniere == avantDerniere) choix.RemoveAll(c => c.Item1 == derniere && choix.Count > 1);
        float total = 0f;
        foreach (var c in choix) total += c.Item2;
        float r = Random.value * total;
        foreach (var c in choix) { if ((r -= c.Item2) <= 0f) return c.Item1; }
        return choix[choix.Count - 1].Item1;
    }

    void Lancer(Etat e)
    {
        avantDerniere = derniere; derniere = e;
        Debut(e);
        Lateral(false);
        switch (e)
        {
            case Etat.Souffle: Declencher("Souffle"); touches.Clear(); prochainTick = 0f; break;
            case Etat.Ciel: Declencher("Ciel"); break;
            case Etat.Queue: Declencher("Queue"); break;
            case Etat.Charge: Declencher("Charge"); couloir.gameObject.SetActive(true); dirCharge = transform.forward; break;
            case Etat.Pietinement: Declencher("Pietinement"); break;
            case Etat.Colonne: solJoue = false; ligne.gameObject.SetActive(true); if (cible != null) pointColonne = cible.transform.position; break;
            case Etat.Invocation: Declencher("Invocation"); recharge = 8f; break;
            case Etat.Ruee: break;
        }
    }

    void Debut(Etat e) { etat = e; t = 0f; impact = false; }

    // Fin d'une attaque du dragon : une fois sur trois il enchaîne aussitôt sur une autre.
    void Enchainer(float repos)
    {
        if (!phase2 && Random.value < 0.33f) { Repos(0.15f); attenteVoulue = 0f; return; }
        Repos(repos);
    }

    bool rodeEnRepos = true;

    void Repos(float duree, bool roder = true)
    {
        etat = Etat.Repos; t = 0f; dureeRepos = duree;
        rodeEnRepos = roder;
        if (cone != null) cone.gameObject.SetActive(false);
        if (cercle != null) cercle.gameObject.SetActive(false);
        if (couloir != null) couloir.gameObject.SetActive(false);
        if (ligne != null) ligne.gameObject.SetActive(false);
        if (souffle != null && souffle.isEmitting) souffle.Stop();
        Vitesse(0f);
        Lateral(false);
        // Pendant les pauses un peu longues, il grogne et souffle de la fumée par les naseaux.
        grogne = false;
        if (!phase2 && roder && duree >= 0.5f && Random.value < 0.4f) { grogne = true; rodeEnRepos = false; Declencher("Grogne"); }
    }

    void TournerVers(Vector3 direction, float degresParSeconde)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        var voulu = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, voulu, degresParSeconde * Time.deltaTime / Ralenti);
    }

    // ---------------- Attaques du dragon ----------------

    void Start()
    {
        souffle = EffetsBoss.Souffle(teteDragon != null ? teteDragon : transform, materiauFeu);
    }

    Vector3 OrigineSouffle
    {
        get
        {
            var p = teteDragon != null ? teteDragon.position : transform.position + transform.forward * 4f;
            p.y = transform.position.y;
            return p;
        }
    }

    void BlesserCone()
    {
        var m = LutinsManager.Instance;
        if (m == null) return;
        Vector3 o = OrigineSouffle - transform.forward * 1.5f;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead || p.IsInvincible) continue;
            Vector3 d = Plat(p.transform.position - o);
            if (d.magnitude > porteeSouffle + 1.5f || Vector3.Angle(transform.forward, d) > angleSouffle + 4f) continue;
            p.TakeDamage(degatsSouffle * FacteurDifficulte, o);
        }
    }

    // Fumée qui sort des naseaux (grognement).
    void Fumer()
    {
        if (teteDragon == null) return;
        Vector3 nez = teteDragon.position + transform.forward * 1.1f;
        FumeeEteinte.Creer(nez + transform.right * 0.15f, 0.7f, 0f);
        FumeeEteinte.Creer(nez - transform.right * 0.15f, 0.7f, 0.05f);
    }

    void CracherAuCiel()
    {
        Vector3 depart = teteDragon != null ? teteDragon.position : transform.position + Vector3.up * 7f;
        Vector3 centre = cible != null ? cible.transform.position : transform.position + transform.forward * 6f;
        var points = new List<Vector3> { centre };
        var m = LutinsManager.Instance;
        if (m != null)
            foreach (var p in m.Players)
                if (p != null && !p.IsDead && p != cible && points.Count < 3) points.Add(p.transform.position);
        while (points.Count < 3)
        {
            Vector2 c = Random.insideUnitCircle.normalized * Random.Range(3f, 6f);
            points.Add(centre + new Vector3(c.x, 0f, c.y));
        }
        for (int i = 0; i < points.Count; i++)
        {
            var pt = points[i];
            if (Salle != null) pt = Salle.Ramener(pt, rayonFlamme + 0.6f);   // Roman : jamais hors de la salle
            pt.y = transform.position.y;
            FlammeTombante.Lancer(depart, pt, 1.5f + i * 0.25f, degatsFlamme * FacteurDifficulte, rayonFlamme, materiauFeu,
                                  point => FaireJaillir(point));
        }
        LutinCamera.Shake(0.25f);
    }

    void FaireJaillir(Vector3 point)
    {
        if (elementaire == null || phase2 || EstMort || elementaires.Count >= maxElementaires) return;
        var parent = Salle != null ? Salle.transform : transform.parent;
        var e = Instantiate(elementaire, point, Quaternion.LookRotation(Plat(point - transform.position) + Vector3.forward * 0.001f), parent);
        elementaires.Add(e);
        if (Salle != null) Salle.AjouterEnnemi(e);
        e.Reveiller();
        StartCoroutine(Grandir(e.transform, 0.35f));
    }

    static IEnumerator Grandir(Transform tr, float duree)
    {
        Vector3 taille = tr.localScale;
        for (float k = 0f; k < 1f && tr != null; k += Time.deltaTime / duree)
        {
            tr.localScale = taille * Mathf.SmoothStep(0.2f, 1f, k);
            yield return null;
        }
        if (tr != null) tr.localScale = taille;
    }

    void AbattreQueue()
    {
        Vector3 bout = masseQueue != null ? masseQueue.position : transform.position - transform.forward * 10f;
        Vector3 milieu = milieuQueue != null ? milieuQueue.position : transform.position - transform.forward * 5f;
        bout.y = milieu.y = transform.position.y;
        float d = degatsQueue * FacteurDifficulte;
        touches.Clear();
        BlesserLutinsAutour(bout, rayonQueue, d, touches);
        for (int i = 0; i <= 4; i++) BlesserLutinsAutour(Vector3.Lerp(milieu, bout, i / 4f), 1.4f, d, touches);
        ImpactBouclier.Creer(bout, Plat(bout - transform.position).normalized, rayonQueue * 1.6f, 0.45f, 0f);
        ImpactsGobelins.Pave(bout, rayonQueue);
        LutinCamera.Shake(0.7f);
        HitStop.Declencher(0.06f);
    }

    // Il retombe de tout son poids : onde de choc autour de ses pattes avant.
    void Pietiner()
    {
        Vector3 centre = transform.position + transform.forward * rayonDragon * 0.5f;
        touches.Clear();
        BlesserLutinsAutour(centre, rayonPietinement, degatsPietinement * FacteurDifficulte, touches);
        ImpactBouclier.Creer(centre, transform.forward, rayonPietinement * 1.2f, 0.5f, 0f);
        ImpactsGobelins.Pave(centre, rayonPietinement * 0.6f);
        LutinCamera.Shake(0.9f);
        HitStop.Declencher(0.07f);
    }

    // 75 % : la pierre se fissure, le feu apparaît dans les fissures.
    void Abimer()
    {
        abime = true;
        if (corpsNeuf != null) corpsNeuf.enabled = false;
        if (corpsAbime != null) { corpsAbime.enabled = true; rendu = corpsAbime; }
        LutinCamera.Shake(0.5f);
        if (teteDragon != null) FumeeEteinte.Creer(transform.position + Vector3.up * 4f, 2.5f, 0f);
    }

    // 50 % : il vacille, puis explose (Exploser).
    void Briser()
    {
        Repos(0f, false);
        grogne = false;
        Debut(Etat.Brisure);
        foreach (var e in elementaires) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        Declencher("Brisure");
    }

    void Exploser()
    {
        // L'étoile s'arrache du thorax avant que la pierre vole en éclats.
        if (etoile != null) etoile.VolerVers(mainMagicien, 1.3f, tailleEtoileMain);
        BrisurePierre.BriserGeant(dragon != null ? dragon : gameObject, 140, 1.1f, 1.5f);
        if (dragon != null) StartCoroutine(Desactiver(dragon));
        LutinCamera.Shake(1f);
        HitStop.Declencher(0.1f);
        FumeeEteinte.Creer(transform.position + Vector3.up * 2f, 4f, 0f);
        Gabarit(rayonMagicien, hauteurMagicien);
        vitesseRotation = rotationMagicien;
        if (magicien != null)
        {
            magicien.transform.localScale = Vector3.one * 0.05f;
            magicien.SetActive(true);
            if (corpsMagicien != null) rendu = corpsMagicien;
        }
        phase2Visuel = true;
        Debut(Etat.Apparition);
        if (animMagicien != null) animMagicien.SetTrigger("Apparition");
    }

    bool phase2Visuel;

    static IEnumerator Desactiver(GameObject go)
    {
        yield return null;
        if (go != null) go.SetActive(false);
    }

    // ---------------- Attaques du magicien ----------------

    void Invoquer()
    {
        if (statues == null || statues.Length == 0) return;
        var parent = Salle != null ? Salle.transform : transform.parent;
        int premier = Random.Range(0, statues.Length);
        int second = statues.Length > 1 ? (premier + Random.Range(1, statues.Length)) % statues.Length : premier;
        int[] tirage = { premier, second };
        for (int i = 0; i < 2; i++)
        {
            var modele = statues[tirage[i]];
            if (modele == null) continue;
            Vector3 cote = transform.right * (i == 0 ? -3f : 3f) + transform.forward * 1.5f;
            Vector3 pos = transform.position + cote;
            var e = Instantiate(modele, pos, transform.rotation, parent);
            invoquees.Add(e);
            if (Salle != null) Salle.AjouterEnnemi(e);
            StartCoroutine(SortirDuSol(e, pos));
        }
        LutinCamera.Shake(0.4f);
    }

    IEnumerator SortirDuSol(Ennemi e, Vector3 pos)
    {
        e.enabled = false;
        var cc = e.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        ImpactsGobelins.Pave(pos, 1.6f);
        for (float k = 0f; k < 1f && e != null; k += Time.deltaTime / 0.8f)
        {
            e.transform.position = pos + Vector3.down * (2.4f * (1f - Mathf.SmoothStep(0f, 1f, k)));
            yield return null;
        }
        if (e == null) yield break;
        e.transform.position = pos;
        if (cc != null) cc.enabled = true;
        e.enabled = true;
        e.Reveiller();
    }

    protected override void OnMort()
    {
        Repos(0f, false);
        grogne = false;
        foreach (var e in invoquees) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        foreach (var e in elementaires) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        if (dague != null) dague.SetActive(false);
        if (animMagicien != null && phase2Visuel) animMagicien.SetTrigger("Mort");
        LutinCamera.Shake(0.8f);
        StartCoroutine(DernieresParoles());
    }

    // Il s'effondre, prononce ses dernières paroles (partie en pause), puis part en fumée ; l'étoile vole aux lutins.
    IEnumerator DernieresParoles()
    {
        yield return new WaitForSeconds(1.2f);
        bool fini = repliquesMort == null || repliquesMort.Length == 0;
        if (!fini) DialogueBoss.Ouvrir(repliquesMort, () => fini = true);
        while (!fini) yield return null;
        yield return new WaitForSeconds(0.4f);
        var mat = Resources.Load<Material>("Effets/Volute");
        FumeeMort.Creer(transform.position + Vector3.up * 1f, mat, 1.4f);
        if (magicien != null) magicien.SetActive(false);
        // Roman (14/12) : l'étoile vole jusque dans les mains du lutin le plus proche, puis l'écran de victoire.
        var mur = Salle != null ? Salle.GetComponentInChildren<Etoile>() : null;
        var lutin = LutinLePlusProche(etoile != null ? etoile.transform.position : transform.position);
        if (etoile != null && lutin != null)
        {
            etoile.VolerVers(lutin.transform, 1.3f, 0.45f);
            etoile.hauteur = 1.0f;
            yield return new WaitForSeconds(1.9f);
        }
        if (mur != null && lutin != null && !mur.EstPrise) mur.Interact(lutin);   // étoile comptée, escalier (et grande porte) ouverts
        bool ferme = false;
        VictoireEtoile.Montrer(mur != null ? mur.NumeroEtage : 1, () => ferme = true);
        while (!ferme) yield return null;
        if (etoile != null)
        {
            var mat2 = Resources.Load<Material>("Effets/Volute");
            FumeeMort.Creer(etoile.transform.position, mat2, 0.5f);
            Destroy(etoile.gameObject);
        }
    }

    static PlayerStats LutinLePlusProche(Vector3 depuis)
    {
        var m = LutinsManager.Instance;
        if (m == null) return null;
        PlayerStats meilleur = null;
        float d = float.MaxValue;
        foreach (var p in m.Players)
        {
            if (p == null || p.IsDead) continue;
            float dp = (p.transform.position - depuis).sqrMagnitude;
            if (dp < d) { d = dp; meilleur = p; }
        }
        return meilleur;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (souffle != null) souffle.Stop();
    }
}
