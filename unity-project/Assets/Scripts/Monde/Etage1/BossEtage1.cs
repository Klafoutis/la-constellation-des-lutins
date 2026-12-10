using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Boss de l'étage 1, en deux phases sur une seule barre de vie.
//  Phase 1 — le dragon de pierre (wyvern géante, statue animée par le magicien) :
//   - souffle : il inspire (annonce : cône au sol), puis crache un cône de feu droit devant lui ;
//   - feu au ciel : il crache vers le haut, trois flammes retombent (points de chute marqués au sol) et chaque
//     flamme fait jaillir un élémentaire de feu (nombre d'élémentaires vivants limité) ;
//   - queue : il tourne le dos au lutin, lève la queue puis l'abat (coup vertical : la queue et sa masse frappent).
//   À 75 % de vie, la pierre se fissure (maillage abîmé, le feu brille dans les fissures).
//  À 50 % : il vacille et explose en mille morceaux ; un magicien surgit des débris ; dialogue (partie en pause).
//  Phase 2 — le magicien (frère mal-aimé de la magicienne, l'étoile augmente ses pouvoirs) :
//   - colonne : il touche le sol, une colonne de roche jaillit et file en ligne droite jusqu'à l'endroit du lutin ;
//   - invocation : deux statues au hasard sortent du sol (pas d'autres tant que les deux sont debout) ;
//   - dague : il court (jambes très rapides) jusqu'au lutin, sort une dague de sa cape et frappe en combo de 3 coups.
public class BossEtage1 : BossBase
{
    enum Etat { Intro, Attente, Souffle, Ciel, Queue, Brisure, Apparition, Dialogue, Colonne, Invocation, Ruee, Dague, Repos }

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
    [SerializeField] Ennemi elementaire;
    [SerializeField] int maxElementaires = 4;
    [SerializeField] Material materiauFeu;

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

    [Header("Dialogue (textes provisoires, à écrire avec Roman)")]
    [SerializeField] DialogueBoss.Replique[] repliques = new DialogueBoss.Replique[0];

    Etat etat = Etat.Intro;
    float t, dureeRepos = 1f, recharge;
    bool phase2, abime, impact;
    int coupsDague;
    bool solJoue;
    Etat derniere, avantDerniere;
    Vector3 pointColonne;
    ParticleSystem souffle;
    Transform cone, ligne;
    readonly List<Ennemi> elementaires = new List<Ennemi>();
    readonly List<Ennemi> invoquees = new List<Ennemi>();
    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();
    float prochainTick;

