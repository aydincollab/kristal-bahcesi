using System.Collections;
using TMPro;
using UnityEngine;

// Parçacıklar, uçan puan yazıları ve sesler. Hepsi tekrar kullanılır, dokunuş başına yeni nesne üretilmez.
public class EfektYoneticisi : MonoBehaviour
{
    [SerializeField] private ParticleSystem kivilcim;
    [SerializeField] private ParticleSystem kirik;
    [SerializeField] private ParticleSystem halka;
    [SerializeField] private TextMeshPro[] ucanYazilar;
    [SerializeField] private AudioSource ses;
    [SerializeField] private AudioClip ekmeSesi;
    [SerializeField] private AudioClip hazirSesi;
    [SerializeField] private AudioClip toplamaSesi;
    [SerializeField] private AudioClip altinSesi;
    [SerializeField] private AudioClip sayimSesi;
    [SerializeField] private AudioClip bitisSesi;

    private static readonly int YuzeyGucuId = Shader.PropertyToID("_YuzeyGucu");
    // Kombo büyüdükçe tizleşen beş ses (pentatonik dizi).
    private static readonly float[] KomboPerdeleri = { 1f, 1.125f, 1.25f, 1.5f, 1.6875f };

    private Camera kamera;
    private int siradakiYazi;
    private float yuzeyGucu = 1f;
    private float hedefYuzeyGucu = 1f;

    void Awake()
    {
        kamera = Camera.main;
        foreach (TextMeshPro yazi in ucanYazilar) yazi.gameObject.SetActive(false);
        Shader.SetGlobalFloat(YuzeyGucuId, 1f);
    }

    void Update()
    {
        yuzeyGucu = Mathf.MoveTowards(yuzeyGucu, hedefYuzeyGucu, Time.deltaTime);
        Shader.SetGlobalFloat(YuzeyGucuId, yuzeyGucu);
    }

    // Kristal varken zemin deseni geri planda kalır.
    public void YuzeyiSakinlestir(bool sakin) => hedefYuzeyGucu = sakin ? 0.45f : 1f;

    public void Ek(Vector3 yer, Color renk)
    {
        Halka(yer, renk, 0.22f);
        Sac(kivilcim, yer + Vector3.up * 0.01f, renk * 1.5f, 10);
        Cal(ekmeSesi, Random.Range(0.94f, 1.06f), 0.7f);
    }

    public void Hazir(Vector3 merkez, Color renk)
    {
        Sac(kivilcim, merkez, renk * 1.8f, 8);
        Cal(hazirSesi, Random.Range(0.96f, 1.04f), 0.35f);
    }

    public void Topla(Vector3 yer, Vector3 merkez, Color renk, string yaziMetni, int kombo, bool altin)
    {
        Halka(yer, renk, (altin ? 0.5f : 0.32f) + 0.05f * kombo);
        Sac(kivilcim, merkez, renk * 2f, (altin ? 45 : 18) + kombo * 4);
        Sac(kirik, merkez, Color.Lerp(renk, Color.white, 0.15f), altin ? 26 : 14);
        Cal(toplamaSesi, KomboPerdeleri[Mathf.Clamp(kombo - 1, 0, KomboPerdeleri.Length - 1)], 0.8f);
        if (altin) ses.PlayOneShot(altinSesi, 0.8f);

        TextMeshPro yazi = ucanYazilar[siradakiYazi];
        siradakiYazi = (siradakiYazi + 1) % ucanYazilar.Length;
        StartCoroutine(Ucur(yazi, merkez + Vector3.up * 0.06f, yaziMetni, altin ? kombo + 2 : kombo));
    }

    // Geri sayım ve son saniyeler. Başlangıçta daha tiz çalar.
    public void Say(bool basla) => Cal(sayimSesi, basla ? 1.5f : 1f, 0.6f);

    // Süre bitince kameranın önünde konfeti patlar, rekor kırılırsa daha büyük.
    public void Bitir(bool rekor)
    {
        Cal(bitisSesi, 1f, 0.8f);
        Transform k = kamera.transform;
        Vector3 merkez = k.position + k.forward * 0.7f + k.up * 0.12f;
        foreach (Color renk in Palet.Kristaller) Sac(kirik, merkez, renk, rekor ? 16 : 5);
        if (rekor) Sac(kivilcim, merkez, Palet.Altin * 2f, 60);
    }

    public void Sil(Vector3 merkez, Color renk) => Sac(kivilcim, merkez, renk, 6);

    private void Halka(Vector3 yer, Color renk, float boy)
    {
        halka.Emit(new ParticleSystem.EmitParams
        {
            position = yer + Vector3.up * 0.004f,
            startColor = renk * 1.4f,
            startSize = boy * 2f
        }, 1);
    }

    private static void Sac(ParticleSystem sistem, Vector3 yer, Color renk, int adet)
    {
        renk.a = 1f;
        sistem.Emit(new ParticleSystem.EmitParams { position = yer, startColor = renk, applyShapeToPosition = true }, adet);
    }

    private void Cal(AudioClip klip, float perde, float siddet)
    {
        ses.pitch = perde;
        ses.PlayOneShot(klip, siddet);
    }

    private IEnumerator Ucur(TextMeshPro yazi, Vector3 yer, string metin, int kombo)
    {
        yazi.text = metin;
        yazi.gameObject.SetActive(true);
        float boy = 1f + 0.15f * (kombo - 1);
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.9f)
        {
            float buyume = Mathf.Min(1f, t * 7f) * (t < 0.2f ? 1.2f : 1f);
            yazi.transform.position = yer + Vector3.up * (0.1f * (1f - (1f - t) * (1f - t)));
            yazi.transform.rotation = Quaternion.LookRotation(yazi.transform.position - kamera.transform.position);
            yazi.transform.localScale = Vector3.one * (buyume * boy);
            yazi.alpha = 1f - Mathf.InverseLerp(0.6f, 1f, t);
            yield return null;
        }
        yazi.gameObject.SetActive(false);
    }
}
