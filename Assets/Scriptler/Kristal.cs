using System;
using System.Collections;
using UnityEngine;

// Tek bir kristal kümesi: filizlenir, büyür, hazır olunca parlar, toplanınca patlar.
public class Kristal : MonoBehaviour
{
    [SerializeField] private Transform[] parcalar;
    [SerializeField] private Renderer zeminIsiltisi;
    [SerializeField] private ParticleSystem hazirIsiltisi;

    // Altın kristal hazır olduktan sonra bu kadar saniye bekler, sonra solar.
    private const float AltinOmru = 5f;

    private static readonly int AnaId = Shader.PropertyToID("_Ana");
    private static readonly int DerinId = Shader.PropertyToID("_Derin");
    private static readonly int KenarId = Shader.PropertyToID("_Kenar");
    private static readonly int PariltiId = Shader.PropertyToID("_Parilti");
    private static readonly int RenkId = Shader.PropertyToID("_Renk");

    private Vector3[] tamBoylar;
    private Material kristalMateryali;
    private Material isiltiMateryali;
    private float buyumeSuresi;
    private float hazirSuresi;
    private float yas;
    private float sallanma;
    private Quaternion ilkYon;
    private bool toplandi;

    public bool Hazir { get; private set; }
    public bool Altin { get; private set; }
    public Color Renk { get; private set; }
    public event Action<Kristal> HazirOldu;
    public event Action<Kristal> Soldu;

    public Vector3 Merkez => transform.position + transform.up * (0.07f * transform.localScale.y);

    public void Baslat(Color renk, bool altin, float sure)
    {
        Renk = renk;
        Altin = altin;
        buyumeSuresi = sure;
        ilkYon = transform.rotation;

        // Bütün parçalar aynı materyali paylaşır, böylece parıltı tek yerden değişir.
        kristalMateryali = parcalar[0].GetComponent<Renderer>().material;
        Color.RGBToHSV(renk, out float h, out float s, out float v);
        kristalMateryali.SetColor(AnaId, renk);
        kristalMateryali.SetColor(DerinId, Color.HSVToRGB(Mathf.Repeat(h + (altin ? -0.05f : 0.06f), 1f), s, v * 0.35f));
        kristalMateryali.SetColor(KenarId, Color.Lerp(renk, Color.white, 0.6f));

        tamBoylar = new Vector3[parcalar.Length];
        for (int i = 0; i < parcalar.Length; i++)
        {
            parcalar[i].GetComponent<Renderer>().sharedMaterial = kristalMateryali;
            tamBoylar[i] = parcalar[i].localScale;
            parcalar[i].localScale = Vector3.zero;
        }

        isiltiMateryali = zeminIsiltisi.material;
        isiltiMateryali.SetColor(RenkId, Color.clear);

        var ana = hazirIsiltisi.main;
        ana.startColor = new ParticleSystem.MinMaxGradient(renk * 1.6f, Color.Lerp(renk, Color.white, 0.5f) * 1.6f);
        if (altin)
        {
            ana.startSizeMultiplier *= 1.6f;
            var yayim = hazirIsiltisi.emission;
            yayim.rateOverTimeMultiplier *= 2f;
            hazirIsiltisi.Play(); // Altın daha büyürken ışıldar, uzaktan belli olur.
        }
    }

    void Update()
    {
        if (toplandi || tamBoylar == null) return;
        yas += Time.deltaTime;

        // Parçalar sırayla topraktan fırlar, sonra yavaşça tam boyuna uzar.
        float olgunluk = Mathf.Clamp01(yas / buyumeSuresi);
        for (int i = 0; i < parcalar.Length; i++)
        {
            float cikis = YayliCikis(Mathf.Clamp01((yas - i * 0.08f) / 0.45f));
            parcalar[i].localScale = tamBoylar[i] * (cikis * Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0, 1, olgunluk)));
        }

        if (!Hazir && olgunluk >= 1f)
        {
            Hazir = true;
            sallanma = 0.6f;
            hazirIsiltisi.Play();
            HazirOldu?.Invoke(this);
        }

        // Altın kristalin süresi azaldıkça nabzı hızlanır, sonunda solar.
        float hiz = 3.5f;
        if (Hazir && Altin)
        {
            hazirSuresi += Time.deltaTime;
            hiz = hazirSuresi > AltinOmru - 2f ? 14f : 6f;
            if (hazirSuresi >= AltinOmru)
            {
                Soldu?.Invoke(this);
                return;
            }
        }

        float nabiz = Hazir ? 0.95f + 0.35f * Mathf.Sin(yas * hiz) : 0.12f + 0.25f * olgunluk;
        kristalMateryali.SetFloat(PariltiId, nabiz);
        Color leke = Renk * (Hazir ? 1.5f : 1f);
        leke.a = Hazir ? 0.55f + 0.15f * Mathf.Sin(yas * hiz) : 0.35f * olgunluk;
        isiltiMateryali.SetColor(RenkId, leke);

        sallanma = Mathf.MoveTowards(sallanma, 0f, Time.deltaTime * 1.6f);
        transform.rotation = ilkYon * Quaternion.Euler(Mathf.Sin(yas * 28f) * 7f * sallanma, 0, Mathf.Cos(yas * 24f) * 7f * sallanma);
    }

    // Henüz büyürken dokunulursa titrer.
    public void Salla() => sallanma = 1f;

    public void Topla()
    {
        toplandi = true;
        GetComponent<Collider>().enabled = false;
        hazirIsiltisi.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(Kaybol(0.16f, 1.3f));
    }

    public void GeriCek()
    {
        toplandi = true;
        GetComponent<Collider>().enabled = false;
        hazirIsiltisi.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        StartCoroutine(Kaybol(0.25f, 1.05f));
    }

    private IEnumerator Kaybol(float sure, float sisme)
    {
        Vector3 boy = transform.localScale;
        kristalMateryali.SetFloat(PariltiId, 2.2f);
        for (float t = 0; t < 1f; t += Time.deltaTime / sure)
        {
            float k = t < 0.4f ? Mathf.Lerp(1f, sisme, t / 0.4f) : Mathf.Lerp(sisme, 0f, (t - 0.4f) / 0.6f);
            transform.localScale = boy * k;
            yield return null;
        }
        Destroy(gameObject);
    }

    // Hedefi biraz aşıp geri oturan hareket.
    private static float YayliCikis(float t)
    {
        const float c = 1.70158f;
        float u = t - 1f;
        return t <= 0f ? 0f : 1f + (c + 1f) * u * u * u + c * u * u;
    }

    void OnDestroy()
    {
        if (kristalMateryali != null) Destroy(kristalMateryali);
        if (isiltiMateryali != null) Destroy(isiltiMateryali);
    }
}