    public override string NomAffiche => phase2 ? nomMagicien : nomDragon;
    protected override bool Invulnerable => etat == Etat.Brisure || etat == Etat.Apparition || etat == Etat.Dialogue;
    protected override float PlancherVie => phase2 ? float.MinValue : vieDepart * 0.5f;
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
        ligne = EffetsBoss.Ligne(transform);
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
        etat = Etat.Intro; t = 0f;
        Declencher("Rugir");
        LutinCamera.Shake(0.5f);
    }

    Animator Anim => phase2 ? animMagicien : animDragon;
    void Declencher(string nom) { var a = Anim; if (a != null && a.isActiveAndEnabled) a.SetTrigger(nom); }
    void Vitesse(float v) { var a = Anim; if (a != null && a.isActiveAndEnabled) a.SetFloat("Vitesse", v); }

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
            case Etat.Intro:
                if (t >= 2.2f) Repos(0.4f);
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
                if (t >= 2.6f) Repos(1.0f);
                break;

            case Etat.Ciel:
                if (t < 0.7f) TournerVers(vers, rotationDragon);
                if (!impact && t >= 0.87f) { impact = true; CracherAuCiel(); }
                if (t >= 2.2f) Repos(1.2f);
                break;

            case Etat.Queue:
                if (t < 0.7f) TournerVers(-vers, 220f);          // il tourne le dos au lutin
                if (!impact && t >= 1.0f) { impact = true; AbattreQueue(); }
                if (t >= 1.9f) Repos(1.2f);
                break;

            case Etat.Brisure:
                if (t >= 1.6f) Exploser();
                break;

            case Etat.Apparition:
                if (magicien != null) magicien.transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, Mathf.Clamp01(t / 1.2f));
                if (t >= 1.5f)
                {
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
                v = vers.normalized * vitesseMagicien * MultiplicateurVitesse;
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

            default:
                if (t >= dureeRepos) { etat = Etat.Attente; t = 0f; }
                break;
        }
        return v;
    }

    // Le boss n'utilise pas l'attaque de base (voir Comportement).
    protected override void Attaquer() { }

    // ---------------- Choix des attaques ----------------

    Vector3 AttenteDragon(Vector3 vers, float dist)
    {
        TournerVers(vers, rotationDragon);
        bool loin = dist > porteeSouffle * 0.8f;
        Vitesse(loin ? 1f : 0f);
        if (t < 1.0f) return loin ? transform.forward * vitesseDragon * MultiplicateurVitesse : Vector3.zero;
        float angle = Vector3.Angle(transform.forward, vers);
        var choix = new List<(Etat, float)>();
        if (dist < porteeSouffle && angle < 50f) choix.Add((Etat.Souffle, 0.45f));
        choix.Add((Etat.Ciel, elementaires.Count < maxElementaires ? 0.3f : 0.1f));
        if (dist < 13f) choix.Add((Etat.Queue, angle > 100f ? 0.6f : 0.25f));
        if (loin && t < 3.5f) return transform.forward * vitesseDragon * MultiplicateurVitesse;
        Vitesse(0f);
        Lancer(Tirer(choix));
        return Vector3.zero;
    }

    Vector3 AttenteMagicien(Vector3 vers, float dist)
    {
        TournerVers(vers, rotationMagicien);
        Vitesse(0f);
        if (t < 0.5f) return Vector3.zero;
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
        switch (e)
        {
            case Etat.Souffle: Declencher("Souffle"); touches.Clear(); prochainTick = 0f; break;
            case Etat.Ciel: Declencher("Ciel"); break;
            case Etat.Queue: Declencher("Queue"); break;
            case Etat.Colonne: solJoue = false; ligne.gameObject.SetActive(true); if (cible != null) pointColonne = cible.transform.position; break;
            case Etat.Invocation: Declencher("Invocation"); recharge = 8f; break;
            case Etat.Ruee: break;
        }
    }

    void Debut(Etat e) { etat = e; t = 0f; impact = false; }

    void Repos(float duree)
    {
        etat = Etat.Repos; t = 0f; dureeRepos = duree;
        if (cone != null) cone.gameObject.SetActive(false);
        if (ligne != null) ligne.gameObject.SetActive(false);
        if (souffle != null && souffle.isEmitting) souffle.Stop();
        Vitesse(0f);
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
            var pt = points[i]; pt.y = transform.position.y;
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
        Repos(0f);
        Debut(Etat.Brisure);
        foreach (var e in elementaires) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        Declencher("Brisure");
    }

    void Exploser()
    {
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
        Repos(0f);
        foreach (var e in invoquees) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        foreach (var e in elementaires) if (e != null && !e.EstMort) e.TakeHit(99999f, null);
        if (dague != null) dague.SetActive(false);
        if (animMagicien != null && phase2Visuel) animMagicien.SetTrigger("Mort");
        LutinCamera.Shake(0.8f);
        StartCoroutine(Disparaitre());
    }

    IEnumerator Disparaitre()
    {
        yield return new WaitForSeconds(1.6f);
        var mat = Resources.Load<Material>("Effets/Volute");
        FumeeMort.Creer(transform.position + Vector3.up * 1f, mat, 1.4f);
        if (magicien != null) magicien.SetActive(false);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (souffle != null) souffle.Stop();
    }
}
