using UnityEngine;
using UnityEngine.InputSystem;

// Trigger collider'ı olan bir objeye takılır. Oyuncu alana girince yazı çıkar,
// E'ye basınca seçilen eylemi yapar. Hem Oba portalı hem oda çıkış kapısı olarak kullanılır.
[RequireComponent(typeof(Collider))]
public class PortalTrigger : MonoBehaviour
{
    public enum PortalAction
    {
        StartRun,     // Oba -> ilk oda (yeni koşu)
        NextRoom,     // Oda -> sonraki oda (can taşınır)
        ReturnToOba   // Koşuyu bitirip Oba'ya dön
    }

    [SerializeField] private PortalAction action = PortalAction.StartRun;
    [SerializeField] private string promptText = "[E] Tamu'ya Geç";

    [Header("Görsel")]
    [SerializeField] private float spinSpeed = 30f;   // derece/sn — portal yavaşça dönsün

    private PlayerHealth playerInside;   // null = içeride kimse yok
    private bool used;                   // Aynı anda iki kez tetiklenmesin

    private void Reset()
    {
        // Component ilk eklendiğinde (veya ⋮ > Reset) collider'ı otomatik trigger yap
        GetComponent<Collider>().isTrigger = true;
    }

    // CharacterController da trigger olaylarını tetikler
    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth p = other.GetComponentInParent<PlayerHealth>();
        if (p != null) playerInside = p;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null) playerInside = null;
    }

    private void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (used || playerInside == null || playerInside.IsDead || PauseMenu.IsPaused) return;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            used = true;
            GameAudio.Play("door_enter");
            switch (action)
            {
                case PortalAction.StartRun:    Run.Begin(); break;
                case PortalAction.NextRoom:
                    // Kapının üstünde bir ödül varsa (DoorReward) sonraki oda onu verir
                    DoorReward door = GetComponent<DoorReward>();
                    Run.AdvanceRoom(playerInside.Health, door != null ? door.Reward : RoomReward.Boon);
                    break;
                case PortalAction.ReturnToOba: Run.Victory(); break;
            }
        }
    }

    private void OnGUI()
    {
        if (playerInside == null || used) return;
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 40), promptText, style);
    }
}
