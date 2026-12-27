using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;         // Butona mı basıldı, anlamak için
using UnityEngine.InputSystem;          // Dokunmayı ve fareyi okumak için
using UnityEngine.XR.ARFoundation;      // AR bileşenleri
using UnityEngine.XR.ARSubsystems;      // Yüzey türleri

// XR Origin'e eklenir. Boş zemine dokununca kristal eker, hazır kristale dokununca toplar.
[RequireComponent(typeof(ARRaycastManager))]
public class DokunYerlestir : MonoBehaviour
{
    [SerializeField] private Kristal[] kristalPrefablari;
    [SerializeField] private EfektYoneticisi efektler;

    [SerializeField, Range(0f, 1f)] private float altinOlasiligi = 0.08f;

    private const int EnFazlaKristal = 20;
    private const int AltinCarpani = 5;
    private const int AltinGarantisi = 15; // Bu kadar ekimde altın çıkmadıysa sıradaki kesin altındır.
    private const int KristalPuani = 10;
    private const int EnBuyukKombo = 5;
    private const float KomboSuresi = 2.5f;

    private ARRaycastManager raycastManager;
    private Camera kamera;
    private int sonRenk = -1;
    private int altinsizEkim;
    private float sonToplama = float.NegativeInfinity;

    private static readonly List<ARRaycastHit> isabetler = new List<ARRaycastHit>();
    private static readonly List<RaycastResult> arayuzIsabetleri = new List<RaycastResult>();

    // Ekili kristaller, ekleniş sırasıyla. Son ekilen en sonda durur.
    private readonly List<Kristal> kristaller = new List<Kristal>();

    public int KristalSayisi => kristaller.Count;
    public bool BahceDolu => kristaller.Count >= EnFazlaKristal;
    public bool HazirKristalVar => kristaller.Exists(k => k.Hazir);
    public int Puan { get; private set; }
    public int Kombo { get; private set; }
    public bool ToplamayiOgrendi { get; private set; }

    // Oyun yöneticisi geri sayımda ve sonuç ekranında dokunmayı kapatır.
    public bool DokunmaAcik { get; set; } = true;
    public float BuyumeSuresi { get; set; } = 4f;
    // Altın kristal toplanınca kazanılan ek saniye (yalnızca süreli modda sıfırdan büyük).
    public int AltinEkSure { get; set; }
    public event Action AltinToplandi;

    // Kristal sayısı veya puan değişince haber verir.
    public event Action Degisti;

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        kamera = Camera.main;
    }

    void Update()
    {
        if (Kombo > 0 && Time.time - sonToplama > KomboSuresi)
        {
            Kombo = 0;
            Degisti?.Invoke();
        }

        if (!DokunmaAcik) return;

        // Pointer telefonda parmak, bilgisayarda faredir.
        Pointer isaretci = Pointer.current;
        if (isaretci == null || !isaretci.press.wasPressedThisFrame) return;

        Vector2 nokta = isaretci.position.ReadValue();
        if (ArayuzeDokunuldu(nokta)) return;

        // Önce bir kristale mi dokunuldu, ona bak.
        if (Physics.Raycast(kamera.ScreenPointToRay(nokta), out RaycastHit isabet)
            && isabet.collider.TryGetComponent(out Kristal kristal))
        {
            if (kristal.Hazir) Topla(kristal);
            else kristal.Salla();
            return;
        }

        // Değilse algılanan zemine kristal ek.
        if (!BahceDolu && raycastManager.Raycast(nokta, isabetler, TrackableType.PlaneWithinPolygon))
            Ek(isabetler[0].pose);
    }

    private void Ek(Pose poz)
    {
        // Aynı renk üst üste gelmesin.
        int renk = UnityEngine.Random.Range(0, Palet.Kristaller.Length - 1);
        if (renk >= sonRenk && sonRenk >= 0) renk++;
        sonRenk = renk;

        bool altin = altinsizEkim >= AltinGarantisi || UnityEngine.Random.value < altinOlasiligi;
        altinsizEkim = altin ? 0 : altinsizEkim + 1;

        Kristal prefab = kristalPrefablari[UnityEngine.Random.Range(0, kristalPrefablari.Length)];
        Quaternion yon = poz.rotation * Quaternion.Euler(0, UnityEngine.Random.Range(0f, 360f), 0);
        Kristal kristal = Instantiate(prefab, poz.position, yon);
        kristal.transform.localScale = Vector3.one * (altin ? 1.35f : UnityEngine.Random.Range(0.9f, 1.2f));
        kristal.Baslat(altin ? Palet.Altin : Palet.Kristaller[renk], altin, BuyumeSuresi);
        kristal.HazirOldu += k => efektler.Hazir(k.Merkez, k.Renk);
        kristal.Soldu += Soldur;
        kristaller.Add(kristal);

        efektler.Ek(poz.position, kristal.Renk);
        Bildir();
    }

    private void Topla(Kristal kristal)
    {
        // Kısa sürede art arda toplanırsa kombo büyür.
        Kombo = Mathf.Min(Kombo + 1, EnBuyukKombo);
        sonToplama = Time.time;
        ToplamayiOgrendi = true;

        int kazanilan = KristalPuani * Kombo * (kristal.Altin ? AltinCarpani : 1);
        Puan += kazanilan;
        string metin = "+" + kazanilan;
        if (kristal.Altin && AltinEkSure > 0) metin += "\n+" + AltinEkSure + " sn";
        kristaller.Remove(kristal);
        efektler.Topla(kristal.transform.position, kristal.Merkez, kristal.Renk, metin, Kombo, kristal.Altin);
        kristal.Topla();
        if (kristal.Altin) AltinToplandi?.Invoke();
        Bildir();
    }

    // Zamanında toplanmayan altın kristal kaybolur.
    private void Soldur(Kristal kristal)
    {
        kristaller.Remove(kristal);
        efektler.Sil(kristal.Merkez, kristal.Renk);
        kristal.GeriCek();
        Bildir();
    }

    // "Geri al" butonu: en son ekilen kristali siler.
    public void GeriAl()
    {
        if (kristaller.Count == 0) return;

        Kristal son = kristaller[kristaller.Count - 1];
        kristaller.RemoveAt(kristaller.Count - 1);
        efektler.Sil(son.Merkez, son.Renk);
        son.GeriCek();
        Bildir();
    }

    // "Sıfırla" butonu: bütün kristalleri siler, puanı sıfırlar.
    public void Sifirla()
    {
        BahceyiTemizle();
        Puan = 0;
        Kombo = 0;
        Bildir();
    }

    // Kristalleri siler, puana dokunmaz.
    public void BahceyiTemizle()
    {
        foreach (Kristal kristal in kristaller)
        {
            efektler.Sil(kristal.Merkez, kristal.Renk);
            kristal.GeriCek();
        }
        kristaller.Clear();
        Bildir();
    }

    private void Bildir()
    {
        efektler.YuzeyiSakinlestir(kristaller.Count > 0);
        Degisti?.Invoke();
    }

    // Verilen ekran noktasında buton gibi bir arayüz öğesi var mı?
    private static bool ArayuzeDokunuldu(Vector2 ekranNoktasi)
    {
        if (EventSystem.current == null) return false;

        var veri = new PointerEventData(EventSystem.current) { position = ekranNoktasi };
        EventSystem.current.RaycastAll(veri, arayuzIsabetleri);
        return arayuzIsabetleri.Count > 0;
    }
}
