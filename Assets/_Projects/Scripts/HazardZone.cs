using UnityEngine;

// Lav gibi tehlikeli alanlara takılır (trigger collider). İçinde duran oyuncu
// belirli aralıklarla hasar alır. Düşmanlar lava girmez: NavMesh'te "Not Walkable" işaretlenir.
[RequireComponent(typeof(Collider))]
public class HazardZone : MonoBehaviour
{
    [SerializeField] private int damagePerTick = 8;
    [SerializeField] private float tickInterval = 0.5f;   // saniye
    [SerializeField] private float firstTickDelay = 0.1f; // Kenara değer değmez değil, minik bir tolerans

    private PlayerHealth playerInside;
    private float tickTimer;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth p = other.GetComponentInParent<PlayerHealth>();
        if (p == null) return;
        playerInside = p;
        tickTimer = firstTickDelay;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null) playerInside = null;
    }

    private void Update()
    {
        if (playerInside == null) return;

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            // Kaynak = oyuncunun kendi konumu -> geri savrulma yok (lavda savrulmak saçma olur)
            playerInside.TakeDamage(damagePerTick, playerInside.transform.position);
            tickTimer = tickInterval;
        }
    }
}
