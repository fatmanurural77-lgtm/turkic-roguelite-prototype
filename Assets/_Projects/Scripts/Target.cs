using UnityEngine;

// Hedef küplere takılır. Vurulunca kırmızı yanıp söner, geri savrulur,
// canı bitince kaybolur ve birkaç saniye sonra başladığı yerde yeniden doğar.
public class Target : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashTime = 0.08f;
    [SerializeField] private float knockback = 3f;      // Darbe kuvveti (Rigidbody varsa)
    [SerializeField] private float respawnTime = 2f;

    private Renderer rend;
    private Collider col;
    private Rigidbody rb;
    private Color baseColor;

    private int health;
    private float flashTimer;
    private bool isFlashing;
    private bool isDead;
    private float respawnTimer;
    private Vector3 startPos;
    private Quaternion startRot;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit'in renk alanı

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();
        rb = GetComponent<Rigidbody>();
        baseColor = rend.material.GetColor(BaseColorId);   // .material = bu objeye özel kopya
        health = maxHealth;
        startPos = transform.position;
        startRot = transform.rotation;
    }

    public void TakeHit(int damage, Vector3 point, Vector3 direction)
    {
        if (isDead) return;

        health -= damage;
        flashTimer = flashTime;

        if (rb != null)
            rb.AddForceAtPosition(direction * knockback, point, ForceMode.Impulse);

        if (health <= 0) Die();
    }

    private void Update()
    {
        // --- Yanıp sönme: sadece durum değiştiğinde rengi yaz ---
        flashTimer -= Time.deltaTime;
        bool shouldFlash = flashTimer > 0f;
        if (shouldFlash != isFlashing)
        {
            isFlashing = shouldFlash;
            rend.material.SetColor(BaseColorId, isFlashing ? flashColor : baseColor);
        }

        // --- Yeniden doğma ---
        if (isDead)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f) Respawn();
        }
    }

    private void Die()
    {
        isDead = true;
        respawnTimer = respawnTime;
        rend.enabled = false;
        col.enabled = false;
        if (rb != null) rb.isKinematic = true;
    }

    private void Respawn()
    {
        isDead = false;
        health = maxHealth;
        transform.SetPositionAndRotation(startPos, startRot);
        rend.enabled = true;
        col.enabled = true;
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
