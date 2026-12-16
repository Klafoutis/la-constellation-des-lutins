using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Boss de l'étage 2 : quatre chefs gobelins empilés sous un long manteau. Le chef du haut porte la couronne sertie
// de la deuxième étoile ; quand sa part de vie est épuisée, il disparaît et la couronne tombe sur la tête du suivant
// (pause invincible). Même vie pour chaque phase. Un modèle par phase (Chef_1 à Chef_4), un seul visible à la fois.
//   Phase 1 (marteau de fonte) : onde de choc, balayage, saut écrasant.
//   Phase 2 (fusil scié, grenades) : garde ses distances ; rafales de 2 tirs de 5 plombs puis recharge, grenade
//            empoisonnée qui laisse une flaque toxique.
//   Phase 3 (épée longue) : combo de 3 coups, fente, tourbillon.
//   Phase 4 (bâton de mage) : orbes chercheuses, salve en éventail, spirale d'orbes, rayon balayant, téléportations.
// Dialogues (provisoires) au début, avant la dernière phase et à la fin ; fin comme à l'étage 1 (l'étoile vole aux
// lutins, écran de victoire).
public class BossEtage2 : BossBase
{
    [Header("Chefs : un modèle par phase (Animator sur chacun)")]
    [SerializeField] GameObject[] chefs = new GameObject[4];
    [SerializeField] float[] hauteurs = { 3.2f, 2.5f, 1.9f, 1.2f };
    [SerializeField] float[] rayons = { 0.85f, 0.8f, 0.75f, 0.6f };

    [Header("Projectiles")]
    [SerializeField] Projectile plomb;
    [SerializeField] ProjectileEnCloche grenade;
    [SerializeField] Material materiauOrbe;

    [Header("Dégâts (multipliés par la difficulté)")]
    [SerializeField] float degatsMarteau = 8f;
    [SerializeField] float degatsOnde = 5f;
    [SerializeField] float degatsPlomb = 3f;
    [SerializeField] float degatsGrenade = 4f;
    [SerializeField] float degatsEpee = 6f;
    [SerializeField] float degatsOrbe = 4f;
    [SerializeField] float degatsRayon = 6f;

    [Header("Dialogues (textes provisoires)")]
    [SerializeField] DialogueBoss.Replique[] repliquesDebut = new DialogueBoss.Replique[0];
    [SerializeField] DialogueBoss.Replique[] repliquesDerniere = new DialogueBoss.Replique[0];
    [SerializeField] DialogueBoss.Replique[] repliquesMort = new DialogueBoss.Replique[0];

    int chef;                     // 0 : pile de 4 ... 3 : le dernier chef seul
    Animator anim;
    bool transition, enDialogue;
    Vector3 voulu;                // déplacement voulu, réglé par les attaques
    Transform disque, cone, ligne, coneFusil, coneEstoc;
    readonly List<GameObject> crees = new List<GameObject>();
    readonly HashSet<PlayerStats> touches = new HashSet<PlayerStats>();

    public override bool CiblePrioritaire => true;
    protected override bool Invulnerable => transition || enDialogue || surTrone;
    // Sa vie ne descend pas sous le seuil du chef en cours : le coup qui l'y amène fait tomber la couronne.
    public override float[] SeuilsPhases => seuils;
    static readonly float[] seuils = { 0.75f, 0.5f, 0.25f };
    public override int PhaseActuelle => chef;
    protected override float PlancherVie => chef < 3 ? vieDepart * (3 - chef) / 4f : float.MinValue;
    float Ralenti => (1f + EffetsBonus.RalentissementAttaquesEnnemis) / Mathf.Max(0.1f, MultiplicateurVitesse);
    float D(float d) => d * FacteurDifficulte;

    void Reset()
    {
        vieMax = 800f;
        degats = 20f;
        vitesse = 2.6f;
        forceRecul = 0f;
        dureeEtourdi = 0f;
        nomAffiche = "Les quatre chefs gobelins";
    }

    protected override void Awake()
    {
        base.Awake();
        disque = EffetsBoss.Cone(transform, 1f, 180f, 1.5f);
        cone = EffetsBoss.Cone(transform, 1f, 70f, 1.5f);
        coneFusil = EffetsBoss.Cone(transform, 1f, 18f, 1.5f);   // ouverture réelle de la décharge
        coneEstoc = EffetsBoss.Cone(transform, 1f, 35f, 1.5f);   // 3e coup du combo, plus étroit
        ligne = EffetsBoss.Ligne(transform);
        basePos = new Vector3[chefs.Length];
        baseRot = new Quaternion[chefs.Length];
        for (int k = 0; k < chefs.Length; k++)
            // relevé de 8 cm : les dalles de la salle dépassent du sol physique (pieds et traîne du manteau dessus)
            if (chefs[k] != null) { basePos[k] = chefs[k].transform.localPosition + Vector3.up * 0.08f; baseRot[k] = chefs[k].transform.localRotation; }
        Trainees();
        MontrerChef(0);
        Touche += _ => { Rebond(0.45f); Recul(0.14f); };
    }

    // ---------------------------------------------------------------- dynamisme du modèle (Roman, 16/12)
    // Rebond : écrasement (force > 0) ou étirement (force < 0) qui oscille et s'amortit.
    // Charge : il se tasse pendant qu'une attaque s'annonce, puis se détend d'un coup quand elle part.
    // Recul : le modèle part un instant en arrière (coup reçu, tir). Il penche dans le sens de sa course.
    Vector3[] basePos;
    Quaternion[] baseRot;
    float rebondT = 9f, rebondForce, reculModele, penche, charge, prochainPas;
    TrailRenderer[] trainees;
    float traineeJusqua;
    static readonly HashSet<string> SansTrainee = new HashSet<string> { "Entree", "Mort", "Tir", "Recharge", "Garde", "Spirale", "Rayon", "Bond", "Grenade", "Pluie" };

    void Rebond(float force) { rebondT = 0f; rebondForce = force; }
    void Recul(float d) { reculModele = Mathf.Max(reculModele, d); }

    void LateUpdate()
    {
        var m = chefs[chef];
        if (m == null || EstMort) return;
        float dt = Time.deltaTime;
        rebondT += dt;
        float k = rebondT < 0.7f ? rebondForce * 0.11f * Mathf.Exp(-rebondT * 6f) * Mathf.Cos(rebondT * 26f) : 0f;
        k += charge * 0.07f;
        m.transform.localScale = new Vector3(1f + k * 0.55f, 1f - k, 1f + k * 0.55f);
        reculModele = Mathf.Lerp(reculModele, 0f, 1f - Mathf.Exp(-dt * 10f));
        float vit = Plat(voulu).magnitude;
        penche = Mathf.Lerp(penche, Mathf.Clamp(vit * 2.2f, 0f, 14f), 1f - Mathf.Exp(-dt * 8f));
        m.transform.localPosition = basePos[chef] + Vector3.back * reculModele + (chef == 0 ? decalAssis : Vector3.zero);
        TenirLivre();
        m.transform.localRotation = Quaternion.AngleAxis(penche, Vector3.right) * baseRot[chef];
        if (trainees[chef] != null) trainees[chef].emitting = Time.time < traineeJusqua;
        // poussière sous les pieds quand il court ou bondit
        if (vit > 2.6f && Time.time >= prochainPas)
        {
            prochainPas = Time.time + Mathf.Clamp(1.1f / vit, 0.08f, 0.3f);
            EffetsChefs.Poussiere(transform.position - Plat(voulu).normalized * 0.4f, 0.45f, 3);
        }
    }

