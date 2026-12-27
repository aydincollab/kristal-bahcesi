# Grup25AR — Proje Dokümantasyonu (Agent Rehberi)

Bu belge, **Grup25AR** ([https://github.com/TH3BD/AR-proje](https://github.com/TH3BD/AR-proje)) Unity Artırılmış Gerçeklik (AR) projesinin mimarisini, tüm klasör ve dosya yapısını, sahne hiyerarşisini, paket bağımlılıklarını ve geliştirme sırasında dikkat edilmesi gereken teknik detayları başka bir AI agent'ın (veya geliştiricinin) projeyi hızla anlayabilmesi için özetler.

---

## 0. Güncel Durum: Kristal Bahçesi

> Aşağıdaki bölümler projenin ilk halini (dokununca kırmızı küp koyan demo) anlatır. Çeliştikleri yerde bu bölüm geçerlidir.

Zemine dokununca kristal ekilir, kristal büyüyüp parlayınca dokunarak toplanır. Art arda toplama 5 kata kadar kombo verir.

| Dosya | Görev |
|---|---|
| `Assets/Scriptler/DokunYerlestir.cs` | Dokunma, ekme, toplama, puan ve kombo. Farede de çalışır, arayüze basınca kristal ekmez. |
| `Assets/Scriptler/Kristal.cs` | Tek kristalin büyümesi, parlaması ve yok oluşu. |
| `Assets/Scriptler/OyunYoneticisi.cs` | 60 saniyelik süreli mod, geri sayım ve sonuç ekranı. |
| `Assets/Scriptler/Rekorlar.cs` | En iyi 5 puan (`PlayerPrefs`). |
| `Assets/Scriptler/EfektYoneticisi.cs` | Parçacıklar, uçan puan yazıları ve sesler. |
| `Assets/Scriptler/ArayuzYoneticisi.cs` | Puan, ipuçları ve uyarı yazıları. |
| `Assets/Scriptler/Palet.cs` | Oyundaki bütün renkler. |

- **Altın kristal:** %8 ihtimalle çıkar, 5 kat puan verir, 5 saniye içinde toplanmazsa solar. Süreli modda 3 saniye ekler.
- **Editörde test:** XR Simulation açıktır. Sağ tık + fare ile bakılır, WASD ile gezilir, sol tık ile dokunulur.
- **Android:** Paket adı `com.grup25.ar`, ekran dikeye kilitli.

---

## 1. Proje Özeti

- **Proje Adı:** `Grup25AR`
- **Amaç:** Android cihazlarda kamera üzerinden yatay yüzeyleri (masa, zemin vb.) algılayan ve kullanıcının ekrana dokunduğu yüzeye 3B kırmızı bir küp (`Kup`) yerleştiren temel bir AR Foundation / ARCore uygulaması.
- **Unity Sürümü:** `6000.6.8f1` (Unity 6)
- **Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (Linear Color Space)
- **AR Altyapısı:** AR Foundation `6.6.2` + Google ARCore XR Plugin `6.6.2`
- **Girdi Sistemi:** Yeni Unity Input System (`com.unity.inputsystem` `1.20.1` — `activeInputHandler: 1`, yalnızca yeni Input System aktif)
- **Hedef Platform:** Android (`Min SDK: 29` / Android 10, `Scripting Backend: IL2CPP`, `Architecture: ARM64`)
- **Aktif Build Sahnesi:** `Assets/Scenes/SampleScene.unity`

---

## 2. Çalışma Akışı (Runtime Flow)

1. Uygulama `SampleScene.unity` ile açılır ve `AR Session` ARCore oturumunu başlatır.
2. `XR Origin` üzerindeki `ARPlaneManager`, yalnızca **yatay yüzeyleri** (`DetectionMode = Horizontal`) tarar ve bulduğu her yüzey için `Assets/Prefablar/AR Default Plane.prefab` nesnesini üretir.
3. Ekrandaki `Canvas/YonergeYazisi` (TextMeshPro) kullanıcıya şu yönergeyi gösterir:
   > *"Telefonu yavaşça gezdirin, renkli alan belirince dokunun"*
4. Kullanıcı dokunmatik ekrana dokunduğunda `XR Origin` üzerindeki `DokunYerlestir.cs` bileşeni:
   - `Touchscreen.current.primaryTouch.press.wasPressedThisFrame` ile tek karelik dokunmayı yakalar.
   - `ARRaycastManager.Raycast(..., TrackableType.PlaneWithinPolygon)` ile dokunulan noktadan algılanmış düzlemlere ışın gönderir.
   - İlk isabetin `Pose` (konum + yönelim) bilgisini alır, nesnenin yüzeye gömülmemesi için `localScale.y / 2f` kadar yukarı kaydırır ve `Assets/Prefablar/Kup.prefab` prefab'ını sahneye `Instantiate` eder.

---

## 3. Sahne Hiyerarşisi (`Assets/Scenes/SampleScene.unity`)

```text
SampleScene
├── Directional Light          # Ana güneş ışığı (URP Light, Intensity: 2, 5000K)
├── Global Volume              # URP Post-Processing (Profile: Assets/Settings/SampleSceneProfile.asset)
├── AR Session                 # ARSession (TrackingMode: PositionAndRotation, MatchFrameRate: true) + ARInputManager
├── XR Origin                  # XROrigin + ARPlaneManager + ARRaycastManager + DokunYerlestir
│   └── Camera Offset          # Kamera yükseklik/ofset düğümü
│       └── Main Camera        # Camera (Near: 0.1, Far: 20, SolidColor Black) + AudioListener
│                              # + ARCameraManager (AutoFocus, World-facing) + ARCameraBackground
│                              # + TrackedPoseDriver (<HandheldARInputDevice> & <XRHMD>)
├── Canvas                     # ScreenSpaceOverlay, CanvasScaler (1080x1920, Match: 0.5)
│   └── YonergeYazisi          # TextMeshProUGUI (Beyaz, 48pt, üst-orta hizalı yönerge metni)
└── EventSystem                # EventSystem + InputSystemUIInputModule
```

### Önemli Bileşen Bağlantıları
- **`XR Origin -> ARPlaneManager.m_PlanePrefab`** → `Assets/Prefablar/AR Default Plane.prefab`
- **`XR Origin -> DokunYerlestir.yerlestirilecekNesne`** → `Assets/Prefablar/Kup.prefab`
- **`XR Origin -> XROrigin.m_Camera`** → `Main Camera`

---

## 4. Klasör ve Dosya Envanteri

### Kök Dizin
| Dosya | Açıklama |
|---|---|
| `.gitignore` | Standart Unity `.gitignore` dosyası (`Library/`, `Temp/`, `Logs/`, `build/`, `.utmp/`, `UserSettings/`, `*.csproj`, `*.slnx` vb. hariç tutulur). |
| `PROJECT_OVERVIEW.md` | Bu dokümantasyon dosyası. |

---

### `Assets/` — Özel Proje Dosyaları (Geliştirici Tarafından Oluşturulanlar)

| Dosya Yolu | Tür | Açıklama |
|---|---|---|
| `Assets/Scriptler/DokunYerlestir.cs` | C# Script | **Projedeki tek özel oyun/uygulama kodu.** `[RequireComponent(typeof(ARRaycastManager))]` ile `XR Origin`'e eklenir. Dokunmatik ekranda yeni dokunma algılandığında `PlaneWithinPolygon` üzerine `yerlestirilecekNesne` prefab'ını yarı yüksekliği kadar yukarı kaydırarak yerleştirir. |
| `Assets/Prefablar/Kup.prefab` | Prefab | Ekrana dokunulduğunda yerleştirilen nesne. Standart Unity küp mesh'i, `BoxCollider`, ölçek `(0.1, 0.1, 0.1)` (10 cm × 10 cm × 10 cm) ve `KupRengi.mat` materyalini kullanır. |
| `Assets/Prefablar/AR Default Plane.prefab` | Prefab | `ARPlaneManager` tarafından algılanan yüzeyleri görselleştirmek için kullanılır. Bileşenleri: `ARPlane`, `ARPlaneMeshVisualizer`, `MeshCollider`, `MeshFilter`, `MeshRenderer`, `LineRenderer` (sınır çizgisi, kalınlık `0.005`). |
| `Assets/Malzemeler/KupRengi.mat` | Material | URP Lit shader'ını kullanan, opak (`RenderType: Opaque`), saf kırmızı (`RGBA: 1, 0, 0, 1`) materyal. `Kup.prefab` tarafından kullanılır. |
| `Assets/Scenes/SampleScene.unity` | Scene | Uygulamanın ana ve tek aktif sahnesi (bkz. Bölüm 3). |

---

### `Assets/Settings/` — URP ve Build Profilleri

| Dosya Yolu | Açıklama |
|---|---|
| `Assets/Settings/Mobile_RPAsset.asset` | Mobil platformlar için URP Pipeline Asset. |
| `Assets/Settings/Mobile_Renderer.asset` | Mobil URP Renderer. **`ARBackgroundRendererFeature` aktiftir** (AR kamera görüntüsünün URP'de çizilmesi için zorunludur). |
| `Assets/Settings/PC_RPAsset.asset` | PC/Editor için URP Pipeline Asset. |
| `Assets/Settings/PC_Renderer.asset` | PC/Editor URP Renderer. `ScreenSpaceAmbientOcclusion`, `ARCommandBufferSupportRendererFeature` ve `ARBackgroundRendererFeature` içerir. |
| `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` | Proje genelindeki URP ayarları. |
| `Assets/Settings/DefaultVolumeProfile.asset` | Varsayılan URP Post-Processing Volume profili. |
| `Assets/Settings/SampleSceneProfile.asset` | `SampleScene` içindeki `Global Volume` tarafından kullanılan Post-Processing profili. |
| `Assets/Settings/Build Profiles/Android™.asset` | Unity 6 Android Build Profile yapılandırması (APK build, `BuildAppBundle: 0`, Release/non-development). |

---

### `Assets/XR/` — XR Plug-in Management ve ARCore Yapılandırması

| Dosya Yolu | Açıklama |
|---|---|
| `Assets/XR/XRGeneralSettingsPerBuildTarget.asset` | Android build hedefi için XR Plug-in Management ayarları (`m_InitManagerOnStart: 1`, `ARCoreLoader` tanımlı). |
| `Assets/XR/Loaders/ARCoreLoader.asset` | Google ARCore XR Loader asset'i. |
| `Assets/XR/Loaders/SimulationLoader.asset` | Unity Editor içinde AR simülasyonu için XR Simulation Loader. |
| `Assets/XR/Settings/ARCoreSettings.asset` | ARCore eklenti ayarları (`m_Requirement: 0` [Required], `m_Depth: 0` [Optional]). |
| `Assets/XR/Resources/ARCoreRuntimeSettings.asset` | Çalışma zamanı ARCore ayarları. |
| `Assets/XR/Resources/XRSimulationRuntimeSettings.asset` | Çalışma zamanı XR Simulation ayarları. |
| `Assets/XR/UserSimulationSettings/Resources/XRSimulationPreferences.asset` | Editor AR simülasyon tercihleri. |
| `Assets/XR/UserSimulationSettings/SimulationEnvironmentAssetsManager.asset` | AR simülasyon ortamı yöneticisi. |

---

### `Assets/` — Şablon, Girdi ve Üçüncü Taraf / Dahili Varlıklar

| Dosya / Klasör | Açıklama |
|---|---|
| `Assets/InputSystem_Actions.inputactions` | Unity'nin varsayılan Input System şablon aksiyonları (`Player`, `UI` haritaları). **Not:** `DokunYerlestir.cs` bu asset'i kullanmaz, doğrudan `Touchscreen.current` okur. |
| `Assets/TextMesh Pro/` | Standart TextMeshPro Essential Resources (`LiberationSans` fontu, SDF materyalleri, URP/HDRP/Mobile shader'ları ve `TMP Settings.asset`). `YonergeYazisi` tarafından kullanılır. |
| `Assets/TutorialInfo/` & `Assets/Readme.asset` | Unity URP proje şablonundan gelen bilgilendirme/editör dosyaları (`Readme.cs`, `ReadmeEditor.cs`, USS stilleri, URP ikonu). Çalışma zamanında kullanılmaz; istenirse güvenle silinebilir. |
| `Assets/_Recovery/0.unity` | Unity'nin otomatik kurtarma (auto-recovery) sahnesi. Build ayarlarına dahil değildir. |

---

### `Packages/` — Paket Bağımlılıkları

`Packages/manifest.json` içindeki ana paketler:
- `com.unity.xr.arfoundation`: `6.6.2` — Platform bağımsız AR çerçevesi (düzlem algılama, raycast, oturum/kamera yönetimi).
- `com.unity.xr.arcore`: `6.6.2` — Android ARCore sağlayıcısı.
- `com.unity.render-pipelines.universal`: `17.6.0` — URP grafik hattı.
- `com.unity.inputsystem`: `1.20.1` — Dokunmatik ve XR poz takibi için yeni girdi sistemi.
- `com.unity.ugui`: `2.6.0` — Canvas UI ve TextMeshPro desteği.
- `com.unity.ide.visualstudio` (`2.0.28`), `com.unity.ide.rider` (`3.1.0`), `com.unity.collab-proxy` (`2.13.6`) — IDE ve sürüm kontrol entegrasyonları.
- `Packages/packages-lock.json` — Çözümlenmiş tam paket sürüm kilidi.

---

### `ProjectSettings/` — Önemli Unity Proje Ayarları

`ProjectSettings/` altındaki 29 yapılandırma dosyasından geliştirme için kritik olanlar:
- **`ProjectVersion.txt`:** Unity `6000.6.8f1`.
- **`EditorBuildSettings.asset`:** Yalnızca `Assets/Scenes/SampleScene.unity` aktif.
- **`ProjectSettings.asset`:**
  - `productName`: `Grup25AR`
  - `companyName`: `DefaultCompany` *(şablon varsayılanı)*
  - `applicationIdentifier (Android)`: `com.UnityTechnologies.com.unity.template.urpblank` *(şablon varsayılanı — yayın öncesi değiştirilmeli)*
  - `bundleVersion`: `0.1.0`, `AndroidBundleVersionCode`: `1`
  - `AndroidMinSdkVersion`: `29` (Android 10)
  - `scriptingBackend (Android)`: `1` (`IL2CPP`)
  - `AndroidTargetArchitectures`: `2` (`ARM64`)
  - `activeInputHandler`: `1` (yalnızca yeni Input System)
  - `m_ActiveColorSpace`: `1` (`Linear`)
- **`GraphicsSettings.asset` / `QualitySettings.asset`:** URP varlıkları ve kalite seviyeleri.
- **`XRSettings.asset`:** XR genel ayarları.
- Diğer standart Unity modül ayarları (`AudioManager`, `DynamicsManager`, `InputManager`, `Physics2DSettings`, `TagManager`, `TimeManager`, `URPProjectSettings`, `VersionControlSettings` vb.).

---

## 5. Başka Bir Agent İçin Önemli Notlar ve Dikkat Edilmesi Gerekenler

1. **Unity Editor'da Test Sınırlaması:** `DokunYerlestir.cs` yalnızca `Touchscreen.current` kontrolü yapar; bilgisayarda fare tıklamasıyla küp yerleştirmez. Editor'da test etmek için *Input System Simulated Touchscreen* açılmalı veya `Mouse.current` fallback'i eklenmelidir.
2. **UI Üzerinden Tıklama Koruması Yok:** `DokunYerlestir.cs` içinde `EventSystem.current.IsPointerOverGameObject()` kontrolü bulunmamaktadır. İleride ekrana buton/menü eklenirse, butona basıldığında arkadaki AR düzlemine de küp yerleştirilmesini önlemek için bu kontrol eklenmelidir.
3. **Sınırsız Nesne Üretimi:** Her dokunuşta yeni bir `Kup` `Instantiate` edilir; nesne sayısı sınırı, silme/sıfırlama veya object pooling henüz yoktur.
4. **URP Kamera Görüntüsü:** `Mobile_Renderer.asset` ve `PC_Renderer.asset` üzerindeki `ARBackgroundRendererFeature` kaldırılırsa veya devre dışı bırakılırsa kamera görüntüsü yerine siyah ekran görünür.
5. **Android Paket Adı:** `ProjectSettings.asset` içindeki Android `applicationIdentifier` hâlâ Unity şablonunun varsayılanı (`com.UnityTechnologies.com.unity.template.urpblank`) olarak durmaktadır. Play Store veya farklı cihaz testleri için `com.<ekip>.grup25ar` gibi benzersiz bir paket adına güncellenmesi önerilir.
6. **Temizlenebilir Şablon Dosyaları:** `Assets/TutorialInfo/`, `Assets/Readme.asset` ve `Assets/_Recovery/0.unity` proje çalışması için gerekli değildir.
