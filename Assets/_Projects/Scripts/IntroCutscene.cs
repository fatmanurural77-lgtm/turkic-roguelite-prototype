using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Oyunun açılış sineması: Kutlu hastalanır, Ayaru onu kurtarmak için Tamu'ya iner ve
// uyanmaz, Tolun onu kurtarmaya gider. Ana menüde "Başla"ya ilk kez basınca oynar.
//
// Kurulum gerekmez: MainMenu kendisi oluşturur (IntroCutscene.Begin). Resimler:
//   Assets/_Projects/Resources/Intro/intro_1 ... intro_6   (png/jpg, 16:9)
// Bir resim yoksa o sahne koyu bir fonla oynar (resimler gelmeden test edilebilsin diye).
//
// İlk seferde geçilemez. Bir kez sonuna kadar izlendiyse sonraki seferlerde
// [F] basılı tutulunca geçilir.
public class IntroCutscene : MonoBehaviour
{
    public const string SeenId = "intro_cinematic";
    public static bool IsPlaying { get; private set; }

    // Bir "çekim": bir resim + üstünde akan satırlar + kameranın yavaş hareketi
    private struct Shot
    {
        public string image;
        public Line[] lines;
        public float zoomFrom, zoomTo;          // 1 = tam kadraj, 1.15 = %15 yakın
        public Vector2 panFrom, panTo;          // Kadraj merkezinin kayması (-1..1, resmin boş payı içinde)
        public string sfx;                      // Çekim başında çalan ses (boş = yok)
    }

    private struct Line
    {
        public string speaker;   // null = anlatıcı (italik, isimsiz)
        public string text;
        public Line(string speaker, string text) { this.speaker = speaker; this.text = text; }
    }

    private static Line N(string text) => new Line(null, text);
    private static Line S(string speaker, string text) => new Line(speaker, text);

    private static readonly Shot[] Shots =
    {
        new Shot { image = "intro_1", zoomFrom = 1.00f, zoomTo = 1.12f, panFrom = new Vector2(-0.6f, 0f),  panTo = new Vector2(0.2f, 0f),
                   lines = new[] { N("Kış. Altay'ın eteklerinde küçük bir oba."), N("O gece obada bir çocuk yatağa düştü.") } },
        new Shot { image = "intro_2", zoomFrom = 1.15f, zoomTo = 1.03f, panFrom = new Vector2(0.3f, 0.2f), panTo = new Vector2(0f, 0f),
                   lines = new[] { S("Akbaş Kam", "Bu sıradan bir ig değil."), S("Akbaş Kam", "Kut'u gitmiş... Körmösler almış, aşağı götürmüşler.") } },
        new Shot { image = "intro_3", zoomFrom = 1.02f, zoomTo = 1.14f, panFrom = new Vector2(0f, 0.3f),   panTo = new Vector2(0f, -0.1f),
                   lines = new[] { S("Ayarıg", "Ben getiririm.") } },
        new Shot { image = "intro_4", zoomFrom = 1.18f, zoomTo = 1.00f, panFrom = new Vector2(0f, -0.6f),  panTo = new Vector2(0f, 0.5f), sfx = "player_death",
                   lines = new[] { N("Tüngür üç gün, üç gece çaldı."), N("Ayarıg Tamu'ya indi.") } },
        new Shot { image = "intro_5", zoomFrom = 1.00f, zoomTo = 1.10f, panFrom = new Vector2(-0.3f, 0f),  panTo = new Vector2(0.3f, 0f),
                   lines = new[] { N("Dördüncü sabah Kutlu gözlerini açtı."), N("Ayarıg açmadı.") } },
        new Shot { image = "intro_6", zoomFrom = 1.12f, zoomTo = 1.22f, panFrom = new Vector2(0f, 0f),     panTo = new Vector2(0.1f, -0.2f),
                   lines = new[] { S("Tolun", "Ben onu kurtarmaya gideceğim.") } },
    };

    // Zamanlama (saniye)
    private const float CharsPerSecond = 20f;   // Daktilo hızı (yavaş: herkes okuyabilsin)
    private const float LineHold = 4f;          // Satır tamamlandıktan sonra ekranda kalma
    private const float LineGap = 0.6f;         // Satırlar arası boşluk
    private const float ShotLead = 1.2f;        // Resim belirdikten sonra ilk satıra kadar
    private const float ShotTail = 1.0f;        // Son satırdan sonra resmin kalma süresi
    private const float Crossfade = 1.4f;       // İki resim arası geçiş
    private const float FadeIn = 2.0f;          // Siyahtan açılış
    private const float TitleTime = 4.5f;       // Sondaki TAMU yazısı
    private const float SkipHold = 1.0f;        // Geçmek için F'yi bu kadar basılı tut

