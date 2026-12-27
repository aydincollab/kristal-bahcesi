using UnityEngine;

// Oyundaki bütün renkler buradan gelir.
public static class Palet
{
    public static readonly Color Gece = Hex("#12142B");       // panel ve butonlar
    public static readonly Color Zemin = Hex("#38D6F5");      // algılanan yüzey
    public static readonly Color Yazi = Hex("#F2F6FF");
    public static readonly Color Vurgu = Hex("#FFD257");      // puan ve kombo

    public static readonly Color Altin = Hex("#FFC21A");     // nadir kristal

    // Kristal renkleri: turkuaz, mor, pembe, mercan, yeşil
    public static readonly Color[] Kristaller =
    {
        Hex("#1FD6E8"), Hex("#8A5BFF"), Hex("#FF4FA3"), Hex("#FF6B3D"), Hex("#3BE08A")
    };

    private static Color Hex(string kod)
    {
        ColorUtility.TryParseHtmlString(kod, out Color renk);
        return renk;
    }
}
