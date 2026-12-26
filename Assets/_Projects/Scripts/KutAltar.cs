using UnityEngine;
using UnityEngine.InputSystem;

// Oba'daki Kut Sunağı'na takılır (trigger collider). Yanına gelince Akbaş Kam'ın
// güçlendirme listesi açılır; 1-5 tuşlarıyla kut harcayıp kalıcı güçlendirme alınır.
[RequireComponent(typeof(Collider))]
public class KutAltar : MonoBehaviour
{
    private bool playerInside;
    private PlayerStats stats;
    private PlayerHealth health;
    private string message;
    private float messageTimer;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerMotor p = other.GetComponentInParent<PlayerMotor>();
        if (p == null) return;
        playerInside = true;
        stats = p.GetComponent<PlayerStats>();
        health = p.GetComponent<PlayerHealth>();
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMotor>() != null) playerInside = false;
    }

    private void Update()
    {
        messageTimer -= Time.unscaledDeltaTime;
        if (!playerInside || PauseMenu.IsPaused || Keyboard.current == null) return;

        // 1..5 tuşları -> listedeki 0..4. güçlendirme
        Key[] keys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6 };
        for (int i = 0; i < keys.Length && i < MetaUpgrades.All.Length; i++)
        {
            if (Keyboard.current[keys[i]].wasPressedThisFrame) Buy(MetaUpgrades.All[i]);
        }
    }

    private void Buy(MetaUpgrade u)
    {
        if (MetaUpgrades.IsMaxed(u)) { Say($"{u.Name} zaten tam."); return; }
        if (!MetaUpgrades.TryBuy(u)) { Say("Kut'un yetmiyor, avcı."); GameAudio.Play("altar_fail"); return; }
        GameAudio.Play("coins");

        Say($"{u.Name} artık seninle.");
        // Yeni değerleri hemen uygula ve canı doldur (Oba'dayız, ceza yok)
        if (stats != null) stats.Rebuild();
        if (health != null) health.Heal(9999);
    }

    private void Say(string text)
    {
        message = text;
        messageTimer = 2f;
    }

    private void OnGUI()
    {
        if (!playerInside || PauseMenu.IsPaused) return;

        float w = 660f, h = 70f + MetaUpgrades.All.Length * 30f;
        Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.18f, w, h);
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = old;

        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 22, fontStyle = FontStyle.Bold };
        title.normal.textColor = new Color(0.95f, 0.8f, 0.35f);
        GUIStyle row = new GUIStyle(GUI.skin.label) { fontSize = 17 };
        GUIStyle right = new GUIStyle(row) { alignment = TextAnchor.UpperRight };

        GUI.Label(new Rect(box.x + 16, box.y + 8, w - 32, 30), $"Kut Sunağı  —  Kut: {SaveSystem.Data.kut}", title);

        for (int i = 0; i < MetaUpgrades.All.Length; i++)
        {
            MetaUpgrade u = MetaUpgrades.All[i];
            int lvl = MetaUpgrades.Level(u);
            int cost = MetaUpgrades.NextCost(u);
            bool affordable = cost >= 0 && SaveSystem.Data.kut >= cost;

            row.normal.textColor = cost < 0 ? new Color(0.6f, 0.6f, 0.6f) : (affordable ? Color.white : new Color(0.75f, 0.5f, 0.5f));
            right.normal.textColor = row.normal.textColor;

            float y = box.y + 44 + i * 30;
            GUI.Label(new Rect(box.x + 16, y, w - 32, 28), $"[{i + 1}] {u.Name} ({lvl}/{u.MaxLevel})  —  {u.Description}", row);
            GUI.Label(new Rect(box.x + 16, y, w - 32, 28), cost < 0 ? "TAM" : $"{cost} kut", right);
        }

        if (messageTimer > 0f)
        {
            GUIStyle msg = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            msg.normal.textColor = new Color(0.85f, 0.75f, 0.55f);
            GUI.Label(new Rect(box.x, box.yMax + 6, w, 28), message, msg);
        }
    }
}
