using UnityEngine;

// Oda çıkış kapısına (PortalTrigger: NextRoom ile aynı objeye) takılır.
// Oda temizlenince WaveManager kapıya bir ödül atar; kapı o renge boyanır,
// üstünde ödülün adı yazar ve renkli bir ışık yayar. Hangi kapıdan geçersen o ödülü alırsın.
public class DoorReward : MonoBehaviour
{
    [SerializeField] private float labelHeight = 3f;     // Yazı kapının pivot'undan kaç metre yukarıda
    [SerializeField] private float labelDistance = 40f;
    [SerializeField] private GameObject boonModel;
    [SerializeField] private GameObject kutModel;
    [SerializeField] private GameObject healModel;
    [SerializeField] private GameObject ocakModel;
    [SerializeField] private float modelHeight = 1.75f;
    [SerializeField] private float spinSpeed = 60f;

    private GameObject shown;
    private Vector3 shownBase;
    public RoomReward Reward { get; private set; } = RoomReward.Boon;
    public bool LeadsToBoss { get; private set; }

    private Light glow;
    private Light modelLight;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public void SetReward(RoomReward reward)
    {
        Reward = reward;
        LeadsToBoss = false;
        Paint(RoomRewards.Tint(reward));
        ShowModel(ModelFor(reward));
    }
    private GameObject ModelFor(RoomReward r) => r switch
    {
        RoomReward.Boon => boonModel,
        RoomReward.Kut => kutModel,
        RoomReward.Heal => healModel,
        RoomReward.Ocak => ocakModel,
        _ => null
    };

    public void SetBoss()
    {
        LeadsToBoss = true;
        Paint(new Color(1f, 0.25f, 0.1f));
        ShowModel(null);
    }

    private void Paint(Color c)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.material.SetColor(BaseColorId, c);

        if (glow == null)
        {
            GameObject go = new GameObject("DoorGlow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.5f;
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 7f;
            glow.intensity = 2.5f;
        }
        glow.color = c;
    }

    private void ShowModel(GameObject prefab)
    {
        if (shown != null) Destroy(shown);
        if (modelLight != null) modelLight.enabled = false;
        if (prefab == null) return;

        Vector3 toCenter = -transform.position;
        toCenter.y = 0f;
        shownBase = transform.position + Vector3.up * modelHeight + toCenter.normalized * 0.8f;
        shown = Instantiate(prefab, shownBase, Quaternion.identity);

        foreach (Collider c in shown.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (UnityEngine.AI.NavMeshObstacle o in shown.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>()) Destroy(o);
        if (modelLight == null)
        {
            modelLight = new GameObject("OdulIsik").AddComponent<Light>();
            modelLight.transform.SetParent(transform, true);
            modelLight.type = LightType.Point;
            modelLight.range = 3.5f;
            modelLight.intensity = 3f;
        }
        modelLight.transform.position = shownBase + toCenter.normalized * 1.2f;
        modelLight.color = Color.Lerp(glow.color, Color.white, 0.5f);
        modelLight.enabled = true;

    }

    private void Update()
    {
        if (shown == null) return;
        shown.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f);
        shown.transform.position = shownBase + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.15f;
    }

    private void OnDestroy()
    {
        if (shown != null) Destroy(shown);
    }

    private void OnGUI()
    {
        if (PauseMenu.IsPaused) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(transform.  position + Vector3.up * labelHeight);
        if (sp.z <= 0f || sp.z > labelDistance) return;
        float x = sp.x, y = Screen.height - sp.y;
        y = Mathf.Max(y, Screen.height * 0.3f);

        string title = LeadsToBoss ? "Temir Han" : RoomRewards.Title(Reward);
        string hint = LeadsToBoss ? "demirin sesi buradan geliyor" : RoomRewards.Hint(Reward);
        Color c = LeadsToBoss ? new Color(1f, 0.35f, 0.2f) : RoomRewards.Tint(Reward);

        GUIStyle big = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
        big.normal.textColor = c;
        GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperCenter };
        small.normal.textColor = new Color(0.9f, 0.85f, 0.75f);

        GUI.Label(new Rect(x - 150, y - 30, 300, 30), title, big);
        GUI.Label(new Rect(x - 150, y, 300, 24), hint, small);
    }
}
