using UnityEngine;

public class EnemyKarakus : EnemyBase
{
    [Header("Uçuş")]
    [SerializeField] private Transform body;
    [SerializeField] private float flyHeight = 3.2f;
    [SerializeField] private float orbitRadius = 7f;
    [SerializeField] private float orbitDegreesPerSecond = 45f;
    [SerializeField] private float bankAngle = 25f;

    [Header("Dalış")]
    [SerializeField] private int diveDamage = 12;
    [SerializeField] private float diveCooldown = 3.5f;
    [SerializeField] private float telegraphTime = 0.75f;
    [SerializeField] private float diveSpeed = 15f;
    [SerializeField] private float hitRadius = 1.3f;
    [SerializeField] private float groundedTime = 1.4f;
    [SerializeField] private float climbTime = 0.8f;
    [SerializeField] private Color telegraphColor = new Color(1f, 0.85f, 0.1f);

    private enum State { Climb, Orbit, Telegraph, Dive, Grounded }

    private State state = State.Climb;
    private float timer;
    private float cooldown;
    private float angle;
    private float height;
    private float diveStartHeight;
    private float diveDistance;
    private Vector3 diveTarget;
    private bool diveHit;
    private float bank;
    private GameObject marker;

    protected override float ShoveResistance => state == State.Grounded ? 0f : 0.7f;

    protected override void Awake()
    {
        base.Awake();
        angle = Random.Range(0f, 360f);
        cooldown = diveCooldown * Random.Range(0.6f, 1.2f);
        height = 0.3f;
        timer = climbTime;
        agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.NoObstacleAvoidance;
        if (body != null)
        {
            GameObject go = new GameObject("KarakusIsik");
            go.transform.SetParent(body, false);
            go.transform.localPosition = Vector3.up * 0.6f;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.45f, 0.15f);
            l.range = 4.5f;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }
    }

    protected override bool UpdateBehavior(float dt)
    {
        bool stop = false;
        switch (state)
        {
            case State.Climb:
                timer -= dt;
                height = Mathf.MoveTowards(height, flyHeight, flyHeight / climbTime * dt);
                Orbit(dt);
                if (timer <= 0f) state = State.Orbit;
                break;

            case State.Orbit:
                height = Mathf.MoveTowards(height, flyHeight, 3f * dt);
                Orbit(dt);
                cooldown -= dt;
                if (cooldown <= 0f && PlayerAlive && !IsStunned)
                {
                    state = State.Telegraph;
                    timer = telegraphTime;
                    ShowMarker(player.position);
                }
                break;

            case State.Telegraph:
                stop = true;
                timer -= dt;
                FacePlayer(dt, 720f);
                if (PlayerAlive && marker != null) marker.transform.position = Ground(player.position);
                if (timer <= 0f) BeginDive();
                break;

            case State.Dive:
                stop = true;
                Dive(dt);
                break;

            case State.Grounded:
                stop = true;
                height = Mathf.MoveTowards(height, 0.35f, 6f * dt);
                timer -= dt;
                if (timer <= 0f)
                {
                    state = State.Climb;
                    timer = climbTime;
                    cooldown = diveCooldown;
                }
                break;
        }

        UpdateBody(dt);
        return stop;
    }

    private void Orbit(float dt)
    {
        if (player == null) return;
        angle += orbitDegreesPerSecond * dt;
        Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * orbitRadius;
        repathTimer -= dt;
        if (repathTimer <= 0f)
        {
            agent.SetDestination(player.position + offset);
            repathTimer = repathInterval;
        }
        Vector3 v = agent.velocity;
        v.y = 0f;
        if (v.sqrMagnitude > 0.05f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 360f * dt);
    }

    private void BeginDive()
    {
        state = State.Dive;
        diveHit = false;
        diveTarget = PlayerAlive ? player.position : transform.position + transform.forward * 4f;
        diveTarget.y = transform.position.y;
        diveStartHeight = height;
        diveDistance = Mathf.Max(0.5f, Vector3.Distance(transform.position, diveTarget));
        Vector3 dir = diveTarget - transform.position;
        if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
    }

    private void Dive(float dt)
    {
        Vector3 to = diveTarget - transform.position;
        to.y = 0f;
        float remaining = to.magnitude;
        float step = diveSpeed * dt;
        if (remaining > 0.05f) agent.Move(to.normalized * Mathf.Min(step, remaining));
        height = Mathf.Lerp(0.4f, diveStartHeight, Mathf.Clamp01(remaining / diveDistance));

        if (!diveHit && PlayerAlive && height < 1.8f)
        {
            Vector3 flat = player.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude < hitRadius)
            {
                diveHit = true;
                playerHealth.TakeDamage(diveDamage, transform.position);
            }
        }

        if (remaining <= 0.1f)
        {
            state = State.Grounded;
            timer = groundedTime;
            HideMarker();
            if (shake != null) shake.AddTrauma(0.12f);
        }
    }

    private void UpdateBody(float dt)
    {
        if (body == null) return;
        float targetBank = 0f;
        if (state == State.Orbit || state == State.Climb) targetBank = -bankAngle;
        bank = Mathf.MoveTowards(bank, targetBank, 60f * dt);
        float pitch = state == State.Dive ? 35f : 0f;
        float flap = state == State.Grounded ? 0f : Mathf.Sin(Time.time * 9f + angle) * 0.08f;
        body.localPosition = new Vector3(0f, height + flap, 0f);
        body.localRotation = Quaternion.Euler(pitch, 0f, bank);
    }

    private static Vector3 Ground(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.03f;
        return new Vector3(p.x, p.y - 0.95f, p.z);
    }

    private void ShowMarker(Vector3 at)
    {
        if (marker == null)
        {
            marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "KarakusHedef";
            Destroy(marker.GetComponent<Collider>());
            marker.GetComponent<Renderer>().sharedMaterial = GlowMaterial(telegraphColor);
            marker.transform.localScale = new Vector3(hitRadius * 2f, 0.01f, hitRadius * 2f);
        }
        marker.SetActive(true);
        marker.transform.position = Ground(at);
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

    protected override void OnHit()
    {
        if (state == State.Telegraph)
        {
            HideMarker();
            state = State.Orbit;
            cooldown = diveCooldown * 0.5f;
        }
    }

    private void OnDestroy()
    {
        if (marker != null) Destroy(marker);
    }
}
