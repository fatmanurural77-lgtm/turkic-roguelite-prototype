using UnityEditor;
using UnityEngine;

public static class NpcYenile
{
    [MenuItem("Tamu/Model Kur/Bütün NPC'leri Yenile")]
    public static void Hepsi()
    {
        CharacterModelSetup.AkbasKam();
        CharacterModelSetup.BolatUsta();
        CharacterModelSetup.Ulukay();
        CharacterModelSetup.Kutlu();
        KoyluSetup.Yasli();
        KoyluSetup.Kadin();
        KoyluSetup.Nine();
        KoyluSetup.Bars();
        KoyluSetup.Ezgi();
        Debug.Log("Bütün NPC'ler yeni modelleriyle kuruldu.");
    }
}
