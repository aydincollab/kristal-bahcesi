using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Canvas'a eklenir. Yönerge ve uyarı yazılarını gösterir, butonları yönetir.
public class ArayuzYoneticisi : MonoBehaviour
{
    [SerializeField] private DokunYerlestir yerlestirici;
    [SerializeField] private OyunYoneticisi oyun;
    [SerializeField] private ARPlaneManager yuzeyYoneticisi;
    [SerializeField] private GameObject bilgiPaneli;
    [SerializeField] private TMP_Text bilgiYazisi;
    [SerializeField] private Button geriAlButonu;
    [SerializeField] private Button sifirlaButonu;
    [SerializeField] private CanvasGroup butonGrubu;
    [SerializeField] private RectTransform puanKutusu;
    [SerializeField] private TMP_Text puanYazisi;
    [SerializeField] private TMP_Text komboYazisi;

    // İzin penceresi açılırken uyarı bir an görünüp kaybolmasın diye beklenen süre.
    private const float IzinBeklemeSuresi = 2f;
    private float izinsizGecenSure;

    private float gorunenPuan;
    private int oncekiPuan;
    private float ziplama;

    void OnEnable()
    {
        geriAlButonu.onClick.AddListener(yerlestirici.GeriAl);
        sifirlaButonu.onClick.AddListener(yerlestirici.Sifirla);
        yerlestirici.Degisti += Yenile;
        Yenile();
    }

    void OnDisable()
    {
        geriAlButonu.onClick.RemoveListener(yerlestirici.GeriAl);
        sifirlaButonu.onClick.RemoveListener(yerlestirici.Sifirla);
        yerlestirici.Degisti -= Yenile;
    }

    void Update()
    {
        izinsizGecenSure = KameraIzniVar() ? 0f : izinsizGecenSure + Time.unscaledDeltaTime;

        string mesaj = MesajSec(izinsizGecenSure < IzinBeklemeSuresi, ARSession.state,
            ARSession.notTrackingReason, Ipucu());

        bilgiPaneli.SetActive(mesaj != null);
        if (mesaj != null && bilgiYazisi.text != mesaj) bilgiYazisi.text = mesaj;

        // Puan sayarak artar, kutu her toplamada zıplar.
        gorunenPuan = Mathf.MoveTowards(gorunenPuan, yerlestirici.Puan,
            Mathf.Max(60f, Mathf.Abs(yerlestirici.Puan - gorunenPuan) * 6f) * Time.deltaTime);
        puanYazisi.SetText("{0}", Mathf.RoundToInt(gorunenPuan));
        ziplama = Mathf.MoveTowards(ziplama, 0f, Time.deltaTime * 4f);
        puanKutusu.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(ziplama * Mathf.PI));
        komboYazisi.transform.localScale = Vector3.one * (1f + 0.35f * ziplama);
    }

    // Oyuncuya sıradaki adımı söyler. Öğrendikten sonra null döner ve panel gizlenir.
    private string Ipucu()
    {
        if (oyun.Durum == OyunYoneticisi.OyunDurumu.Bitti || oyun.Durum == OyunYoneticisi.OyunDurumu.GeriSayim) return null;
        if (yerlestirici.BahceDolu) return "Bahçe doldu! Önce parlayan kristalleri topla";
        if (yerlestirici.KristalSayisi == 0)
            return yuzeyYoneticisi.trackables.count > 0
                ? "Kristal ekmek için ışıklı zemine dokun"
                : "Telefonu yavaşça gezdir, ışıklı zemin belirince dokun";
        if (yerlestirici.ToplamayiOgrendi || oyun.Durum == OyunYoneticisi.OyunDurumu.Sureli) return null;
        return yerlestirici.HazirKristalVar
            ? "Kristal hazır! Dokunup topla, art arda toplarsan kombo olur"
            : "Kristal büyüyor, birkaç tane daha ek";
    }

    // Duruma uygun yazıyı seçer. null dönerse panel gizlenir.
    public static string MesajSec(bool izinVar, ARSessionState durum, NotTrackingReason neden,
        string ipucu)
    {
        if (!izinVar)
            return "Kamera izni verilmedi. Telefonun ayarlarından bu uygulamaya kamera izni verip uygulamayı yeniden açın.";

        switch (durum)
        {
            case ARSessionState.Unsupported:
                return "Bu cihaz artırılmış gerçekliği (ARCore) desteklemiyor.";
            case ARSessionState.NeedsInstall:
                return "Google Play Hizmetleri (AR) kurulu veya güncel değil. Play Store'dan kurup uygulamayı yeniden açın.";
            case ARSessionState.Installing:
                return "AR bileşeni kuruluyor, lütfen bekleyin.";
            case ARSessionState.None:
            case ARSessionState.CheckingAvailability:
            case ARSessionState.Ready:
                return "AR başlatılıyor...";
        }

        switch (neden)
        {
            case NotTrackingReason.InsufficientLight:
                return "Ortam çok karanlık. Daha aydınlık bir yerde deneyin.";
            case NotTrackingReason.ExcessiveMotion:
                return "Telefonu daha yavaş hareket ettirin.";
            case NotTrackingReason.InsufficientFeatures:
                return "Kamerayı desenli veya ayrıntılı bir yüzeye çevirin.";
            case NotTrackingReason.CameraUnavailable:
                return "Kamera kullanılamıyor. Kamerayı kullanan başka uygulama varsa kapatın.";
        }

        return ipucu;
    }

    private void Yenile()
    {
        bool kristalVar = yerlestirici.KristalSayisi > 0;
        geriAlButonu.interactable = kristalVar;
        sifirlaButonu.interactable = kristalVar || yerlestirici.Puan > 0;
        butonGrubu.alpha = sifirlaButonu.interactable ? 1f : 0.45f;

        if (yerlestirici.Puan > oncekiPuan) ziplama = 1f;
        oncekiPuan = yerlestirici.Puan;
        komboYazisi.gameObject.SetActive(yerlestirici.Kombo > 1);
        if (yerlestirici.Kombo > 1) komboYazisi.SetText("{0}x KOMBO", yerlestirici.Kombo);
    }

    private static bool KameraIzniVar()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return UnityEngine.Android.Permission.HasUserAuthorizedPermission(
            UnityEngine.Android.Permission.Camera);
#else
        return true;
#endif
    }
}
