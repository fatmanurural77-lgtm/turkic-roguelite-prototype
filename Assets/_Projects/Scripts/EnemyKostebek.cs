using UnityEngine;

public class EnemyKostebek : EnemyBase
{
    [Header("Parçalar")]
    [SerializeField] private Transform body;
    [SerializeField] private Collider hitbox;
    [SerializeField] private GameObject mound;
    [SerializeField] private ParticleSystem dirt;

    [Header("Kazma")]
    [SerializeField] private float buriedDepth = 1.4f;
    [SerializeField] private float surfaceRange = 1.2f;
    [SerializeField] private float telegraphTime = 0.7f;
    [SerializeField] private float riseTime = 0.15f;
    [SerializeField] private float sinkTime = 0.45f;
    [SerializeField] private float maxBurrowTime = 4f;

    [Header("Saldırı")]
    [SerializeField] private int eruptDamage = 14;
    [SerializeField] private float eruptRadius = 1.7f;
    [SerializeField] private float surfacedTime = 3.5f;
    [SerializeField] private float burrowCooldown = 1.2f;
    [SerializeField] private Color telegraphColor = new Color(1f, 0.2f, 0.1f);

    private enum State { Burrowed, Telegraph, Rising, Surfaced, Sinking }

    private State state = State.Burrowed;
    private float timer;
    private float cooldown;
    private float depth;
    private float burrowedFor;
    private GameObject marker;

    protected override bool CanTakeDamage => state == State.Surfaced || state == State.Rising || state == State.Sinking;
    protected override float ShoveResistance => 0.6f;

    protected override void Awake()
    {
        base.Awake();
        depth = buriedDepth;
        cooldown = burrowCooldown;
        SetBuried(true);
        UpdateBody();
    }

    protected override bool UpdateBehavior(float dt)
    {
        bool stop = true;
        switch (state)
        {
            case State.Burrowed:
                stop = false;
                cooldown -= dt;
                burrowedFor += dt;
                repathTimer -= dt;
                if (player != null && repathTimer <= 0f)
                {
                    agent.SetDestination(player.position);
                    repathTimer = repathInterval;
                }
                if (PlayerAlive && cooldown <= 0f && (FlatDistance() < surfaceRange || burrowedFor >= maxBurrowTime))
                {
                    burrowedFor = 0f;
                    state = State.Telegraph;
                    timer = telegraphTime;
                    ShowMarker();
                }
                break;

            case State.Telegraph:
                timer -= dt;
                if (dirt != null && !dirt.isPlaying) dirt.Play();
                if (timer <= 0f)
                {
                    state = State.Rising;
                    timer = riseTime;
                    SetBuried(false);
                }
                break;

            case State.Rising:
                timer -= dt;
                depth = Mathf.MoveTowards(depth, 0f, buriedDepth / riseTime * dt);
                if (timer <= 0f)
                {
                    depth = 0f;
                    Erupt();
                    state = State.Surfaced;
                    timer = surfacedTime;
                }
                break;

            case State.Surfaced:
                timer -= dt;
                FacePlayer(dt, 240f);
                if (timer <= 0f)
                {
                    state = State.Sinking;
                    timer = sinkTime;
                    if (dirt != null) dirt.Play();
                }
                break;

            case State.Sinking:
                timer -= dt;
                depth = Mathf.MoveTowards(depth, buriedDepth, buriedDepth / sinkTime * dt);
                if (timer <= 0f)
                {
                    state = State.Burrowed;
                    cooldown = burrowCooldown;
                    SetBuried(true);
                }
                break;
        }

        UpdateBody();
        return stop;
    }

    private float FlatDistance()
    {
        Vector3 flat = player.position - transform.position;
        flat.y = 0f;
        return flat.magnitude;
    }

    private void Erupt()
    {
        HideMarker();
        if (shake != null) shake.AddTrauma(0.18f);
        if (dirt != null) dirt.Emit(30);
        if (PlayerAlive && FlatDistance() < eruptRadius)
            playerHealth.TakeDamage(eruptDamage, transform.position);
    }

    private void SetBuried(bool buried)
    {
        if (hitbox != null) hitbox.enabled = !buried;
        if (body != null) body.gameObject.SetActive(!buried);
        if (mound != null) mound.SetActive(buried);
        if (dirt != null)
        {
            ParticleSystem.EmissionModule e = dirt.emission;
            e.enabled = buried;
            if (buried) dirt.Play();
        }
    }

    private void UpdateBody()
    {
        if (body == null) return;
        float wobble = state == State.Telegraph ? Mathf.Sin(Time.time * 40f) * 0.03f : 0f;
        body.localPosition = new Vector3(wobble, -depth, 0f);
        if (mound != null && mound.activeSelf)
        {
            float pulse = state == State.Telegraph ? 1f + Mathf.Sin(Time.time * 30f) * 0.12f : 1f;
            mound.transform.localScale = new Vector3(0.9f * pulse, 0.22f * pulse, 0.9f * pulse);
        }
    }

    private void ShowMarker()
    {
        if (marker == null)
        {
            marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "KostebekUyari";
            Destroy(marker.GetComponent<Collider>());
            marker.GetComponent<Renderer>().sharedMaterial = GlowMaterial(telegraphColor);
            marker.transform.localScale = new Vector3(eruptRadius * 2f, 0.01f, eruptRadius * 2f);
        }
        marker.SetActive(true);
        marker.transform.position = transform.position + Vector3.up * 0.03f;
    }

    private void HideMarker()
    {
        if (marker != null) marker.SetActive(false);
    }

    protected override bool TryGetStateColor(out Color color)
    {
        color = telegraphColor;
        return state == State.Telegraph;
    }

    private void OnDestroy()
    {
        if (marker != null) Destroy(marker);
    }
}
