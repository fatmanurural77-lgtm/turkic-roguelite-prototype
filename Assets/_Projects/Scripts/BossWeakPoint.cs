using UnityEngine;

// Boss'un zayıf noktası (Temir Han'ın sırtındaki körük). BossGuardian kendisi oluşturur.
// Buraya gelen her vuruş boss'a katlanarak geçer; tam gerilmiş ok ise bir kat daha vurur.
// Oklar ve mızrak IDamageable aradığı için ayrı bir kod yazmadan bunu da vurabiliyorlar.
public class BossWeakPoint : MonoBehaviour, IDamageable
{
    private EnemyBase owner;
    private float multiplier = 2f;
    private Collider myCollider;
    private Transform visual;   // Şişip inen görüntü (çarpışma objesi sabit kalır)
    private Vector3 baseScale;
    private float feedbackUntil;
    private string feedbackText;

    public void Init(EnemyBase boss, float damageMultiplier, Transform visualPart)
    {
        owner = boss;
        multiplier = damageMultiplier;
        visual = visualPart;
        baseScale = visual != null ? visual.localScale : Vector3.one;
    }

    private void Awake()
    {
        myCollider = GetComponent<Collider>();

        // Karanlıkta da görünsün: küçük turuncu ışık
        Light l = new GameObject("BellowsGlow").AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.type = LightType.Point;
        l.color = new Color(1f, 0.5f, 0.1f);
        l.range = 4f;
        l.intensity = 2f;
    }

    private void OnEnable()  { GameEvents.ArrowHit += OnArrowHit; }
    private void OnDisable() { GameEvents.ArrowHit -= OnArrowHit; }

    private void Update()
    {
        // Körük gibi nefes al: şiş, in
        if (visual == null) return;
        float breathe = 1f + 0.12f * Mathf.Sin(Time.time * 4f);
        visual.localScale = baseScale * breathe;
    }

    public void TakeHit(int damage, Vector3 point, Vector3 direction)
    {
        if (owner == null || owner.IsDead) return;
        owner.TakeHit(Mathf.RoundToInt(damage * multiplier), point, direction);
        GameAudio.PlayAt("bellows_hit", transform.position);   // Körüğün metal gövdesi
        Feedback("KÖRÜK!");
    }

    // Ok, TakeHit'ten hemen sonra ArrowHit olayını yayınlar: tam gerilmişse bonus vuruş
    private void OnArrowHit(ArrowHitInfo info)
    {
        if (info.Collider != myCollider || !info.IsPerfect) return;
        if (owner == null || owner.IsDead) return;
        owner.TakeHit(info.Damage, info.Point, info.Direction);
        Feedback("TAM İSABET! KÖRÜK PATLADI!");
        CameraShake shake = Camera.main != null ? Camera.main.GetComponent<CameraShake>() : null;
        if (shake != null) shake.AddTrauma(0.3f);
    }

    private void Feedback(string text)
    {
        feedbackText = text;
        feedbackUntil = Time.unscaledTime + 0.8f;
    }

    private void OnGUI()
    {
        if (Time.unscaledTime > feedbackUntil || PauseMenu.IsPaused) return;
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = new Color(1f, 0.6f, 0.15f);
        GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 40), feedbackText, style);
    }
}
