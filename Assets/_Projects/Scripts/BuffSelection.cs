using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// WaveManager ile aynı objeye takılır. Oda temizlenince havuzdan rastgele 3 buff gösterir,
// oyuncu 1/2/3 tuşlarıyla birini seçer. (Şimdilik OnGUI; sonraki adımda gerçek UI kartları.)
public class BuffSelection : MonoBehaviour
{
    [SerializeField] private BuffPool pool;
    [SerializeField] private int choiceCount = 3;

    private readonly List<BuffDefinition> choices = new List<BuffDefinition>();
    private Action onChosen;
    private bool isOpen;

    public bool IsOpen => isOpen;

    public void Show(Action onDone)
    {
        PickRandomChoices();
        if (choices.Count == 0)   // Havuz boş ya da her şey maksimumda: seçim atla
        {
            onDone?.Invoke();
            return;
        }
        onChosen = onDone;
        isOpen = true;
    }

    private void Update()
    {
        if (!isOpen || PauseMenu.IsPaused) return;
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame) Choose(0);
        else if (kb.digit2Key.wasPressedThisFrame) Choose(1);
        else if (kb.digit3Key.wasPressedThisFrame) Choose(2);
    }

    private void Choose(int index)
    {
        if (index >= choices.Count) return;
        BuffDefinition def = choices[index];
        isOpen = false;

        Apply(def);
        onChosen?.Invoke();
    }

    private static void Apply(BuffDefinition def)
    {
        PlayerStats stats = FindFirstObjectByType<PlayerStats>();
        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();

        if (def.stat == BuffDefinition.StatType.Heal)
        {
            if (health != null) health.Heal(Mathf.RoundToInt(def.value));
            return;   // Anlık etki: koşu listesine eklenmez
        }

        Run.AddBuff(def);
        if (stats != null) stats.Rebuild();

        // Maks. can artınca aynı miktar iyileş (yoksa yeni can barı boş görünür)
        if (def.stat == BuffDefinition.StatType.MaxHealth && health != null)
            health.Heal(Mathf.RoundToInt(def.value));
    }

    private void PickRandomChoices()
    {
        choices.Clear();
        if (pool == null) { Debug.LogWarning("BuffSelection: Pool atanmamış.", this); return; }

        // Adaylar: maksimum yığına ulaşmamış buff'lar
        List<BuffDefinition> candidates = new List<BuffDefinition>();
        foreach (BuffDefinition b in pool.buffs)
            if (b != null && Run.CountOf(b) < b.maxStacks && b.AllowedFor(Run.SelectedWeapon)) candidates.Add(b);

        // Fisher-Yates karıştırma: her sıralama eşit olasılıklı (std::shuffle'ın yaptığı şey)
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);   // std::swap
        }

        for (int i = 0; i < Mathf.Min(choiceCount, candidates.Count); i++)
            choices.Add(candidates[i]);
    }

    private void OnGUI()
    {
        if (!isOpen) return;

        const float cardW = 240f, cardH = 170f, gap = 30f;
        float totalW = choices.Count * cardW + (choices.Count - 1) * gap;
        float x0 = (Screen.width - totalW) * 0.5f;
        float y0 = Screen.height * 0.38f;
        Texture2D tex = Texture2D.whiteTexture;
        Color old = GUI.color;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, wordWrap = true };
        GUIStyle descStyle  = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter, wordWrap = true };
        GUIStyle keyStyle   = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.LowerCenter };
        GUIStyle header     = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };

        GUI.Label(new Rect(0, y0 - 50, Screen.width, 40), "Bir güç seç", header);

        for (int i = 0; i < choices.Count; i++)
        {
            BuffDefinition b = choices[i];
            Rect r = new Rect(x0 + i * (cardW + gap), y0, cardW, cardH);

            GUI.color = new Color(0f, 0f, 0f, 0.75f);           // Kart zemini
            GUI.DrawTexture(r, tex);
            GUI.color = b.color;                                 // Üstte renkli şerit
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 6f), tex);
            GUI.color = Color.white;

            GUI.Label(new Rect(r.x + 10, r.y + 16, r.width - 20, 30), b.title, titleStyle);
            GUI.Label(new Rect(r.x + 10, r.y + 56, r.width - 20, 70), b.description, descStyle);

            int owned = Run.CountOf(b);
            string stacks = b.stat == BuffDefinition.StatType.Heal ? "" : $"   ({owned}/{b.maxStacks})";
            GUI.Label(new Rect(r.x, r.y, r.width, r.height - 10), $"[{i + 1}]{stacks}", keyStyle);
        }

        GUI.color = old;
    }
}