    private Texture2D[] textures;
    private Texture2D glowTex;
    private float[] shotStart, shotLength;
    private float totalShots;   // Bütün çekimlerin bitiş zamanı
    private float t;            // Sinemanın başından beri geçen süre
    private float skipTimer;
    private int lastVoiceKey = -1;   // Hangi replik için ses çaldık (çekim*100 + satır)
    private bool canSkip;
    private bool finished;
    private Action onDone;

    // Kor parçacıkları
    private Vector2[] emberPos;
    private float[] emberSpeed, emberPhase;

    // --- Dışarıdan çağrılan tek fonksiyon ---
    public static void Begin(Action onDone)
    {
        GameObject go = new GameObject("IntroCutscene");
        IntroCutscene c = go.AddComponent<IntroCutscene>();
        c.onDone = onDone;
        c.canSkip = SaveSystem.HasSeen(SeenId) || Application.isEditor;   // Editörde test ederken hep geçilebilir
        IsPlaying = true;
    }

    public static bool ShouldPlay => !SaveSystem.HasSeen(SeenId);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { IsPlaying = false; }

    private void Start()
    {
        textures = new Texture2D[Shots.Length];
        shotStart = new float[Shots.Length];
        shotLength = new float[Shots.Length];

        float cursor = 0f;
        for (int i = 0; i < Shots.Length; i++)
        {
            textures[i] = Resources.Load<Texture2D>("Intro/" + Shots[i].image);
            if (textures[i] == null) Debug.LogWarning($"IntroCutscene: Resources/Intro/{Shots[i].image} bulunamadı, düz fonla oynuyor.");

            float len = ShotLead;
            foreach (Line l in Shots[i].lines) len += l.text.Length / CharsPerSecond + LineHold + LineGap;
            len += ShotTail;
            shotStart[i] = cursor;
            shotLength[i] = len;
            cursor += len;
        }
        totalShots = cursor;

        glowTex = MakeGlow(64);

        const int n = 50;
        emberPos = new Vector2[n]; emberSpeed = new float[n]; emberPhase = new float[n];
        for (int i = 0; i < n; i++)
        {
            emberPos[i] = new Vector2(UnityEngine.Random.value, UnityEngine.Random.value);
            emberSpeed[i] = UnityEngine.Random.Range(0.02f, 0.07f);
            emberPhase[i] = UnityEngine.Random.Range(0f, 10f);
        }
    }

