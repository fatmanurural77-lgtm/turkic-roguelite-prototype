using UnityEngine;

// Lav gibi tehlikeli alanlara takılır (trigger collider). İçinde duran oyuncu
// belirli aralıklarla hasar alır. Düşmanlar lava girmez: NavMesh'te "Not Walkable" işaretlenir.
[RequireComponent(typeof(Collider))]
public class HazardZone : MonoBehaviour
{
    [SerializeField] private int damagePerTick = 8;
    [SerializeField] private float tickInterval = 0.5f;   // saniye
    [SerializeField] private float firstTickDelay = 0.1f; // Kenara değer değmez değil, minik bir tolerans

    [SerializeField] private float safeHeight = 0.1f;     // Ayaklar lav yüzeyinin bu kadar üstündeyse (köprü, zıplama) yanmaz

    private PlayerHealth playerInside;
    private CharacterController playerBody;
    private float tickTimer;
    private float meshTopLocal = 0.5f;   // Lav modelinin üst yüzeyi, KENDİ yerel uzayında (küp için 0.5)
    private float worldTop = float.NaN;

    private void Awake()
    {
        // Modelin üst yüzeyini yerel uzayda bul. (Dünya kutusu kullanmıyoruz: lav biraz eğikse
        // uzun bir şeridin dünya kutusu olduğundan çok daha yüksek çıkar.)
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) meshTopLocal = mf.sharedMesh.bounds.max.y;
        Renderer r = GetComponent<Renderer>();
        if (r != null && r.isPartOfStaticBatch) worldTop = r.bounds.max.y;
    }

    // Oyuncu lavın üstünde bir şeyde mi duruyor (köprü) ya da havada mı (lavın üstünden zıplıyor)?
    private bool FeetAboveLava()
    {
        if (playerBody == null) return false;
        Bounds b = playerBody.bounds;
        Vector3 feet = new Vector3(b.center.x, b.min.y, b.center.z);

        // Ayakların TAM ALTINDAKİ lav yüzeyi: ayağı lavın yerel uzayına çevir, yüksekliği
        // yüzeye eşitle, dünyaya geri çevir. Lav eğik ya da dönük olsa da doğru çıkar.
        if (!float.IsNaN(worldTop)) return feet.y > worldTop + safeHeight;
        Vector3 local = transform.InverseTransformPoint(feet);
        Vector3 surface = transform.TransformPoint(new Vector3(local.x, meshTopLocal, local.z));
        return feet.y > surface.y + safeHeight;
    }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth p = other.GetComponentInParent<PlayerHealth>();
        if (p == null) return;
        playerInside = p;
        playerBody = p.GetComponent<CharacterController>();
        tickTimer = firstTickDelay;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null) playerInside = null;
    }

    private void Update()
    {
        if (playerInside == null) return;
        if (FeetAboveLava()) { tickTimer = firstTickDelay; return; }   // Köprüdesin: yanma, inersen sayaç baştan

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            // Kaynak = oyuncunun kendi konumu -> geri savrulma yok (lavda savrulmak saçma olur)
            playerInside.TakeDamage(damagePerTick, playerInside.transform.position, "lava");
            tickTimer = tickInterval;
        }
    }
}
