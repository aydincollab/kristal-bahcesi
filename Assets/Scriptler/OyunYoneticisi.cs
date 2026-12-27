using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

// Süreli modu yönetir: geri sayım, 60 saniyelik tur, sonuç ekranı ve rekorlar.
public class OyunYoneticisi : MonoBehaviour
{
    public enum OyunDurumu { Serbest, GeriSayim, Sureli, Bitti }

    [SerializeField] private DokunYerlestir yerlestirici;
    [SerializeField] private EfektYoneticisi efektler;
    [SerializeField] private ARPlaneManager yuzeyYoneticisi;

    [Header("Oyun içi")]
    [SerializeField] private GameObject serbestCubuk;
    [SerializeField] private Button sureliButonu;
    [SerializeField] private CanvasGroup sureliGorunum;
    [SerializeField] private Button bitirButonu;
    [SerializeField] private GameObject sureKutusu;
    [SerializeField] private TMP_Text sureYazisi;
    [SerializeField] private GameObject rekorKutusu;
    [SerializeField] private TMP_Text rekorYazisi;
    [SerializeField] private TMP_Text sayimYazisi;

    [Header("Sonuç ekranı")]
    [SerializeField] private GameObject sonucEkrani;
    [SerializeField] private RectTransform sonucPaneli;
    [SerializeField] private TMP_Text sonucBasligi;
    [SerializeField] private TMP_Text sonucPuani;
    [SerializeField] private TMP_Text rekorListesi;
    [SerializeField] private Button tekrarButonu;
    [SerializeField] private Button kapatButonu;

    [Header("Ayarlar")]
    [SerializeField] private float turSuresi = 60f;
    [SerializeField] private float sureliBuyume = 2.5f;
    [SerializeField] private float serbestBuyume = 4f;
    [SerializeField] private int altinEkSure = 3;

    private float kalan;
    private int sonSaniye;

    public OyunDurumu Durum { get; private set; } = OyunDurumu.Serbest;

    void OnEnable()
    {
        sureliButonu.onClick.AddListener(Basla);
        tekrarButonu.onClick.AddListener(Basla);
        bitirButonu.onClick.AddListener(SerbesteDon);
        kapatButonu.onClick.AddListener(SerbesteDon);
        yerlestirici.AltinToplandi += SureEkle;
        SerbesteGec();
    }

    void OnDisable()
    {
        sureliButonu.onClick.RemoveListener(Basla);
        tekrarButonu.onClick.RemoveListener(Basla);
        bitirButonu.onClick.RemoveListener(SerbesteDon);
        kapatButonu.onClick.RemoveListener(SerbesteDon);
        yerlestirici.AltinToplandi -= SureEkle;
    }

    void Update()
    {
        // Zemin bulunmadan süreli mod başlatılamaz.
        sureliButonu.interactable = yuzeyYoneticisi.trackables.count > 0;
        sureliGorunum.alpha = sureliButonu.interactable ? 1f : 0.45f;

        // Telefon konumunu kaybederse süre durur, oyuncu haksız yere vakit kaybetmez.
        if (Durum != OyunDurumu.Sureli || ARSession.state != ARSessionState.SessionTracking) return;

        kalan -= Time.deltaTime;
        int saniye = Mathf.Max(0, Mathf.CeilToInt(kalan));
        if (saniye != sonSaniye)
        {
            if (saniye <= 5 && saniye > 0 && saniye < sonSaniye) efektler.Say(false);
            sonSaniye = saniye;
            SureyiYaz();
        }

        // Son 10 saniyede sayaç nabız gibi atar.
        float vurus = kalan <= 10f ? 0.12f * Mathf.Abs(Mathf.Sin(kalan * Mathf.PI)) : 0f;
        sureKutusu.transform.localScale = Vector3.one * (1f + vurus);

        if (kalan <= 0f) Bitir();
    }

    private void Basla()
    {
        StopAllCoroutines();
        StartCoroutine(GeriSay());
    }

