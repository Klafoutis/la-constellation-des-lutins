using UnityEngine;

// Caméra isométrique en perspective (T16) : suit le lutin, ou le milieu des deux lutins en duo.
// Elle suit aussi la hauteur des lutins (verticalité : escaliers, plateformes).
// Angle fixe et faible champ de vision pour garder un rendu proche de l'isométrie.
[RequireComponent(typeof(Camera))]
public class LutinCamera : MonoBehaviour
{
    [Tooltip("Rotation autour de l'axe vertical (45° = isométrie classique)")]
    [SerializeField] float yaw = 45f;
    [Tooltip("Inclinaison vers le sol")]
    [SerializeField] float pitch = 40f;
    [SerializeField] float distance = 22f;
    [SerializeField] float fieldOfView = 30f;
    [Tooltip("Temps de lissage du suivi horizontal (s)")]
    [SerializeField] float followSmooth = 0.2f;
    [Tooltip("Temps de lissage du suivi vertical (s) : plus lent, pour ne pas sauter à chaque marche")]
    [SerializeField] float heightSmooth = 0.4f;

    Camera cam;
    Vector3 focus;
    Vector3 velocity;
    float heightVelocity;
    bool hasFocus;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = fieldOfView;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void LateUpdate()
    {
        if (!TryGetTarget(out var target)) return;

        if (!hasFocus)
        {
            focus = target;
            hasFocus = true;
        }
        else
        {
            // Temps non mis à l'échelle : la caméra reste fluide même si la partie est en pause.
            float dt = Time.unscaledDeltaTime;
            var flat = Vector3.SmoothDamp(new Vector3(focus.x, 0f, focus.z), new Vector3(target.x, 0f, target.z), ref velocity, followSmooth, Mathf.Infinity, dt);
            float y = Mathf.SmoothDamp(focus.y, target.y, ref heightVelocity, heightSmooth, Mathf.Infinity, dt);
            focus = new Vector3(flat.x, y, flat.z);
        }

        var rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
    }

    // Recadre d'un coup sur les lutins (ex. après le passage à l'étage suivant), sans glisser.
    public void Recentrer()
    {
        hasFocus = false;
        velocity = Vector3.zero;
        heightVelocity = 0f;
    }

    // Milieu des lutins vivants ; si tous sont morts, milieu de tous les lutins.
    bool TryGetTarget(out Vector3 target)
    {
        target = Vector3.zero;
        var manager = LutinsManager.Instance;
        if (manager == null || manager.Players.Count == 0) return false;

        int count = 0;
        foreach (var p in manager.Players)
            if (p != null && !p.IsDead) { target += p.transform.position; count++; }

        if (count == 0)
            foreach (var p in manager.Players)
                if (p != null) { target += p.transform.position; count++; }

        if (count == 0) return false;
        target /= count;
        return true;
    }

    void OnValidate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null) cam.fieldOfView = fieldOfView;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }
}
