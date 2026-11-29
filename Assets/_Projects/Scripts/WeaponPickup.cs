using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Oba'daki silahlara (Bolat'ın tezgâhı) takılır (trigger collider). Her silahın kendi tuşu var:
// [1] Yay, [2] Mızrak (ileride [3] kılıç...). Birden fazla silahın önündeysen hepsi TEK satırda yazar,
// hangi tuşun neyi aldığı görünür. [E] bilerek YOK: E, Bolat Usta ile konuşma tuşu.
// Yazı, NPC'nin "[E] ... ile konuş" satırının hemen ALTINDA durur: üst üste binmez.
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    [SerializeField] private WeaponType weapon = WeaponType.Bow;
    [SerializeField] private string weaponName = "Yay";
    [SerializeField] private Transform display;        // Üstünde dönen model (isteğe bağlı)
    [SerializeField] private float spinSpeed = 45f;

    // Oyuncunun şu an önünde durduğu silahlar (hepsinin ortak listesi: C++'ta static std::vector gibi)
    private static readonly List<WeaponPickup> inRange = new List<WeaponPickup>();
    private NarrativeDirector director;   // Konuşma sürerken yazıyı gizlemek için

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { inRange.Clear(); }

    // Silahın tuşu, türünden gelir: Yay = 1, Mızrak = 2 ...
    private int KeyNumber => (int)weapon + 1;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Start() => director = FindFirstObjectByType<NarrativeDirector>();

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMotor>() == null || inRange.Contains(this)) return;
        inRange.Add(this);
        inRange.Sort((a, b) => a.weapon.CompareTo(b.weapon));   // Hep aynı sırada: [1] Yay  [2] Mızrak
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMotor>() != null) inRange.Remove(this);
    }

    private void OnDisable() => inRange.Remove(this);

    private void Update()
    {
        if (display != null) display.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (PauseMenu.IsPaused || !inRange.Contains(this)) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        bool numberPressed = KeyNumber >= 1 && KeyNumber <= 9 && kb[Key.Digit1 + (KeyNumber - 1)].wasPressedThisFrame;
        if (numberPressed) Equip();
    }

    private void Equip()
    {
        if (Run.SelectedWeapon == weapon) return;
        Run.SelectedWeapon = weapon;
        WeaponLoadout loadout = FindFirstObjectByType<WeaponLoadout>();
        if (loadout != null) loadout.Equip(weapon);
        GameAudio.Play("spear_catch", 0.8f);   // Silahı tezgâhtan alma sesi
    }

    private void OnGUI()
    {
        // Yazıyı listedeki İLK silah çizer, diğerleri sessiz kalır: üst üste binmez
        if (inRange.Count == 0 || inRange[0] != this || PauseMenu.IsPaused) return;
        if (director != null && director.IsPlaying) return;   // Konuşma ekrandayken karışmasın

        List<string> parts = new List<string>();
        foreach (WeaponPickup p in inRange)
            parts.Add(Run.SelectedWeapon == p.weapon ? $"{p.weaponName} (elinde)" : $"[{p.KeyNumber}] {p.weaponName} al");

        GUIStyle style = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 26, alignment = TextAnchor.MiddleCenter };
        style.normal.textColor = new Color(1f, 0.92f, 0.78f);
        GUI.Label(new Rect(0, Screen.height * 0.62f + 44, Screen.width, 40), string.Join("      ·      ", parts), style);
    }
}
