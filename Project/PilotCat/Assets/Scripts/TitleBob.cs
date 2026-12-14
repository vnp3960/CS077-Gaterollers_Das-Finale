using UnityEngine;

// Makes the title logo float gently: a bob up and down, a slight tilt, and a soft "breath" in size.
// Drag the menu plane into Follow and the logo bobs exactly with the plane, so the two never bump.
// Leave Follow empty and it bobs on its own instead.
// Put it on the title Image. Every number can be changed in the Inspector (set one to 0 to turn it off).
public class TitleBob : MonoBehaviour
{
    [Header("Follow the menu plane")]
    [Tooltip("Drag the menu plane here (PilotCat_Aircraft or the Plane inside it). The logo copies its up-and-down motion. Leave empty to use Bob below.")]
    public Transform follow;
    [Tooltip("1 = moves exactly as much as the plane, 0.5 = half as much")]
    public float followAmount = 1f;

    [Header("Bob up and down (only when not following)")]
    public float bobHeight = 10f;          // how far it floats each way, in canvas pixels
    public float bobSeconds = 2.8f;        // seconds for one full float up and back down

    [Header("Tilt")]
    public float tiltAngle = 1.5f;         // degrees each way
    public float tiltSeconds = 4f;

    [Header("Breathe")]
    [Range(0f, 0.1f)] public float breathe = 0.015f;   // 0.015 = grows and shrinks by 1.5%
    public float breatheSeconds = 3.4f;

    RectTransform rect;
    Canvas canvas;
    Camera cam;
    Vector2 startPos;
    Quaternion startRotation;
    Vector3 startScale;
    Vector3 followRestLocal;   // where the plane sits before it starts bobbing
    bool following;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        startPos = rect.anchoredPosition;
        startRotation = rect.localRotation;
        startScale = rect.localScale;
    }

    void Start()
    {
        if (follow == null) return;

        // Follow the part that actually bobs (the object with the Menu Plane script)
        MenuPlane bobbing = follow.GetComponentInChildren<MenuPlane>();
        if (bobbing != null) follow = bobbing.transform;

        cam = Camera.main;
        followRestLocal = follow.localPosition;   // the plane hasn't moved yet on the first frame
        following = cam != null;
    }

    void Update()
    {
        float t = Time.unscaledTime;

        float y = following && follow != null ? FollowOffset() : Wave(t, bobSeconds, 0f) * bobHeight;
        rect.anchoredPosition = startPos + new Vector2(0f, y);
        rect.localRotation = startRotation * Quaternion.Euler(0f, 0f, Wave(t, tiltSeconds, 1.3f) * tiltAngle);
        rect.localScale = startScale * (1f + Wave(t, breatheSeconds, 0.6f) * breathe);
    }

    // How far the plane is above its resting spot on screen, in canvas pixels
    float FollowOffset()
    {
        Vector3 rest = follow.parent != null ? follow.parent.TransformPoint(followRestLocal) : followRestLocal;
        float screenNow = cam.WorldToScreenPoint(follow.position).y;
        float screenRest = cam.WorldToScreenPoint(rest).y;
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        return (screenNow - screenRest) / scale * followAmount;
    }

    // Put it back where it started when it's hidden
    void OnDisable()
    {
        if (rect == null) return;
        rect.anchoredPosition = startPos;
        rect.localRotation = startRotation;
        rect.localScale = startScale;
    }

    // A smooth -1 to 1 wave that takes "seconds" for one cycle (0 or less = no movement)
    static float Wave(float time, float seconds, float offset)
    {
        if (seconds <= 0f) return 0f;
        return Mathf.Sin(time / seconds * Mathf.PI * 2f + offset);
    }
}