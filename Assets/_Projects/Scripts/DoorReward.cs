using UnityEngine;

// Oda çıkış kapısına (PortalTrigger: NextRoom ile aynı objeye) takılır.
// Oda temizlenince WaveManager kapıya bir ödül atar; kapı o renge boyanır,
// üstünde ödülün adı yazar ve renkli bir ışık yayar. Hangi kapıdan geçersen o ödülü alırsın.
public class DoorReward : MonoBehaviour
{
    [SerializeField] private float labelHeight = 3f;     // Yazı kapının pivot'undan kaç metre yukarıda
    [SerializeField] private float labelDistance = 40f;

    public RoomReward Reward { get; private set; } = RoomReward.Boon;
    public bool LeadsToBoss { get; private set; }

    private Light glow;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    public void SetReward(RoomReward reward)
    {
        Reward = reward;
        LeadsToBoss = false;
        Paint(RoomRewards.Tint(reward));
    }

    public void SetBoss()
    {
        LeadsToBoss = true;
        Paint(new Color(1f, 0.25f, 0.1f));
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

    private void OnGUI()
    {
        if (PauseMenu.IsPaused) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * labelHeight);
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
