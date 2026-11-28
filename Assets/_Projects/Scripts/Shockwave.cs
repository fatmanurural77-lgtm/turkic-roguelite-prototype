using System.Collections.Generic;
using UnityEngine;

// Boss yere çakılınca yayılan, genişleyen bir taş halkası. Kodla oluşturulur (prefab gerekmez).
// Halka, oyuncu YERDEYKEN ona değerse hasar verir: üstünden zıplayarak kaçılır!
public class Shockwave : MonoBehaviour
{
    private const int RockCount = 36;   // Halkayı oluşturan küp sayısı

    private float startRadius, endRadius, duration, thickness;
    private int damage;
    private float timer;
    private bool hasHit;
    private PlayerHealth player;
    private CharacterController playerController;
    private readonly List<Transform> rocks = new List<Transform>();

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    // "Fabrika" fonksiyonu: objeyi oluşturup ayarlayan tek giriş noktası (C++: static create())
    public static void Spawn(Vector3 groundCenter, float startR, float endR, float seconds,
                             float ringThickness, int ringDamage, Color color, PlayerHealth target)
    {
        GameAudio.PlayAt("boss_slam", groundCenter);   // Çekicin yere inişi
        GameObject go = new GameObject("Shockwave");
        go.transform.position = groundCenter;
        go.AddComponent<Shockwave>().Init(startR, endR, seconds, ringThickness, ringDamage, color, target);
    }

    private void Init(float startR, float endR, float seconds, float ringThickness, int ringDamage,
                      Color color, PlayerHealth target)
    {
        startRadius = startR;
        endRadius = endR;
        duration = seconds;
        thickness = ringThickness;
        damage = ringDamage;
        player = target;
        if (player != null) playerController = player.GetComponent<CharacterController>();

        // Tek bir materyal oluştur, tüm küpler onu PAYLAŞSIN (36 kopya yerine 1)
        Material shared = null;
        for (int i = 0; i < RockCount; i++)
        {
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rock.GetComponent<Collider>());
            rock.transform.SetParent(transform, false);
            rock.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);

            Renderer r = rock.GetComponent<Renderer>();
            if (shared == null)
            {
                shared = r.material;   // İlk küpün kopyası
                shared.SetColor(BaseColorId, color);
                shared.EnableKeyword("_EMISSION");
                shared.SetColor(EmissionId, color * 3f);
            }
            r.sharedMaterial = shared;
            rocks.Add(rock.transform);
        }
        PlaceRocks(startRadius);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = Mathf.Clamp01(timer / duration);
        float radius = Mathf.Lerp(startRadius, endRadius, t);
        PlaceRocks(radius);

        // Oyuncu halkanın üzerinde mi? Merkezden uzaklığı yarıçapa yakınsa ve yerdeyse: vur
        if (!hasHit && player != null && !player.IsDead)
        {
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            bool grounded = playerController == null || playerController.isGrounded;
            if (grounded && Mathf.Abs(d.magnitude - radius) < thickness)
            {
                player.TakeDamage(damage, transform.position);
                hasHit = true;
            }
        }

        if (t >= 1f) Destroy(gameObject);
    }

    // Küpleri çemberin üzerine eşit aralıklarla diz (kutupsal -> kartezyen koordinat)
    private void PlaceRocks(float radius)
    {
        for (int i = 0; i < rocks.Count; i++)
        {
            float a = i * Mathf.PI * 2f / rocks.Count;
            rocks[i].localPosition = new Vector3(Mathf.Cos(a) * radius, 0.15f, Mathf.Sin(a) * radius);
            rocks[i].localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
        }
    }
}