    private IEnumerator GeriSay()
    {
        Durum = OyunDurumu.GeriSayim;
        yerlestirici.DokunmaAcik = false;
        yerlestirici.Sifirla();
        yerlestirici.BuyumeSuresi = sureliBuyume;
        yerlestirici.AltinEkSure = altinEkSure;
        kalan = turSuresi;
        sonSaniye = Mathf.CeilToInt(kalan);

        sonucEkrani.SetActive(false);
        serbestCubuk.SetActive(false);
        bitirButonu.gameObject.SetActive(true);
        sureKutusu.SetActive(true);
        sureKutusu.transform.localScale = Vector3.one;
        SureyiYaz();

        sayimYazisi.gameObject.SetActive(true);
        for (int i = 3; i > 0; i--)
        {
            efektler.Say(false);
            yield return Buyut(sayimYazisi, i.ToString(), 0.8f);
        }

        Durum = OyunDurumu.Sureli;
        yerlestirici.DokunmaAcik = true;
        efektler.Say(true);
        yield return Buyut(sayimYazisi, "BAŞLA!", 0.6f);
        sayimYazisi.gameObject.SetActive(false);
    }

    private void Bitir()
    {
        Durum = OyunDurumu.Bitti;
        yerlestirici.DokunmaAcik = false;
        yerlestirici.BahceyiTemizle();
        sureKutusu.transform.localScale = Vector3.one;
        bitirButonu.gameObject.SetActive(false);

        int puan = yerlestirici.Puan;
        int sira = Rekorlar.Ekle(puan);
        efektler.Bitir(sira == 0);

        sonucBasligi.text = sira == 0 ? "YENİ REKOR!" : "SÜRE DOLDU!";
        sonucBasligi.color = sira == 0 ? Palet.Vurgu : Palet.Yazi;
        sonucPuani.SetText("{0}", puan);
        rekorListesi.text = ListeyiYaz(sira);
        RekoruYaz();

        sonucEkrani.SetActive(true);
        StartCoroutine(PaneliAc());
    }

    private void SerbesteDon()
    {
        StopAllCoroutines();
        yerlestirici.Sifirla();
        SerbesteGec();
    }

    private void SerbesteGec()
    {
        Durum = OyunDurumu.Serbest;
        yerlestirici.DokunmaAcik = true;
        yerlestirici.BuyumeSuresi = serbestBuyume;
        yerlestirici.AltinEkSure = 0;
        sonucEkrani.SetActive(false);
        sureKutusu.SetActive(false);
        bitirButonu.gameObject.SetActive(false);
        sayimYazisi.gameObject.SetActive(false);
        serbestCubuk.SetActive(true);
        RekoruYaz();
    }

    private void SureEkle()
    {
        // Süre hiçbir zaman başlangıçtakini aşmaz, tur sonsuza uzamaz.
        if (Durum == OyunDurumu.Sureli) kalan = Mathf.Min(kalan + altinEkSure, turSuresi);
    }

    private void SureyiYaz()
    {
        sureYazisi.SetText("{0}", sonSaniye);
        sureYazisi.color = sonSaniye <= 10 ? Palet.Vurgu : Palet.Yazi;
    }

    private void RekoruYaz()
    {
        int enIyi = Rekorlar.EnIyi;
        rekorKutusu.SetActive(enIyi > 0);
        rekorYazisi.SetText("{0}", enIyi);
    }

    private static string ListeyiYaz(int yeniSira)
    {
        List<int> liste = Rekorlar.Liste();
        if (liste.Count == 0) return "Henüz rekor yok";

        string vurgu = ColorUtility.ToHtmlStringRGB(Palet.Vurgu);
        var metin = new StringBuilder();
        for (int i = 0; i < liste.Count; i++)
        {
            string satir = (i + 1) + ".<pos=30%>" + liste[i];
            metin.AppendLine(i == yeniSira ? "<color=#" + vurgu + ">" + satir + "</color>" : satir);
        }
        return metin.ToString();
    }

    private static IEnumerator Buyut(TMP_Text yazi, string metin, float sure)
    {
        yazi.text = metin;
        for (float t = 0; t < 1f; t += Time.deltaTime / sure)
        {
            yazi.transform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, Mathf.Min(1f, t * 4f));
            yazi.alpha = 1f - Mathf.InverseLerp(0.7f, 1f, t);
            yield return null;
        }
    }

    private IEnumerator PaneliAc()
    {
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.3f)
        {
            float u = t - 1f;
            sonucPaneli.localScale = Vector3.one * (1f + 2.7f * u * u * u + 1.7f * u * u);
            yield return null;
        }
        sonucPaneli.localScale = Vector3.one;
    }
}
