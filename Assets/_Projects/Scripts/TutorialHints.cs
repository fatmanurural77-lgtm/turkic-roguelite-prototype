using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TutorialHints : MonoBehaviour
{
    private const string SeenId = "tutorial_hints";
    private static string WeaponSeenId => "tutorial_weapon_" + Run.SelectedWeapon;

    [SerializeField] private float minShowTime = 1.4f;
    [SerializeField] private float fadeTime = 0.35f;
    [SerializeField] private float doorHintTime = 7f;

    private enum Step { Move, Attack, Throw, Recall, Dash, Jump, Fight, Doors, Done }

    private Step step = Step.Done;
    private bool weaponOnly;
    private float shownFor;
    private bool did;
    private float alpha;
    private float doorTimer;

    private void OnEnable()  { GameEvents.PlayerDashed += OnDashed; GameEvents.RoomCleared += OnRoomCleared; }
    private void OnDisable() { GameEvents.PlayerDashed -= OnDashed; GameEvents.RoomCleared -= OnRoomCleared; }

    private void Start()
    {
        string scene = SceneManager.GetActiveScene().name;
        bool inArena = scene != SceneFlow.Oba && scene != SceneFlow.MainMenu;
        if (!inArena || Run.RoomIndex != 0) return;
        if (!SaveSystem.HasSeen(SeenId)) Begin(Step.Move);
        else if (!SaveSystem.HasSeen(WeaponSeenId)) { weaponOnly = true; Begin(Step.Attack); }
    }

    private void Begin(Step s)
    {
        step = s;
        shownFor = 0f;
        did = false;
    }

    private void OnDashed()
    {
        if (step == Step.Dash) did = true;
    }

    private void OnRoomCleared()
    {
        if (step == Step.Done) return;
        SaveSystem.MarkSeen(WeaponSeenId);
        if (weaponOnly) { step = Step.Done; return; }
        Begin(Step.Doors);
        doorTimer = doorHintTime;
        SaveSystem.MarkSeen(SeenId);
    }

    private void Update()
    {
        bool visible = step != Step.Done && step != Step.Fight && !PauseMenu.IsPaused;
        alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / fadeTime);
        if (step == Step.Done || PauseMenu.IsPaused) return;

        shownFor += Time.unscaledDeltaTime;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        switch (step)
        {
            case Step.Move:
                if (kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed)) did = true;
                break;
            case Step.Attack:
                if (mouse != null && (Run.SelectedWeapon == WeaponType.Bow ? mouse.leftButton.wasReleasedThisFrame : mouse.leftButton.wasPressedThisFrame)) did = true;
                break;
            case Step.Throw:
                if (mouse != null && mouse.rightButton.wasReleasedThisFrame) did = true;
                break;
            case Step.Recall:
                if (mouse != null && mouse.rightButton.wasPressedThisFrame) did = true;
                break;
            case Step.Jump:
                if (kb != null && kb.spaceKey.wasPressedThisFrame) did = true;
                break;
            case Step.Doors:
                doorTimer -= Time.unscaledDeltaTime;
                if (doorTimer <= 0f) step = Step.Done;
                return;
        }

        if (did && shownFor >= minShowTime && step < Step.Fight) Begin(Next(step));
    }

    private Step Next(Step s)
    {
        Step n = s + 1;
        if (n == Step.Throw && Run.SelectedWeapon == WeaponType.Bow) n = Step.Dash;
        if (weaponOnly && n >= Step.Dash) n = Step.Fight;
        return n;
    }

    private string Text()
    {
        switch (step)
        {
            case Step.Move:   return "<b>W A S D</b>  hareket et";
            case Step.Attack: return Run.SelectedWeapon == WeaponType.Bow
                                ? "<b>Sol tık</b>  basılı tut, gerdikten sonra bırak: ok at"
                                : "<b>Sol tık</b>  dürt (3'lü kombo)";
            case Step.Throw:  return "<b>Sağ tık</b>  basılı tut, nişan al, bırak: mızrağı fırlat";
            case Step.Recall: return "<b>Sağ tık</b>  tekrar: mızrağı geri çağır";
            case Step.Dash:   return "<b>Shift</b>  dokun: atıl, saldırıdan kaç";
            case Step.Jump:   return "<b>Space</b>  zıpla";
            case Step.Doors:  return "Bir kapıya yürü: üstündeki simge sıradaki ödülü gösterir";
            default:          return null;
        }
    }

    private string lastText;

    private void OnGUI()
    {
        string t = Text();
        if (t != null) lastText = t;
        if (alpha <= 0.01f || string.IsNullOrEmpty(lastText)) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            font = GameFonts.Heading, fontSize = 22, alignment = TextAnchor.MiddleCenter, richText = true
        };
        Vector2 size = style.CalcSize(new GUIContent(lastText));
        float w = size.x + 56f, h = 50f;
        Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.7f, w, h);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f * alpha);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(1f, 0.6f, 0.25f, 0.9f * alpha);
        GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), Texture2D.whiteTexture);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(r, lastText, style);
        GUI.color = old;
    }
}
