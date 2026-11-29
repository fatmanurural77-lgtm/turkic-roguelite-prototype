using UnityEngine;

// Lavı canlı gösterir: yüzeyin parlaklığı ve üstündeki ışık, yavaş yavaş "nefes alır" ve titrer.
// RoomAtmosphere her lav için bunu kendisi ekler; sahneye elle konmaz.
// Perlin gürültüsü: rastgele ama yumuşak değişen bir sayı (C++'ta bir noise kütüphanesinin 1D örneği gibi).
public class LavaFlicker : MonoBehaviour
{
    private Material mat;
    private Light lavaLight;
    private Color baseEmission;
    private float baseIntensity;
    private float seed;

    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    public void Init(Material material, Light light, Color emission)
    {
        mat = material;
        lavaLight = light;
        baseEmission = emission;
        baseIntensity = light != null ? light.intensity : 0f;
        seed = Random.Range(0f, 100f);   // Her lav kendi ritminde
    }

    private void Update()
    {
        float t = Time.time;
        float slow = Mathf.PerlinNoise(seed, t * 0.35f);          // Yavaş nefes (birkaç saniyelik)
        float fast = Mathf.PerlinNoise(seed + 50f, t * 3f);       // Hızlı titreme
        float k = 0.75f + 0.35f * slow + 0.12f * (fast - 0.5f);

        if (mat != null) mat.SetColor(EmissionColorId, baseEmission * k);
        if (lavaLight != null) lavaLight.intensity = baseIntensity * (0.8f + 0.3f * slow + 0.15f * fast);
    }
}
