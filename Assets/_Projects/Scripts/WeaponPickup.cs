using UnityEngine;
using UnityEngine.InputSystem;

// Oba'daki silah sehpasına takılır (trigger collider). Yanına gelince yazı çıkar,
// E'ye basınca bu silah seçilir ve hemen elinde belirir.
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponType weapon = WeaponType.Bow;
    [SerializeField] private string weaponName = "Yay";
    [SerializeField] private Transform display;        // Sehpanın üstünde dönen model (isteğe bağlı)
    [SerializeField] private float spinSpeed = 45f;

    private bool playerInside;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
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
        if (display != null) display.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (PauseMenu.IsPaused) return;
        if (!playerInside || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        Run.SelectedWeapon = weapon;
        WeaponLoadout loadout = FindFirstObjectByType<WeaponLoadout>();
        if (loadout != null) loadout.Equip(weapon);
    }

    private void OnGUI()
    {
        if (!playerInside) return;
        bool selected = Run.SelectedWeapon == weapon;
        string text = selected ? $"{weaponName} (seçili)" : $"[E] {weaponName} al";
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, Screen.height * 0.62f, Screen.width, 40), text, style);
    }
}