    // Traînée lumineuse au bout du marteau, de l'épée et du bâton pendant les coups.
    void Trainees()
    {
        trainees = new TrailRenderer[chefs.Length];
        var couleurs = new[] { new Color(1f, 0.82f, 0.55f, 0.75f), default(Color), new Color(0.75f, 0.9f, 1f, 0.85f), new Color(0.8f, 0.55f, 1f, 0.85f) };
        var largeurs = new[] { 0.55f, 0f, 0.35f, 0.3f };
        for (int i = 0; i < chefs.Length; i++)
        {
            if (chefs[i] == null || largeurs[i] <= 0f) continue;
            MeshFilter arme = null;
            Transform main = null;
            foreach (var mf in chefs[i].GetComponentsInChildren<MeshFilter>(true))
                if (mf.name == "Marteau" || mf.name == "Epee" || mf.name == "Baton") arme = mf;
            foreach (var t in chefs[i].GetComponentsInChildren<Transform>(true)) if (t.name == "handslot.r") main = t;
            if (arme == null || arme.sharedMesh == null) continue;
            // bout de l'arme : des six extrémités de sa boîte, celle qui est la plus loin de la main
            var b = arme.sharedMesh.bounds;
            Vector3 mainLoc = main != null ? arme.transform.InverseTransformPoint(main.position) : Vector3.zero;
            Vector3 bout = b.center;
            float loin = -1f;
            for (int axe = 0; axe < 3; axe++)
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    var p = b.center;
                    p[axe] += sgn * b.extents[axe] * 0.9f;
                    float d = (p - mainLoc).sqrMagnitude;
                    if (d > loin) { loin = d; bout = p; }
                }
            var go = new GameObject("Trainee");
            go.transform.SetParent(arme.transform, false);
            go.transform.localPosition = bout;
            var tr = go.AddComponent<TrailRenderer>();
            tr.sharedMaterial = EffetsChefs.Bande(couleurs[i]);
            tr.time = 0.16f;
            tr.minVertexDistance = 0.04f;
            tr.widthMultiplier = largeurs[i];
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.emitting = false;
            trainees[i] = tr;
        }
    }

    void MontrerChef(int i)
    {
        chef = i;
        for (int k = 0; k < chefs.Length; k++) if (chefs[k] != null) { chefs[k].SetActive(k == i); chefs[k].transform.localScale = Vector3.one; if (basePos != null) chefs[k].transform.SetLocalPositionAndRotation(basePos[k], baseRot[k]); }
        anim = chefs[i] != null ? chefs[i].GetComponent<Animator>() : null;
        if (anim != null) anim.applyRootMotion = false;
        var r = chefs[i] != null ? chefs[i].GetComponentInChildren<SkinnedMeshRenderer>() : null;
        if (r != null) rendu = r;
        corps.radius = rayons[i];
        corps.height = hauteurs[i];
        corps.center = new Vector3(0f, hauteurs[i] * 0.5f + corps.skinWidth, 0f);
    }

    void Declencher(string nom)
    {
        if (anim != null && anim.isActiveAndEnabled) anim.SetTrigger(nom);
        if (!SansTrainee.Contains(nom)) traineeJusqua = Time.time + 0.9f;
        if (nom == "Orbe" || nom == "Salve" || nom == "Meteores" || nom == "Grenade" || nom == "Pluie") Rebond(-0.6f);
    }
    void Allure(float v) { if (anim != null && anim.isActiveAndEnabled) anim.SetFloat("Vitesse", v); }

    public override void Reveiller()
    {
        bool premier = !EstReveille;
        base.Reveiller();
        if (premier && EstReveille) StartCoroutine(surTrone ? Intro() : Combat());
    }

    protected override Vector3 Comportement()
    {
        var v = voulu;
        Allure(sautTrone ? 0f : Plat(v).magnitude);
        if (!sautTrone && Salle != null && v.sqrMagnitude > 0.0001f && Salle.Place(transform.position, v, rayons[chef] + 0.6f) < 0.3f) v = Vector3.zero;
        return v;
    }

    // ---------------------------------------------------------------- trône de la bibliothèque (Roman, 16/12)
    // Dans la bibliothèque des gnomes, la pile attend assise sur le trône de livres, le chef du haut plongé dans un
    // livre (à l'envers). Quand un lutin approche : il jette le livre, tire le marteau du sac et bondit du trône.
    bool surTrone, sautTrone, lecture;
    SalleBibliotheque bibliotheque;
    Vector3 decalAssis;
    Transform livre, mainG, mainD, teteChef;
    Renderer marteau;
    [SerializeField] float distanceReveilTrone = 8.5f;

    void Start()
    {
        bibliotheque = SalleBibliotheque.De(this);
        if (bibliotheque == null || anim == null) return;
        foreach (var r in chefs[0].GetComponentsInChildren<Renderer>(true)) if (r.name == "Marteau") marteau = r;
        foreach (var t in chefs[0].GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "hand.l") mainG = t;
            else if (t.name == "hand.r") mainD = t;
            else if (t.name == "head") teteChef = t;
        }
        bool aClip = false;
        foreach (var c in anim.runtimeAnimatorController.animationClips) if (c.name == "Trone") aClip = true;
        if (!aClip) return;
        surTrone = lecture = true;
        corps.enabled = false;
        transform.SetPositionAndRotation(bibliotheque.PointTrone, bibliotheque.transform.rotation * Quaternion.Euler(0f, 180f, 0f));
        corps.enabled = true;
        anim.Play("Trone", 0, 0f);
        anim.Update(0f);
        // le modèle descend pour que le bassin du porteur repose sur l'assise (le boss est posé sur son dessus)
        Transform hanches = null;
        foreach (var t in chefs[0].GetComponentsInChildren<Transform>(true)) if (t.name == "hips") { hanches = t; break; }
        if (hanches != null) decalAssis = Vector3.up * (0.14f - (hanches.position.y - transform.position.y - 0.08f));
        if (marteau != null) marteau.forceRenderingOff = true;   // (pas enabled : l'animation le rallume)
        var l = bibliotheque.LivreLecture;
        if (l != null) { livre = l.transform; livre.gameObject.SetActive(true); }
    }

    bool LutinPresDuTrone()
    {
        var m = LutinsManager.Instance;
        if (m == null) return false;
        foreach (var p in m.Players)
            if (p != null && !p.IsDead && Plat(p.transform.position - transform.position).magnitude < distanceReveilTrone) return true;
        return false;
    }

    IEnumerator Intro()
    {
        float attente = 0f;
        while (!LutinPresDuTrone() && attente < 14f) { attente += Time.deltaTime; yield return null; }
        yield return Dialogue(repliquesDebut);           // toujours assis, le livre à la main
        Declencher("Lever");                              // images 0-46 à 24 i/s
        yield return new WaitForSeconds(0.25f);
        lecture = false;
        if (livre != null) StartCoroutine(JeterLivre());
        yield return new WaitForSeconds(0.42f);
        // bond (images 16 à 32) : il avance au-dessus du bord du trône et retombe au sol, le marteau sort du sac
        sautTrone = true;
        Vector3 depart = transform.position, arrivee = bibliotheque.PointReception;
        Vector3 d0 = decalAssis;
        float t = 0f, duree = 0.67f;
        bool sorti = false;
        while (t < duree)
        {
            t += Time.deltaTime;
            voulu = Plat(arrivee - depart) / duree;
            decalAssis = Vector3.Lerp(d0, Vector3.zero, t / duree);
            if (!sorti && t > 0.3f)
            {
                sorti = true;
                if (marteau != null) marteau.forceRenderingOff = false;
                EffetsChefs.Poussiere(transform.position + Vector3.up * 2.2f - transform.forward * 0.4f, 0.5f, 6);
            }
            yield return null;
        }
        voulu = Vector3.zero;
        decalAssis = Vector3.zero;
        sautTrone = false;
        LutinCamera.Shake(0.5f);
        EffetsChefs.Poussiere(transform.position, 2f, 16);
        SalleBibliotheque.Souffle(transform.position, 2.5f);
        Rebond(1.2f);
        yield return new WaitForSeconds(0.6f);
        surTrone = false;
        yield return Combat(false);
    }

    // Le livre part en tournoyant et retombe ouvert par terre, devant le trône.
    IEnumerator JeterLivre()
    {
        livre.SetParent(transform.parent, true);
        Vector3 a = livre.position;
        Vector3 b = transform.position + transform.forward * 2.6f + transform.right * 1.3f;
        b.y = transform.parent != null ? transform.parent.position.y + 0.09f : 0.09f;
        Quaternion ra = livre.rotation, rb = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float k = t / 0.8f;
            livre.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
            livre.rotation = Quaternion.Slerp(ra, rb, k) * Quaternion.Euler(k * 540f, 0f, k * 200f) ;
            yield return null;
        }
        livre.SetPositionAndRotation(b, rb);
        SalleBibliotheque.Souffle(b, 0.6f);
    }

    // Le livre suit les mains du chef du haut (à l'envers) tant qu'il lit.
    void TenirLivre()
    {
        if (!lecture || livre == null || mainG == null || mainD == null) return;
        Vector3 milieu = (mainG.position + mainD.position) * 0.5f;
        Vector3 haut = teteChef != null ? (teteChef.position - milieu).normalized : Vector3.up;
        var avant = Vector3.ProjectOnPlane(transform.forward, haut);
        if (avant.sqrMagnitude < 1e-4f) avant = transform.forward;
        livre.SetPositionAndRotation(milieu + haut * 0.04f, Quaternion.LookRotation(avant, haut) * Quaternion.Euler(0f, 180f, 0f));
    }

    protected override void Attaquer() { }

    // ---------------------------------------------------------------- déroulé du combat
    IEnumerator Combat(bool entree = true)
    {
        if (entree) Declencher("Entree");
        if (entree) yield return Dialogue(repliquesDebut);   // (bibliothèque : dit sur le trône, avant le saut)
        yield return Pause(0.6f);
        while (!EstMort)
        {
            if (chef < 3 && vie <= PlancherVie + 0.01f) { yield return ChuteCouronne(); continue; }
            switch (chef)
            {
                case 0: yield return TourMarteau(); break;
                case 1: yield return TourFusil(); break;
                case 2: yield return TourEpee(); break;
                default: yield return TourBaton(); break;
            }
        }
    }

    IEnumerator Dialogue(DialogueBoss.Replique[] lignes)
    {
        if (lignes == null || lignes.Length == 0) yield break;
        enDialogue = true;
        bool fini = false;
        DialogueBoss.Ouvrir(lignes, () => fini = true);
        while (!fini) yield return null;
        enDialogue = false;
    }

    IEnumerator Pause(float s)
    {
        float t = 0f;
        while (t < s) { t += Time.deltaTime / Ralenti; yield return null; }
    }

    // Annonce au sol qui s'intensifie pendant s secondes, en suivant la cible si suivre est vrai.
    IEnumerator Annonce(Transform marque, float s, bool suivre)
    {
        marque.gameObject.SetActive(true);
        float t = 0f;
        while (t < s)
        {
            t += Time.deltaTime / Ralenti;
            if (suivre && cible != null) Tourner(Plat(cible.transform.position - transform.position));
            EffetsBoss.Pulser(marque, t / s);
            charge = Mathf.SmoothStep(0f, 1f, t / s);
            yield return null;
        }
        charge = 0f;
        Rebond(-0.9f);   // détente au moment où le coup part
        marque.gameObject.SetActive(false);
    }

    void Etendue(Transform marque, float r) => Etendue(marque, r, Vector3.zero);

    void Etendue(Transform marque, float r, Vector3 centre)
    {
        marque.localPosition = centre + new Vector3(0f, 0.1f, 0f);
        marque.localScale = Vector3.one * (r / 2.5f);   // la forme fait 2,5 m (portée 1 + 1,5)
    }

    Vector3 VersCible => cible != null ? Plat(cible.transform.position - transform.position) : transform.forward;
    float DistanceCible => VersCible.magnitude;

    // Approche (ou recul) jusqu'à la distance voulue, au plus s secondes.
    IEnumerator Aller(float distance, float s, float vitesseMul = 1f)
    {
        float t = 0f;
        while (t < s && cible != null)
        {
            t += Time.deltaTime;
            var d = VersCible;
            Tourner(d);
            float ecart = d.magnitude - distance;
            if (Mathf.Abs(ecart) < 0.4f) break;
            voulu = d.normalized * Mathf.Sign(ecart) * vitesse * vitesseMul * MultiplicateurVitesse;
            yield return null;
        }
        voulu = Vector3.zero;
    }

    // ---------------------------------------------------------------- phase 1 : marteau
    // Point où la tête du marteau frappe le sol (repère du boss : à sa droite, devant lui), mesuré sur les clips Blender.
    static readonly Vector3 PointImpact = new Vector3(0.95f, 0f, 1.9f);
    Vector3 Impact => transform.TransformPoint(PointImpact);
    // Les trois coups de marteau passent chacun leur tour (ordre mélangé à chaque cycle).
    readonly List<int> cycleMarteau = new List<int>();

    IEnumerator TourMarteau()
    {
        if (cycleMarteau.Count == 0)
        {
            cycleMarteau.AddRange(new[] { 0, 1, 2 });
            for (int i = 2; i > 0; i--) { int j = Random.Range(0, i + 1); int x = cycleMarteau[i]; cycleMarteau[i] = cycleMarteau[j]; cycleMarteau[j] = x; }
        }
        int coup = cycleMarteau[0];
        cycleMarteau.RemoveAt(0);
        if (coup == 2) yield return SautEcrasant();   // le saut part de loin : pas d'approche
        else
        {
            yield return Aller(coup == 0 ? 2.3f : 2.6f, 2.2f);
            if (coup == 0) yield return OndeDeChoc(); else yield return Balayage();
        }
        yield return Pause(0.9f);
    }

    IEnumerator OndeDeChoc()
    {
        Etendue(disque, 2f, PointImpact);
        Declencher("Onde");
        yield return Annonce(disque, 0.9f, true);
        Vector3 c = Impact;
        touches.Clear();
        BlesserLutinsAutour(c, 2f, D(degatsMarteau), touches);
        LutinCamera.Shake(0.6f);
        HitStop.Declencher(0.06f);
        ImpactBouclier.Creer(c, Plat(transform.forward), 2.6f, 0.35f, 0f);
        SalleBibliotheque.Souffle(c, 2f);
        Rebond(1.3f);
        EffetsChefs.Etincelles(c + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.45f), 20, 6f, 0.14f, 1.2f);
        yield return Pause(0.5f);
    }

    // Onde de choc de la réception du saut : un anneau qui part du point d'impact et s'étend au sol,
    // à sauter (esquiver) au bon moment. Les lutins déjà dans touches (frappés par l'impact) sont épargnés.
    IEnumerator Onde(Vector3 c, float depart)
    {
        var anneau = Anneau(c);
        float t = 0f;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            float rr = Mathf.Lerp(depart, 9f, t / 0.9f);
            anneau.localScale = new Vector3(rr * 2f, 1f, rr * 2f);
            foreach (var p in Lutins())
            {
                float d = Plat(p.transform.position - anneau.position).magnitude;
                if (Mathf.Abs(d - rr) < 0.5f && touches.Add(p)) p.TakeDamage(D(degatsOnde), anneau.position);
            }
            yield return null;
        }
        Destroy(anneau.gameObject);
    }

    // Le marteau rase le sol devant lui, de sa droite vers sa gauche, à environ 2,3 m.
    IEnumerator Balayage()
    {
        Etendue(cone, 3.2f, Vector3.zero);
        Declencher("Balayage");
        yield return Annonce(cone, 0.7f, true);
        BlesserCone(3.2f, 75f, D(degatsMarteau));
        ImpactsGobelins.Balayage(transform.position, transform.forward, 3.2f, 75f);
        Rebond(0.7f);
        LutinCamera.Shake(0.3f);
    }

    // Il bondit pour que son marteau retombe sur le lutin visé (la marque au sol est le point d'impact).
    IEnumerator SautEcrasant()
    {
        Vector3 depart = transform.position;
        Vector3 vise = cible != null ? cible.transform.position : depart + transform.forward * 5f;
        Vector3 dir = Plat(vise - depart);
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        Tourner(dir);
        transform.rotation = Quaternion.LookRotation(dir.normalized);
        Vector3 arrivee = vise - transform.rotation * PointImpact;
        if (Salle != null) arrivee = Salle.Ramener(arrivee, rayons[chef] + 0.8f);
        Vector3 point = arrivee + transform.rotation * PointImpact;
        var marque = Disque(point, 2.4f);
        Declencher("Saut");
        yield return Pause(0.45f);
        Rebond(-1.4f);
        EffetsChefs.Poussiere(transform.position, 1.2f, 10);
        float t = 0f, duree = 0.9f;
        while (t < duree)
        {
            t += Time.deltaTime / Ralenti;
            EffetsBoss.Pulser(marque, t / duree);
            voulu = Plat(arrivee - depart) / duree;
            yield return null;
        }
        voulu = Vector3.zero;
        Destroy(marque.gameObject);
        touches.Clear();
        BlesserLutinsAutour(Impact, 2.4f, D(degatsMarteau) * 1.2f, touches);
        LutinCamera.Shake(0.8f);
        HitStop.Declencher(0.08f);
        ImpactBouclier.Creer(Impact, Plat(transform.forward), 3f, 0.4f, 0f);
        SalleBibliotheque.Souffle(Impact, 2.4f);
        Rebond(1.6f);
        EffetsChefs.Etincelles(Impact + Vector3.up * 0.2f, new Color(1f, 0.8f, 0.45f), 26, 7f, 0.15f, 1.2f);
        yield return Onde(Impact, 2.4f);   // marteau planté au sol pendant que l'onde part : fenêtre pour taper
    }

    // ---------------------------------------------------------------- phase 2 : fusil et grenades
    // Hauteur de la bouche du fusil (m) et point visé sur le lutin (milieu du corps).
    const float HauteurCanon = 1.45f, HauteurVisee = 0.6f;
    readonly List<int> cycleFusil = new List<int>(), cycleEpee = new List<int>(), cycleBaton = new List<int>();

    // Tire au sort sans répétition : chaque attaque du cycle passe une fois avant que le cycle recommence.
    static int Suivante(List<int> cycle, int n)
    {
        if (cycle.Count == 0)
        {
            for (int i = 0; i < n; i++) cycle.Add(i);
            for (int i = n - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int x = cycle[i]; cycle[i] = cycle[j]; cycle[j] = x; }
        }
        int c = cycle[0];
        cycle.RemoveAt(0);
        return c;
    }

    IEnumerator TourFusil()
    {
        float d = DistanceCible;
        if (d < 2.6f) { yield return (Random.value < 0.5f ? CoupDeCrosse() : BondArriere()); yield return Pause(0.4f); yield break; }
        if (d > 11f) yield return Aller(8f, 1.5f);
        switch (Suivante(cycleFusil, 3))
        {
            case 0: yield return Rafales(); break;
            case 1: yield return Grenade(); break;
            default: yield return PluieDeGrenades(); break;
        }
        // garde ses distances : il recule en tirant si on l'a approché pendant l'attaque
        if (DistanceCible < 4.5f) yield return BondArriere();
        yield return Pause(0.5f);
    }

    Vector3 Canon => transform.position + Vector3.up * HauteurCanon + transform.forward * 1.1f + transform.right * 0.35f;

    // Une décharge : 5 plombs en éventail qui descendent vers le milieu du corps du lutin visé.
    // Lisibilité (Roman, 16/12) : les dégâts ne dépendent plus de la collision des plombs (des lutins passaient entre
    // eux) : un front avance à la vitesse des plombs dans le cône annoncé, et touche chaque lutin qu'il atteint.
    const float PorteeFusil = 9f, DemiOuvertureFusil = 18f;

    void Decharge(float ouverture)
    {
        Declencher("Tir");
        Recul(0.3f);
        Rebond(0.5f);
        Vector3 depart = Canon;
        float portee = cible != null ? Mathf.Clamp(Plat(cible.transform.position - depart).magnitude, 2f, 10f) : 6f;
        float vitesseTir = 12f / Ralenti;
        float chute = (HauteurVisee - HauteurCanon) / (portee / vitesseTir);   // m/s vers le bas pour arriver à hauteur du lutin
        for (int i = 0; i < 5; i++)
        {
            var dir = Quaternion.Euler(0f, (i - 2) * ouverture, 0f) * transform.forward;
            if (plomb == null) break;
            var p = Instantiate(plomb, depart, Quaternion.LookRotation(dir));
            EffetsChefs.HabillerPlomb(p);
            p.Lancer(dir * vitesseTir + Vector3.up * chute, 0f);
        }
        StartCoroutine(FrontDecharge(transform.position, transform.forward, vitesseTir));
        EffetsChefs.Eclair(depart, new Color(1f, 0.8f, 0.4f, 1f), 1.6f, 0.1f);
        EffetsChefs.Etincelles(depart, new Color(1f, 0.6f, 0.2f), 14, 7f, 0.1f, 0.5f);
        LutinCamera.Shake(0.15f);
    }

    IEnumerator FrontDecharge(Vector3 origine, Vector3 avant, float vitesseTir)
    {
        var deja = new HashSet<PlayerStats>();
        float t = 0f;
        while (t * vitesseTir < PorteeFusil + 0.5f)
        {
            t += Time.deltaTime;
            float front = t * vitesseTir;
            foreach (var p in Lutins())
            {
                if (deja.Contains(p)) continue;
                Vector3 rel = Plat(p.transform.position - origine);
                float d = rel.magnitude;
                if (d > front || d > PorteeFusil + 0.4f) continue;
                if (d > 1f && Vector3.Angle(avant, rel) > DemiOuvertureFusil + 4f) continue;
                deja.Add(p);
                p.TakeDamage(D(degatsPlomb) * 2f, origine);   // plusieurs plombs touchent à la fois
            }
            yield return null;
        }
    }

    // Visée lisible : le cône au sol montre la zone de la décharge, une lueur grossit au bout du canon,
    // et le cône clignote en blanc juste avant le coup.
    IEnumerator Viser(float duree)
    {
        Etendue(coneFusil, PorteeFusil);
        coneFusil.gameObject.SetActive(true);
        var lueur = EffetsChefs.Lueur(null, Canon, new Color(1f, 0.75f, 0.35f, 1f), 0.1f);
        crees.Add(lueur.gameObject);
        float t = 0f;
        while (t < duree)
        {
            t += Time.deltaTime / Ralenti;
            float k = t / duree;
            if (k < 0.75f) Tourner(VersCible);   // il ne tourne plus à la fin : on peut sortir du cône
            EffetsBoss.Pulser(coneFusil, k);
            lueur.position = Canon;
            lueur.localScale = Vector3.one * Mathf.Lerp(0.1f, 0.9f, k);
            yield return null;
        }
        coneFusil.gameObject.SetActive(false);
        Destroy(lueur.gameObject);
    }

    IEnumerator Rafales()
    {
        for (int tir = 0; tir < 2; tir++)
        {
            yield return Viser(tir == 0 ? 0.75f : 0.55f);
            Decharge(7.5f);
            yield return Pause(0.45f);
        }
        Declencher("Recharge");
        yield return Pause(1.2f);   // il recharge : fenêtre pour taper
    }

    void LancerGrenade(Vector3 vise)
    {
        if (grenade == null) return;
        var g = Instantiate(grenade, transform.position + Vector3.up * HauteurCanon - transform.right * 0.4f, Quaternion.identity);
        EffetsChefs.HabillerGrenade(g.gameObject);
        float vol = 0.6f + 0.05f * Plat(vise - transform.position).magnitude;
        g.Lancer(vise, vol, D(degatsGrenade), FacteurDifficulte);
        StartCoroutine(FlaqueApres(vise, vol));
    }

    IEnumerator FlaqueApres(Vector3 point, float delai)
    {
        yield return new WaitForSeconds(delai);
        if (!EstMort) crees.Add(FlaqueToxique.Creer(point, 2f, 5f, D(degatsGrenade) * 0.35f).gameObject);
    }

    IEnumerator Grenade()
    {
        Tourner(VersCible);
        Declencher("Grenade");
        yield return Pause(0.46f);
        if (cible != null) LancerGrenade(cible.transform.position);
        yield return Pause(0.6f);
    }

    // Trois grenades à la suite : sur le lutin, puis devant lui et à côté (là où il va fuir).
    IEnumerator PluieDeGrenades()
    {
        Tourner(VersCible);
        Declencher("Pluie");
        float[] instants = { 0.33f, 0.34f, 0.33f };
        for (int i = 0; i < 3; i++)
        {
            yield return Pause(instants[i]);
            if (cible == null) break;
            Vector3 c = cible.transform.position;
            Vector3 cote = Vector3.Cross(Vector3.up, Plat(c - transform.position).normalized);
            Vector3 vise = i == 0 ? c : c + cote * (i == 1 ? 2.6f : -2.6f);
            if (Salle != null) vise = Salle.Ramener(vise, 0.8f);
            LancerGrenade(vise);
        }
        yield return Pause(0.6f);
    }

    // Saut en arrière de 4 m pour garder ses distances (sans tirer : chaque tir est annoncé).
    IEnumerator BondArriere()
    {
        Tourner(VersCible);
        Declencher("Bond");
        yield return Pause(0.15f);
        Vector3 recul = -transform.forward * 4f;
        if (Salle != null) recul = Salle.Ramener(transform.position + recul, rayons[chef] + 0.6f) - transform.position;
        float t = 0f;
        Rebond(-1f);
        while (t < 0.4f) { t += Time.deltaTime; voulu = Plat(recul) / 0.4f; yield return null; }
        voulu = Vector3.zero;
        Rebond(1.1f);
        EffetsChefs.Poussiere(transform.position, 1f, 10);
        LutinCamera.Shake(0.15f);
        yield return Pause(0.35f);
    }

    // Coup de crosse quand on est collé à lui : court, repousse et sonne.
    IEnumerator CoupDeCrosse()
    {
        Etendue(cone, 2.4f, Vector3.zero);
        Declencher("Crosse");
        yield return Annonce(cone, 0.33f, true);
        BlesserCone(2.4f, 60f, D(degatsPlomb) * 2f);
        Rebond(0.8f);
        EffetsChefs.Etincelles(transform.position + Vector3.up + transform.forward * 1.4f, new Color(1f, 0.85f, 0.6f), 10, 4f);
        LutinCamera.Shake(0.25f);
        yield return Pause(0.4f);
    }

    // ---------------------------------------------------------------- phase 3 : épée longue
    IEnumerator TourEpee()
    {
        int a = Suivante(cycleEpee, 6);
        if (a == 1 || a == 3 || a == 4)
        {
            // attaques à distance : il reste où il est
        }
        else yield return Aller(2.4f, 2f, 1.3f);
        switch (a)
        {
            case 0: yield return Combo(); break;
            case 1: yield return Fente(); break;
            case 2: yield return Tourbillon(); break;
            case 3: yield return FrappeSautee(); break;
            case 4: yield return LamesVolantes(); break;
            default: yield return GardeRiposte(); break;
        }
        yield return Pause(0.5f);
    }

    // Lisibilité (Roman, 16/12) : chaque coup a son annonce, à la forme réelle du coup (deux larges, puis un estoc
    // étroit), plus longue que l'élan de l'animation (déclenchée pour frapper à la fin de l'annonce), avec un temps
    // entre les coups.
    IEnumerator Combo()
    {
        string[] coups = { "Coup1", "Coup2", "Coup3" };
        float[] impacts = { 0.29f, 0.25f, 0.375f };
        float[] annonces = { 0.65f, 0.5f, 0.65f };
        for (int i = 0; i < 3; i++)
        {
            var marque = i == 2 ? coneEstoc : cone;
            Etendue(marque, i == 2 ? 3.4f : 3f, Vector3.zero);
            StartCoroutine(DeclencherApres(coups[i], annonces[i] - impacts[i]));
            yield return Annonce(marque, annonces[i], true);
            voulu = transform.forward * 4f;
            yield return Pause(0.1f);
            voulu = Vector3.zero;
            BlesserCone(i == 2 ? 3.4f : 3f, i == 2 ? 35f : 75f, D(degatsEpee));
            EffetsChefs.Etincelles(transform.position + Vector3.up * 0.6f + transform.forward * 2.2f, new Color(0.75f, 0.9f, 1f), 8, 5f);
            Rebond(i == 2 ? 1f : 0.5f);
            if (i == 2) { LutinCamera.Shake(0.3f); ImpactsGobelins.Balayage(transform.position, transform.forward, 3.4f, 35f); }
            yield return Pause(0.3f);
        }
        yield return Pause(0.6f);
    }

    IEnumerator DeclencherApres(string nom, float s)
    {
        yield return Pause(s);
        Declencher(nom);
    }

    IEnumerator Fente()
    {
        ligne.gameObject.SetActive(true);
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime / Ralenti;
            Tourner(VersCible);
            EffetsBoss.Viser(ligne, transform.position, transform.position + transform.forward * 8f);
            EffetsBoss.Pulser(ligne, t / 0.6f);
            yield return null;
        }
        ligne.gameObject.SetActive(false);
        Declencher("Fente");
        Rebond(-1f);
        EffetsChefs.Poussiere(transform.position, 0.9f, 8);
        touches.Clear();
        t = 0f;
        Vector3 dir = transform.forward;
        while (t < 0.45f)
        {
            t += Time.deltaTime;
            voulu = dir * 15f / Ralenti;
            BlesserLutinsAutour(transform.position + dir * 1.2f, 1.4f, D(degatsEpee) * 1.2f, touches);
            yield return null;
        }
        voulu = Vector3.zero;
        Rebond(0.9f);
        EffetsChefs.Poussiere(transform.position + dir * 0.8f, 0.9f, 8);
        yield return Pause(0.7f);
    }

    IEnumerator Tourbillon()
    {
        Etendue(disque, 2.3f, Vector3.zero);
        yield return Annonce(disque, 0.6f, true);
        Declencher("Tourbillon");
        disque.gameObject.SetActive(true);
        float t = 0f, tick = 0f;
        while (t < 2f)
        {
            t += Time.deltaTime;
            tick -= Time.deltaTime;
            voulu = VersCible.normalized * vitesse * 1.2f * MultiplicateurVitesse;
            EffetsBoss.Pulser(disque, 1f);
            if (tick <= 0f)
            {
                tick = 0.4f;
                BlesserLutinsAutour(transform.position, 2.3f, D(degatsEpee) * 0.6f);
                EffetsChefs.Poussiere(transform.position, 1.6f, 6);
                Rebond(0.35f);
                EffetsChefs.Etincelles(transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.9f, 1f), 10, 6f, 0.1f, 0.2f);
            }
            yield return null;
        }
        voulu = Vector3.zero;
        disque.gameObject.SetActive(false);
        yield return Pause(0.9f);   // étourdi par le tourbillon
    }

    // Bond sur le lutin, l'épée plantée dans le sol : petite onde autour du point d'impact.
    IEnumerator FrappeSautee()
    {
        Vector3 depart = transform.position;
        Vector3 vise = cible != null ? cible.transform.position : depart + transform.forward * 5f;
        Vector3 dir = Plat(vise - depart);
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        transform.rotation = Quaternion.LookRotation(dir.normalized);
        Vector3 arrivee = vise - dir.normalized * 1.3f;
        if (Salle != null) arrivee = Salle.Ramener(arrivee, rayons[chef] + 0.8f);
        Vector3 point = arrivee + transform.forward * 1.3f;
        var marque = Disque(point, 2.2f);
        Declencher("FrappeSautee");
        yield return Pause(0.375f);
        Rebond(-1.4f);
        EffetsChefs.Poussiere(transform.position, 1f, 8);
        float t = 0f, duree = 1f;
        while (t < duree)
        {
            t += Time.deltaTime / Ralenti;
            EffetsBoss.Pulser(marque, t / duree);
            voulu = Plat(arrivee - depart) / duree;
            yield return null;
        }
        voulu = Vector3.zero;
        Destroy(marque.gameObject);
        BlesserLutinsAutour(point, 2.2f, D(degatsEpee) * 1.3f);
        EffetsChefs.Etincelles(point + Vector3.up * 0.2f, new Color(0.75f, 0.9f, 1f), 22, 7f, 0.15f, 1.2f);
        var anneau = Anneau(point);
        LutinCamera.Shake(0.6f);
        HitStop.Declencher(0.06f);
        ImpactBouclier.Creer(point, Plat(transform.forward), 2.6f, 0.35f, 0f);
        SalleBibliotheque.Souffle(point, 2f);
        Rebond(1.5f);
        t = 0f;
        while (t < 0.35f) { t += Time.deltaTime; float rr = Mathf.Lerp(1f, 3f, t / 0.35f); anneau.localScale = new Vector3(rr * 2f, 1f, rr * 2f); yield return null; }
        Destroy(anneau.gameObject);
        yield return Pause(0.6f);   // épée plantée : fenêtre pour taper
    }

    // Grand revers qui envoie trois lames de lumière au ras du sol, en éventail.
    IEnumerator LamesVolantes()
    {
        Etendue(cone, 6f, Vector3.zero);
        Declencher("OndeEpee");
        yield return Annonce(cone, 0.4f, true);
        for (int i = -1; i <= 1; i++)
        {
            var dir = Quaternion.Euler(0f, i * 22f, 0f) * transform.forward;
            LameVolante.Creer(transform.position + dir * 1.2f, dir * 9f / Ralenti, D(degatsEpee) * 0.8f, 2.2f);
        }
        LutinCamera.Shake(0.2f);
        Rebond(0.7f);
        yield return Pause(0.6f);
    }

    // Garde levée 1,4 s : un coup reçu pendant la garde déclenche une riposte immédiate (sinon il la baisse).
    IEnumerator GardeRiposte()
    {
        Tourner(VersCible);
        Declencher("Garde");
        float vieAvant = vie, t = 0f;
        bool touche = false;
        EffetsChefs.Eclair(transform.position + Vector3.up * 1.4f + transform.forward * 0.6f, new Color(0.7f, 0.85f, 1f), 1.2f, 0.25f);
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            Tourner(VersCible);
            if (vie < vieAvant - 0.01f) { touche = true; break; }
            yield return null;
        }
        if (!touche) { Declencher("Coup1"); yield return Pause(0.3f); BlesserCone(3f, 75f, D(degatsEpee)); yield break; }
        Etendue(disque, 3f, Vector3.zero);
        disque.gameObject.SetActive(true);
        EffetsBoss.Pulser(disque, 1f);
        Declencher("Riposte");
        Rebond(-1.2f);
        EffetsChefs.Eclair(transform.position + Vector3.up * 1.4f, new Color(1f, 1f, 1f), 2f, 0.15f);
        yield return Pause(0.21f);
        disque.gameObject.SetActive(false);
        BlesserLutinsAutour(transform.position, 3f, D(degatsEpee) * 1.5f);
        EffetsChefs.Etincelles(transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.9f, 1f), 18, 7f);
        LutinCamera.Shake(0.4f);
        yield return Pause(0.5f);
    }

    // ---------------------------------------------------------------- phase 4 : bâton de mage
    Vector3 Baton => transform.position + Vector3.up * 1.2f + transform.forward * 0.8f;

    IEnumerator TourBaton()
    {
        if (DistanceCible < 3.5f && Random.value < 0.6f) yield return Teleportation();
        switch (Suivante(cycleBaton, 4))
        {
            case 0: yield return OrbesChercheuses(); break;
            case 1: yield return Salve(); break;
            case 2: yield return RayonBalayant(); break;
            default: yield return PluieEtoiles(); break;
        }
        yield return Pause(0.8f);
    }

    // Phase 4 (Roman, 16/12 : « un poil trop complexe, effets pas propres ») : quatre attaques lisibles, une seule
    // couleur (violet du bâton, cœur blanc), étoiles dorées pour la pluie.
    static readonly Color Arcane = new Color(0.72f, 0.45f, 1f, 1f);

    // Trois orbes lentes qui suivent les lutins, lancées l'une après l'autre.
    IEnumerator OrbesChercheuses()
    {
        Tourner(VersCible);
        Declencher("Orbe");
        yield return Charge(0.42f);
        for (int i = 0; i < 3; i++)
        {
            var dir = Quaternion.Euler(0f, (i - 1) * 45f, 0f) * transform.forward;
            Orbe.Creer(Baton + dir * 0.5f, dir * 4f, D(degatsOrbe), Arcane, 0.5f, true, cible);
            yield return Pause(0.25f);
        }
    }

    // Éventail de cinq orbes droites, annoncé par le cône au sol.
    IEnumerator Salve()
    {
        Etendue(cone, 6f, Vector3.zero);
        Declencher("Salve");
        yield return Annonce(cone, 0.6f, true);
        for (int i = 0; i < 5; i++)
        {
            var dir = Quaternion.Euler(0f, (i - 2) * 14f, 0f) * transform.forward;
            Orbe.Creer(Baton + dir * 0.4f, dir * 6.5f / Ralenti, D(degatsOrbe), Arcane, 0.4f, false, null);
        }
    }

    // Lueur qui grossit au bout du bâton pendant qu'il prépare un sort.
    IEnumerator Charge(float s)
    {
        var l = EffetsChefs.Lueur(null, Baton, Arcane, 0.1f);
        crees.Add(l.gameObject);
        float t = 0f;
        while (t < s)
        {
            t += Time.deltaTime / Ralenti;
            l.position = Baton;
            l.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.1f, t / s);
            yield return null;
        }
        Destroy(l.gameObject);
    }

    // Rayon qui balaie 100° devant lui : la ligne au sol montre où il commence.
    IEnumerator RayonBalayant()
    {
        const float portee = 12f, balayage = 100f, duree = 1.6f;
        Tourner(VersCible);
        float depart = transform.eulerAngles.y - balayage * 0.5f;
        Vector3 Dir(float ang) => Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
        transform.rotation = Quaternion.LookRotation(Dir(depart));
        Declencher("Rayon");
        ligne.gameObject.SetActive(true);
        var lueur = EffetsChefs.Lueur(null, Baton, Arcane, 0.1f);
        crees.Add(lueur.gameObject);
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime / Ralenti;
            EffetsBoss.Viser(ligne, transform.position, transform.position + Dir(depart) * portee);
            EffetsBoss.Pulser(ligne, t / 0.8f);
            lueur.position = Baton;
            lueur.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.2f, t / 0.8f);
            yield return null;
        }
        ligne.gameObject.SetActive(false);
        var rayon = Faisceau();
        var bout = EffetsChefs.Lueur(null, Baton, Arcane, 1f);
        crees.Add(bout.gameObject);
        touches.Clear();
        t = 0f;
        float tick = 0f;
        while (t < duree)
        {
            t += Time.deltaTime / Ralenti;
            var dir = Dir(depart + balayage * t / duree);
            transform.rotation = Quaternion.LookRotation(dir);
            float l = portee;
            if (Physics.Raycast(Baton, dir, out var hit, portee, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<PlayerStats>() == null
                && hit.collider.GetComponentInParent<Ennemi>() == null) l = hit.distance;
            Vector3 a = Baton, b = Baton + dir * l;
            float w = 1f + 0.08f * Mathf.Sin(Time.time * 30f);
            foreach (var lr in rayon)
            {
                lr.SetPosition(0, a);
                lr.SetPosition(1, b);
            }
            rayon[0].widthMultiplier = 0.8f * w;
            rayon[1].widthMultiplier = 0.25f * w;
            lueur.position = a;
            bout.position = b;
            tick -= Time.deltaTime;
            if (tick <= 0f) { tick = 0.12f; EffetsChefs.Etincelles(b, Arcane, 3, 3f, 0.1f, 0.3f); }
            foreach (var p in Lutins())
            {
                Vector3 rel = Plat(p.transform.position - transform.position);
                float le = Vector3.Dot(rel, dir);
                if (le > 0f && le < l && (rel - dir * le).magnitude < 0.7f && touches.Add(p)) p.TakeDamage(D(degatsRayon), transform.position);
            }
            yield return null;
        }
        foreach (var lr in rayon) Destroy(lr.gameObject);
        Destroy(lueur.gameObject);
        Destroy(bout.gameObject);
        Declencher("Entree");
    }

    // Il lève le bâton : une étoile tombe sur chaque lutin, plus une à côté, sur des marques au sol.
    IEnumerator PluieEtoiles()
    {
        Declencher("Meteores");
        yield return Charge(0.67f);
        var points = new List<Vector3>();
        foreach (var p in Lutins())
        {
            points.Add(p.transform.position);
            points.Add(p.transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(2.5f, 3.5f));
        }
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 c = Salle != null ? Salle.Ramener(points[i], 0.8f) : points[i];
            Meteore.Creer(c, 1.2f, D(degatsOrbe) * 1.4f, 1.4f, Disque(c, 1.4f));
            yield return Pause(0.25f);
        }
        yield return Pause(0.9f);
    }

    IEnumerator Teleportation()
    {
        var mat = Resources.Load<Material>("Effets/Volute");
        FumeeMort.Creer(transform.position + Vector3.up * 0.6f, mat, 0.9f);
        EffetsChefs.Etincelles(transform.position + Vector3.up, Orbe.Violet, 20, 5f, 0.15f, -0.5f);
        chefs[chef].SetActive(false);
        yield return Pause(0.35f);
        // réapparaît loin des lutins, dans la salle
        Vector3 meilleur = transform.position;
        float score = -1f;
        for (int i = 0; i < 12; i++)
        {
            var c = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(4f, 9f);
            if (Salle != null) c = Salle.Ramener(c, 1.5f);
            float s = float.MaxValue;
            foreach (var p in Lutins()) s = Mathf.Min(s, Plat(p.transform.position - c).magnitude);
            if (s > score) { score = s; meilleur = c; }
        }
        corps.enabled = false;
        transform.position = new Vector3(meilleur.x, transform.position.y, meilleur.z);
        corps.enabled = true;
        chefs[chef].SetActive(true);
        anim = chefs[chef].GetComponent<Animator>();
        Rebond(-1.5f);
        FumeeMort.Creer(transform.position + Vector3.up * 0.6f, mat, 0.9f);
        EffetsChefs.Etincelles(transform.position + Vector3.up, Orbe.Violet, 20, 5f, 0.15f, -0.5f);
        Tourner(VersCible);
        yield return Pause(0.3f);
    }

    // ---------------------------------------------------------------- chute de la couronne
    IEnumerator ChuteCouronne()
    {
        transition = true;
        voulu = Vector3.zero;
        foreach (var m in new[] { disque, cone, ligne, coneFusil, coneEstoc }) m.gameObject.SetActive(false);
        Transform ancienne = Couronne(chefs[chef]);
        Vector3 haut = ancienne != null ? ancienne.position : transform.position + Vector3.up * hauteurs[chef];
        Quaternion rot = ancienne != null ? ancienne.rotation : Quaternion.identity;
        // copie de la couronne qui tombe, pendant que le chef du haut disparaît en fumée
        GameObject chute = ancienne != null ? Instantiate(ancienne.gameObject, haut, rot) : null;
        var mat = Resources.Load<Material>("Effets/Volute");
        FumeeMort.Creer(haut - Vector3.up * 0.4f, mat, 1.2f);
        LutinCamera.Shake(0.4f);
        EffetsChefs.Etincelles(haut, new Color(1f, 0.84f, 0.4f), 40, 8f, 0.18f, 1.5f);
        int suivant = chef + 1;
        MontrerChef(suivant);
        var nouvelle = Couronne(chefs[suivant]);
        if (nouvelle != null) nouvelle.gameObject.SetActive(false);
        yield return null;   // os posés par l'Animator
        Vector3 bas = nouvelle != null ? nouvelle.position : transform.position + Vector3.up * hauteurs[suivant];
        float t = 0f, duree = 1.1f;
        while (t < duree && chute != null)
        {
            t += Time.deltaTime;
            float k = t / duree;
            if (nouvelle != null) bas = nouvelle.position;
            var p = Vector3.Lerp(haut, bas, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
            chute.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 540f * k, Mathf.Sin(k * Mathf.PI * 3f) * 25f * (1f - k)) * rot);
            yield return null;
        }
        if (chute != null) Destroy(chute);
        if (nouvelle != null) nouvelle.gameObject.SetActive(true);
        LutinCamera.Shake(0.25f);
        Rebond(1.8f);
        EffetsChefs.Poussiere(transform.position, 1.6f, 14);
        Declencher("Entree");
        if (suivant == 3) yield return Dialogue(repliquesDerniere);
        yield return Pause(0.8f);
        transition = false;
    }

    static Transform Couronne(GameObject modele)
    {
        if (modele == null) return null;
        foreach (var t in modele.GetComponentsInChildren<Transform>(true)) if (t.name == "Couronne") return t;
        return null;
    }

    // ---------------------------------------------------------------- mort : comme à l'étage 1
    protected override void OnMort()
    {
        StopAllCoroutines();
        voulu = Vector3.zero;
        foreach (var m in new[] { disque, cone, ligne, coneFusil, coneEstoc }) if (m != null) m.gameObject.SetActive(false);
        foreach (var g in crees) if (g != null) Destroy(g);
        Declencher("Mort");
        LutinCamera.Shake(0.8f);
        chefs[chef].transform.localScale = Vector3.one;
        StartCoroutine(Effondrement());
        StartCoroutine(DernieresParoles());
    }

    // La pile s'écroule : poussière et secousse quand les chefs touchent le sol.
    IEnumerator Effondrement()
    {
        yield return new WaitForSeconds(0.55f);
        EffetsChefs.Poussiere(transform.position + transform.forward * 1.2f, 2f, 18);
        LutinCamera.Shake(0.45f);
    }

    IEnumerator DernieresParoles()
    {
        yield return new WaitForSeconds(1.2f);
        bool fini = repliquesMort == null || repliquesMort.Length == 0;
        if (!fini) DialogueBoss.Ouvrir(repliquesMort, () => fini = true);
        while (!fini) yield return null;
        yield return new WaitForSeconds(0.3f);
        var couronne = Couronne(chefs[chef]);
        Transform etoile = null;
        if (couronne != null) foreach (var t in couronne.GetComponentsInChildren<Transform>(true)) if (t.name == "Etoile") etoile = t;
        var mat = Resources.Load<Material>("Effets/Volute");
        FumeeMort.Creer(transform.position + Vector3.up * 0.8f, mat, 1.3f);
        if (etoile != null) etoile.SetParent(null, true);
        chefs[chef].SetActive(false);
        // l'étoile de la couronne vole jusqu'au lutin le plus proche, puis l'écran de victoire
        var lutin = PlusProcheVivant();
        if (etoile != null && lutin != null)
        {
            Vector3 a = etoile.position;
            float t = 0f;
            while (t < 1.3f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 1.3f);
                etoile.position = Vector3.Lerp(a, lutin.transform.position + Vector3.up * 1f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                etoile.Rotate(0f, 400f * Time.deltaTime, 0f, Space.World);
                yield return null;
            }
        }
        var mur = Salle != null ? Salle.GetComponentInChildren<Etoile>() : null;
        if (mur != null && lutin != null && !mur.EstPrise) mur.Interact(lutin);
        bool ferme = false;
        VictoireEtoile.Montrer(mur != null ? mur.NumeroEtage : 2, () => ferme = true);
        while (!ferme) yield return null;
        if (etoile != null)
        {
            FumeeMort.Creer(etoile.position, mat, 0.5f);
            Destroy(etoile.gameObject);
        }
    }

    // ---------------------------------------------------------------- utilitaires
    IEnumerable<PlayerStats> Lutins()
    {
        var m = LutinsManager.Instance;
        if (m == null) yield break;
        foreach (var p in m.Players) if (p != null && !p.IsDead && !p.IsInvincible) yield return p;
    }

    void BlesserCone(float portee, float demiAngle, float d)
    {
        foreach (var p in Lutins())
        {
            Vector3 rel = Plat(p.transform.position - transform.position);
            if (rel.magnitude > portee + 0.35f) continue;
            if (rel.magnitude > 0.8f && Vector3.Angle(transform.forward, rel) > demiAngle) continue;
            p.TakeDamage(d, transform.position);
        }
    }

    Transform Disque(Vector3 centre, float r)
    {
        var go = EffetsBoss.Cone(null, r - 1.5f, 180f, 1.5f).gameObject;
        go.transform.SetParent(null, false);
        go.transform.position = new Vector3(centre.x, transform.position.y + 0.1f, centre.z);
        go.SetActive(true);
        crees.Add(go);
        return go.transform;
    }

    Transform Anneau(Vector3 centre)
    {
        var go = new GameObject("Onde de choc");
        go.transform.position = new Vector3(centre.x, transform.position.y + 0.12f, centre.z);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = 48;
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI * 2f / 48f;
            lr.SetPosition(i, new Vector3(Mathf.Sin(a) * 0.5f, 0f, Mathf.Cos(a) * 0.5f));
        }
        lr.widthMultiplier = 0.45f;
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = lr.endColor = new Color(1f, 0.75f, 0.35f, 0.85f);
        crees.Add(go);
        // cercle de rayon 0,5 dans le plan du sol : l'échelle (x, z) du pivot donne le rayon
        var pivot = new GameObject("Onde").transform;
        pivot.position = go.transform.position;
        go.transform.SetParent(pivot, true);
        crees.Add(pivot.gameObject);
        return pivot;
    }

    // Rayon du bâton : deux lignes (halo violet, cœur blanc) au dégradé doux sur la largeur.
    LineRenderer[] Faisceau()
    {
        var r = new LineRenderer[2];
        for (int k = 0; k < 2; k++)
        {
            var go = new GameObject(k == 0 ? "Rayon du bâton" : "Cœur du rayon");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.sharedMaterial = EffetsChefs.Bande(k == 0 ? Arcane : new Color(1f, 0.95f, 1f, 1f));
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            crees.Add(go);
            r[k] = lr;
        }
        return r;
    }
}
