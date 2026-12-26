using UnityEngine;
using UnityEngine.InputSystem;

// Oba'daki bir NPC'ye takılır (kapsül + trigger collider). Yanına gelince "[E] konuş" çıkar,
// E'ye basınca StoryDatabase'den bu NPC'nin satırları oynar. Söyleyecek YENİ bir hikâyesi
// varsa başının üstünde "!" belirir. Konuşurken oyuncuya döner.
[RequireComponent(typeof(Collider))]
public class NpcTalk : MonoBehaviour
{
    [Tooltip("StoryDatabase'deki 'npc' alanıyla BİREBİR aynı olmalı (ör. Akbaş Kam)")]
    [SerializeField] private string npcName = "Akbaş Kam";
    [SerializeField] private float labelGap = 0.35f;       // İsim yazısı kafanın kaç metre üstünde
    [SerializeField] private float labelDistance = 12f;    // Bu mesafeden uzaktaysan isim görünmez
    [SerializeField] private float turnSpeed = 6f;

    private bool playerInside;
    private Transform player;
    private NarrativeDirector director;
    private bool talking;
    private float headHeight = 2f;   // Pivot'tan kafanın tepesine (modelden hesaplanır)
    private Animator anim;           // 3D modeli varsa: konuşurken el kol hareketi
    private bool wasTalking;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Start()
    {
        director = FindFirstObjectByType<NarrativeDirector>();
        PlayerMotor p = FindFirstObjectByType<PlayerMotor>();
        if (p != null) player = p.transform;
        // Kapsülün pivot'u ortasında, Blender modelinin ayağında olabilir: tepeyi modelden ölç
        Renderer r = GetComponentInChildren<SkinnedMeshRenderer>();   // 3D model varsa onun tepesi
        if (r == null) r = GetComponentInChildren<Renderer>();
        if (r != null) headHeight = r.bounds.max.y - transform.position.y;
        anim = GetComponentInChildren<Animator>();

        if (director == null) Debug.LogWarning("NpcTalk: sahnede NarrativeDirector yok (Player prefab'ında olmalı).", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMotor>() != null) playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMotor>() != null) playerInside = false;
    }

    private void Update()
    {
        if (director == null) return;
        if (talking && !director.IsPlaying) talking = false;
        if (talking != wasTalking)
        {
            wasTalking = talking;
            if (anim != null && anim.HasState(0, Animator.StringToHash("Talk")))
                anim.CrossFade(talking ? "Talk" : "Locomotion", 0.25f);
        }

        // Konuşurken oyuncuya dön (sadece Y ekseninde)
        if (talking && player != null)
        {
            Vector3 dir = player.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }

        if (PauseMenu.IsPaused || !playerInside || Keyboard.current == null) return;
        if (!Keyboard.current.eKey.wasPressedThisFrame) return;
        EzgiSoru soru = GetComponent<EzgiSoru>();
        if (soru != null && soru.IsOpen) return;
        if (soru != null && soru.TryOpen()) { talking = true; return; }
        if (director.Talk(npcName)) talking = true;
    }

    private void OnGUI()
    {
        if (director == null || PauseMenu.IsPaused) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 head = transform.position + Vector3.up * (headHeight + labelGap);
        Vector3 sp = cam.WorldToScreenPoint(head);
        if (sp.z <= 0f || sp.z > labelDistance) return;   // Arkamızda ya da çok uzakta

        float x = sp.x, y = Screen.height - sp.y;          // GUI'de y aşağı doğru artar (ekran koordinatının tersi)

        if (director.HasNewTalk(npcName) && !talking)
        {
            GUIStyle bang = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
            bang.normal.textColor = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(x - 30, y - 62, 60, 40), "!", bang);
        }

        GUIStyle nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.LowerCenter };
        nameStyle.normal.textColor = new Color(0.9f, 0.85f, 0.75f);
        GUI.Label(new Rect(x - 100, y - 24, 200, 24), npcName, nameStyle);

        EzgiSoru acik = GetComponent<EzgiSoru>();
        if (playerInside && !director.IsPlaying && (acik == null || !acik.IsOpen))
        {
            GUIStyle prompt = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 40), $"[E] {npcName} ile konuş", prompt);
        }
    }
}