    private static Texture2D MakeGlow(int size)
    {
        Texture2D tx = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Vector2 c = new Vector2(size - 1, size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), c) / (size * 0.5f));
                tx.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tx.Apply();
        return tx;
    }

    private void OnDestroy()
    {
        IsPlaying = false;
        if (glowTex != null) Destroy(glowTex);
    }

    private void Update()
    {
        if (finished) return;
        float dt = Time.unscaledDeltaTime;
        t += dt;

        for (int i = 0; i < emberPos.Length; i++)
        {
            emberPos[i].y -= emberSpeed[i] * dt;
            emberPos[i].x += Mathf.Sin(t + emberPhase[i]) * 0.008f * dt;
            if (emberPos[i].y < -0.05f) emberPos[i] = new Vector2(UnityEngine.Random.value, 1.05f);
        }

        // Çekim başı sesleri: bu karede bir çekim yeni başladıysa çal
        for (int i = 0; i < Shots.Length; i++)
            if (!string.IsNullOrEmpty(Shots[i].sfx) && t - dt < shotStart[i] && t >= shotStart[i])
                GameAudio.Play(Shots[i].sfx, 0.7f);
        if (t - dt < totalShots && t >= totalShots) GameAudio.Play("player_death", 0.8f, 0.85f);   // Başlık vuruşu

        // Konuşan biri yeni bir repliğe başladıysa onun kısa sesini çal
        int shot = CurrentShot();
        if (shot >= 0 && t < totalShots)
        {
            int line = CurrentLine(shot);
            int key = shot * 100 + line;
            if (line >= 0 && key != lastVoiceKey)
            {
                lastVoiceKey = key;
                NarrativeDirector.PlayVoice(Shots[shot].lines[line].speaker);
            }
        }

        // Geçme: sadece daha önce sonuna kadar izlendiyse
        Keyboard kb = Keyboard.current;
        if (canSkip && kb != null && kb.fKey.isPressed) skipTimer += dt;
        else skipTimer = Mathf.Max(0f, skipTimer - dt * 2f);
        if (skipTimer >= SkipHold) { Finish(); return; }

        if (t >= totalShots + TitleTime) Finish();
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;
        SaveSystem.MarkSeen(SeenId);
        IsPlaying = false;
        Action cb = onDone;
        Destroy(gameObject);
        cb?.Invoke();
    }

    // ------------------------------------------------------------------ çizim
    private void OnGUI()
    {
        if (finished || textures == null) return;
        GUI.depth = -200;   // Her şeyin önünde
        float sw = Screen.width, sh = Screen.height;
        Color old = GUI.color;

        // Zemin: tam siyah
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture);

        // Hangi çekimdeyiz? Geçiş sırasında bir önceki de çizilir.
        int cur = CurrentShot();
        if (cur >= 0)
        {
            float local = t - shotStart[cur];
            // Önceki çekim altta, yenisi üstte saydamlıktan belirir
            if (cur > 0 && local < Crossfade) DrawShot(cur - 1, 1f, sw, sh);
            float a = cur == 0 ? Mathf.Clamp01(t / FadeIn) : Mathf.Clamp01(local / Crossfade);
            // Son çekim, başlığa geçerken kararır
            if (cur == Shots.Length - 1) a *= 1f - Mathf.Clamp01((t - totalShots) / 1.2f);
            DrawShot(cur, a, sw, sh);
        }

        DrawEmbers(sw, sh);
        DrawVignette(sw, sh);

        // Sinema şeritleri (üst/alt siyah bant): yazı alttaki bandın içinde durur
        float bar = Mathf.Max(sh * 0.12f, 100f);   // Alt yazı bu bandın içine sığar
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, sw, bar), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0, sh - bar, sw, bar), Texture2D.whiteTexture);
        GUI.color = old;

        if (cur >= 0 && t < totalShots) DrawSubtitle(cur, sw, sh, bar);
        if (t >= totalShots) DrawTitle(sw, sh);

        if (canSkip)
        {
            GUIStyle hint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.LowerRight };
            hint.normal.textColor = new Color(0.6f, 0.55f, 0.5f, 0.7f);
            string s = skipTimer > 0f ? $"[F] geçiliyor... {Mathf.RoundToInt(skipTimer / SkipHold * 100)}%" : "[F] basılı tut: geç";
            GUI.Label(new Rect(0, 0, sw - 20, sh - 12), s, hint);
        }
        GUI.color = old;
    }

    private int CurrentShot()
    {
        for (int i = Shots.Length - 1; i >= 0; i--)
            if (t >= shotStart[i]) return i;
        return -1;
    }

    // "Ken Burns" efekti: resmin bir bölümünü kırpıp çiz, kırpma alanı zamanla büyür/küçülür/kayar.
    // C++/SFML'de sf::Sprite'ın setTextureRect'ini her karede değiştirmek gibi.
    private void DrawShot(int i, float alpha, float sw, float sh)
    {
        if (alpha <= 0f) return;
        Shot s = Shots[i];
        float p = Mathf.Clamp01((t - shotStart[i]) / (shotLength[i] + Crossfade));
        p = p * p * (3f - 2f * p);   // smoothstep: başta ve sonda yumuşak
        float zoom = Mathf.Lerp(s.zoomFrom, s.zoomTo, p);
        Vector2 pan = Vector2.Lerp(s.panFrom, s.panTo, p);

        Color old = GUI.color;
        Texture2D tex = textures[i];
        if (tex == null)
        {
            // Resim yoksa: sıcak, koyu bir gradyan + çekim adı (test için)
            GUI.color = new Color(0.18f, 0.07f, 0.04f, alpha);
            GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.5f, 0.2f, 0.25f * alpha);
            GUI.DrawTexture(new Rect(sw * 0.2f, sh * 0.1f, sw * 0.6f, sh * 0.9f), glowTex);
            GUIStyle lbl = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft };
            lbl.normal.textColor = new Color(1f, 1f, 1f, 0.3f * alpha);
            GUI.color = old;
            GUI.Label(new Rect(20, sh * 0.12f, 400, 30), $"(resim yok: {s.image})", lbl);
            return;
        }

        // Ekranı tamamen dolduracak şekilde kırp ("cover"): resim ekrandan genişse yanlar kesilir
        float texAspect = tex.width / (float)tex.height;
        float scrAspect = sw / sh;
        float uvW = 1f, uvH = 1f;
        if (texAspect > scrAspect) uvW = scrAspect / texAspect; else uvH = texAspect / scrAspect;
        uvW /= zoom; uvH /= zoom;

        // Kaydırma: kırpılan alanın dışındaki boş pay içinde hareket et
        float cx = 0.5f + pan.x * (1f - uvW) * 0.5f;
        float cy = 0.5f + pan.y * (1f - uvH) * 0.5f;
        Rect uv = new Rect(cx - uvW * 0.5f, cy - uvH * 0.5f, uvW, uvH);

        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.DrawTextureWithTexCoords(new Rect(0, 0, sw, sh), tex, uv);
        GUI.color = old;
    }

    // Bu çekimde şu an hangi satır yazılıyor? (boşluktaysa ya da henüz başlamadıysa -1)
    private int CurrentLine(int cur)
    {
        float local = t - shotStart[cur] - ShotLead;
        if (local < 0f) return -1;
        Line[] lines = Shots[cur].lines;
        for (int k = 0; k < lines.Length; k++)
        {
            float span = lines[k].text.Length / CharsPerSecond + LineHold;
            if (local < span) return k;
            local -= span + LineGap;
            if (local < 0f) return -1;
        }
        return -1;
    }

    private void DrawSubtitle(int cur, float sw, float sh, float bar)
    {
        // Bu çekimin içinde hangi satırdayız, kaç harf görünüyor, ne kadar saydam?
        float local = t - shotStart[cur] - ShotLead;
        if (local < 0f) return;
        Line[] lines = Shots[cur].lines;
        for (int k = 0; k < lines.Length; k++)
        {
            float typeTime = lines[k].text.Length / CharsPerSecond;
            float span = typeTime + LineHold;
            if (local < span)
            {
                int count = Mathf.Min(lines[k].text.Length, Mathf.FloorToInt(local * CharsPerSecond));
                float fade = Mathf.Clamp01((span - local) / 0.4f);   // Satır sonunda hafifçe söner
                DrawLine(lines[k], lines[k].text.Substring(0, count), fade, sw, sh, bar);
                return;
            }
            local -= span + LineGap;
            if (local < 0f) return;   // Satırlar arası boşluk
        }
    }

    private void DrawLine(Line line, string shown, float alpha, float sw, float sh, float bar)
    {
        // Yazının tamamı alttaki siyah bandın İÇİNDE: arkası hep düz siyah, resim ne renk olursa olsun okunur
        Rect band = new Rect(sw * 0.08f, sh - bar, sw * 0.84f, bar);

        if (line.speaker == null)
        {
            GUIStyle narr = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            ShadowLabel(band, shown, narr, new Color(0.92f, 0.86f, 0.75f, alpha));
        }
        else
        {
            GUIStyle name = new GUIStyle(GUI.skin.label) { font = GameFonts.Heading, fontSize = 17, alignment = TextAnchor.UpperCenter };
            GUIStyle say = new GUIStyle(GUI.skin.label) { fontSize = 27, alignment = TextAnchor.UpperCenter, wordWrap = true };
            float top = band.y + bar * 0.12f;
            ShadowLabel(new Rect(band.x, top, band.width, 24), line.speaker.ToUpperInvariant(), name, new Color(1f, 0.8f, 0.45f, alpha));
            ShadowLabel(new Rect(band.x, top + 24, band.width, bar - (top - band.y) - 24), "\u201C" + shown + "\u201D", say, new Color(1f, 0.97f, 0.9f, alpha));
        }
    }

    // Yazının 2 piksel altına koyu bir kopyasını basar: açık renk yazı hiçbir zeminde kaybolmasın
    private static void ShadowLabel(Rect r, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.9f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
    }

    private void DrawTitle(float sw, float sh)
    {
        float k = t - totalShots;
        float a = Mathf.Clamp01((k - 0.6f) / 1.2f) * (1f - Mathf.Clamp01((k - (TitleTime - 1.2f)) / 1.2f));
        if (a <= 0f) return;
        Color old = GUI.color;
        GUI.color = new Color(1f, 0.4f, 0.1f, 0.25f * a);
        GUI.DrawTexture(new Rect(sw * 0.5f - 380, sh * 0.5f - 170, 760, 340), glowTex);
        GUI.color = old;

        GUIStyle title = new GUIStyle(GUI.skin.label) { font = GameFonts.Title, fontSize = 130, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = new Color(0.95f, 0.5f, 0.18f, a);
        GUI.Label(new Rect(0, sh * 0.5f - 90, sw, 160), "TAMU", title);
    }

    private void DrawEmbers(float sw, float sh)
    {
        Color old = GUI.color;
        for (int i = 0; i < emberPos.Length; i++)
        {
            float f = 0.5f + 0.5f * Mathf.Sin(t * 5f + emberPhase[i]);
            GUI.color = new Color(1f, 0.5f + 0.3f * f, 0.15f, 0.25f + 0.45f * f);
            float s = 2f + 2f * f;
            GUI.DrawTexture(new Rect(emberPos[i].x * sw, emberPos[i].y * sh, s, s), Texture2D.whiteTexture);
        }
        GUI.color = old;
    }

    private void DrawVignette(float sw, float sh)
    {
        Color old = GUI.color;
        float vw = sw * 0.2f;
        for (int i = 0; i < 8; i++)
        {
            float k = 1f - i / 8f;
            GUI.color = new Color(0f, 0f, 0f, 0.08f);
            GUI.DrawTexture(new Rect(0, 0, vw * k, sh), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(sw - vw * k, 0, vw * k, sh), Texture2D.whiteTexture);
        }
        GUI.color = old;
    }
}
