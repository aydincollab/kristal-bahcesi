using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// En iyi 5 süreli mod puanını telefonda saklar.
public static class Rekorlar
{
    private const string Anahtar = "rekorlar";
    private const int Adet = 5;

    public static List<int> Liste()
    {
        return PlayerPrefs.GetString(Anahtar, "")
            .Split(',')
            .Select(p => int.TryParse(p, out int puan) ? puan : 0)
            .Where(p => p > 0)
            .ToList();
    }

    public static int EnIyi => Liste().DefaultIfEmpty(0).First();

    // Puanı ekler, listedeki sırasını döner (0 = birinci). Listeye giremezse -1 döner.
    public static int Ekle(int puan)
    {
        if (puan <= 0) return -1;

        List<int> liste = Liste();
        int sira = liste.FindIndex(p => puan > p);
        if (sira < 0) sira = liste.Count;
        if (sira >= Adet) return -1;

        liste.Insert(sira, puan);
        PlayerPrefs.SetString(Anahtar, string.Join(",", liste.Take(Adet)));
        PlayerPrefs.Save();
        return sira;
    }
}
