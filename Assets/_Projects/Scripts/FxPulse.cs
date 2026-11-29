using UnityEngine;

// Kısa ömürlü parlayan bir şekil: doğar, büyür (ya da küçülür), kaybolur.
// Şok dalgası halkası gibi basit efektler için. Sahneye konmaz, koddan çağrılır:
//   FxPulse.Spawn(PrimitiveType.Cylinder, konum, dönüş, başlangıçBoyu, bitişBoyu, renk, süre);
// (C++/SFML benzetmesi: her karede ölçeği lerp'lenen, süresi bitince silinen geçici bir sf::Shape.)
public class FxPulse : MonoBehaviour
{
    private Vector3 from, to;
    private float life, t;

    public static void Spawn(PrimitiveType shape, Vector3 position, Quaternion rotation,
                             Vector3 fromScale, Vector3 toScale, Color color, float lifetime)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        Destroy(go.GetComponent<Collider>());   // Sadece görsel: kimseye çarpmasın
        go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = fromScale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = EnemyBase.GlowMaterial(color);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        FxPulse p = go.AddComponent<FxPulse>();
        p.from = fromScale;
        p.to = toScale;
        p.life = Mathf.Max(0.01f, lifetime);
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / life);
        k = 1f - (1f - k) * (1f - k);   // Hızlı başlar, yavaşlayarak biter (ease-out)
        transform.localScale = Vector3.Lerp(from, to, k);
        if (t >= life) Destroy(gameObject);
    }
}
