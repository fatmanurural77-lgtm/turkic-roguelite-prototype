using UnityEngine;

// GameFonts'un oluşturduğu görünmez objede yaşar. Elle bir yere eklemene gerek yok.
// Varsayılan GUI yazı tipini Alegreya yapar: "new GUIStyle(GUI.skin.label)" ile oluşturulan
// bütün yazılar (font'u ayrıca belirtilmemişse) otomatik olarak bunu kullanır.
public class GameFontApplier : MonoBehaviour
{
    private void OnGUI()
    {
        Font body = GameFonts.Body;
        if (body != null && GUI.skin.font != body) GUI.skin.font = body;
    }
}
