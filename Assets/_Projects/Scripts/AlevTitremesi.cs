using UnityEngine;

[RequireComponent(typeof(Light))]
public class AlevTitremesi : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float siddet = 0.22f;
    [SerializeField] private float hiz = 5f;
    [SerializeField] private float kayma = 0.04f;

    private Light isik;
    private float temel;
    private float tohum;
    private Vector3 temelPos;

    private void Awake()
    {
        isik = GetComponent<Light>();
        temel = isik.intensity;
        tohum = Random.value * 100f;
        temelPos = transform.localPosition;
    }

    public void Guclendir(float yogunluk, float menzil)
    {
        if (isik == null) Awake();
        temel *= yogunluk;
        isik.range *= menzil;
    }

    private void Update()
    {
        float t = Time.time * hiz + tohum;
        float n = Mathf.PerlinNoise(t, tohum) * 2f - 1f;
        isik.intensity = temel * (1f + n * siddet);
        Vector3 d = new Vector3(Mathf.PerlinNoise(tohum, t) - 0.5f, Mathf.PerlinNoise(t * 0.7f, t) - 0.5f, Mathf.PerlinNoise(t, t * 1.3f) - 0.5f);
        transform.localPosition = temelPos + d * kayma;
    }
}
