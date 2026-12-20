# M4.10-A — Settings UI incelemesi ve görsel tasarım

M4.9 Multiplayer UI Design kullanıcı kararıyla geçici olarak ertelendi. Bu teslim, M4.10-A görsel kabulü için ortak Settings önizlemesini içerir. Canlı erişim yolları mevcut Settings ekranını açmaya devam eder.

## Mevcut ayar envanteri

| Önerilen ayar | Projede çalışan davranış | Canlı entegrasyonda gereken iş |
| --- | --- | --- |
| Resolution | Mevcut Settings ekranında çözünürlük seçimi ve uygulaması bulunmuyor. Proje ayarlarında varsayılan ekran ölçüleri bulunuyor. | Geçerli çözünürlük listesini ve seçili çözünürlüğü görüntü ayarına bağlama. |
| Display Mode | Mevcut değer `Screen.fullScreen` üzerinden okunuyor. Fullscreen ve Windowed arasında taslak değişiyor. Apply, değişikliği Editor dışındaki oyuncu sürümünde uyguluyor. | Onaylanırsa Borderless ve Fullscreen'i ayrı seçenekler olarak bağlama ve Windows oyuncu sürümünde doğrulama. |
| VSync | Quality Settings'te VSync yapılandırması var. Settings ekranı bu değeri değiştirmiyor. | Seçiciyi mevcut kalite ayarına bağlama. |
| FPS Limit | Kullanıcı tarafından değiştirilebilen FPS limiti bulunmuyor. | Seçiciyi hedef FPS davranışına bağlama ve VSync ile birlikte çalışma kuralını belirleme. |
| Master Volume | Slider mevcut `AudioListener.volume` değerini alıyor. Apply değeri uyguluyor. Reset slider değerini 100'e hazırlıyor. | Mevcut uygulamayı yeni görünüme bağlama. |
| Music Volume | Mevcut prefab kanal etiketini gösteriyor. Ayrı müzik kanalı kontrolü bulunmuyor. | Ses yönlendirmesi ve kanal düzeyi kontrolü. |
| SFX Volume | Mevcut prefab Effects Volume etiketini gösteriyor. Ayrı efekt kanalı kontrolü bulunmuyor. | Ses yönlendirmesi ve kanal düzeyi kontrolü. |

Mevcut uygulamada Settings için kalıcı kayıt bağlantısı bulunmuyor. `ScreenRouter`, Settings açıldığında Master Volume ve Fullscreen taslağını o andaki Unity değerlerinden alıyor. Apply aktif sekmeye göre çalışıyor. Audio Reset 100'e, Display Reset Windowed durumuna hazırlıyor. Back çıkışında uygulanmayan taslak yeniden girişte Unity değerlerinden oluşturuluyor. Editor'daki mevcut ekranda Display Apply pasif. [Mevcut Settings prefabı](../../Assets/UI/Screens/17_Settings.prefab) · [Ayar uygulama ve erişim kodu](../../Assets/UI/Runtime/ScreenRouter.cs)

### Erişim ve girdi

| Erişim | Mevcut bağlantı |
| --- | --- |
| Main Menu → Settings | Ortak Settings sayfasını açıyor. Back ve Escape Main Menu'ye döndürüyor. UI Navigate WASD ile yön tuşlarını, Submit Enter ile Space'i kullanıyor. Bu UI action map'inde gamepad Navigate ve Submit bağları bulunmuyor. |
| Campaign Pause Menu → Settings | Aynı Settings sayfasını açıyor. Pause durumu korunuyor, geri dönüş Pause Menu odağını geri getiriyor. Settings sırasında mevcut menü klavye navigasyonu kullanılıyor. |
| Skirmish Pause Menu → Settings | Aynı Settings sayfası açılıyor. Local PvP'de Pause Menu sahibi veya bağlantı kaybı için mevcut geçerli cihaz rotası girdi sağlıyor. Atanmış gamepad D-pad veya sol analog ile gezinir, alt yüz düğmesiyle onaylar, Start veya doğu yüz düğmesiyle döner. Ortak klavye modunda P1 ve P2'nin mevcut ayrımı korunur. Battle vs AI insan oyuncusunun klavye yolunu kullanır. |

[UI action tanımları](../../Assets/InputSystem_Actions.inputactions) · [Pause girdi yönlendirmesi](../../Assets/UI/Runtime/CampaignPauseMenu.cs)

## Görsel sistem ve etkileşim

- 1920 × 1080 referansta 1012 px genişliğinde ortak lacivert 9-slice panel kullanılır. Display ve Graphics paneli 451 px, Audio paneli 548 px yüksekliğindedir. Başlık Pirata One 92, satır isimleri Nunito ExtraBold 32, değerler Nunito Bold 29–30 ve ortak alt menü butonları Nunito 27'dir.
- Lacivert `#1E4056`, koyu lacivert `#19384C`, krem `#FFF4DE` ve odak altını `#F4CA70` mevcut tasarım sisteminden alındı. Altın çizgi ve etiket rengi aktif ayar satırını, altın yüzey aktif kategoriyi ve odaklanan eylemi belirtir. Apply, örnek taslak değişene kadar pasiftir.
- WASD ve yön tuşlarıyla yukarı/aşağı hareket edilir. Sol/sağ kategori şeridinde kategori değiştirir, satırda değeri günceller, alt bölümde eylemler arasında gezinir. Enter veya Space kategori şeridinden ilk satıra geçer ya da odaklanan eylemi onaylar. Escape veya Back önizlemeyi kapatır. Ses slider'ı örnek değeri %5 adımlarla değiştirir. Sol ve sağ tuş alternatifleri tek bir yön girdisi olarak ele alınır.
- Main Menu görünümü mevcut tropikal arka plan sprite'ını kullanır. Pause görünümü aynı Settings panelini, gerçek Competitive_01 sahnesinden daha önce alınmış HUD'suz harita görüntüsü ve mevcut Pause Menu karartma rengi üzerinde gösterir. Bu durum dondurulmuş bir görsel önizlemedir. Canlı Campaign ve Skirmish gameplay arka planına bağlama görsel kabul sonrasına aittir.
- Örnek çözünürlükler, Borderless, VSync, FPS Limit ve ses kanal değerleri görsel tasarım verisidir. Önizlemede Apply ve Reset yalnızca geçici taslağı değiştirir. Oyun ayarlarına, ekran moduna veya kayıtlara yazılmaz. Önizleme klavye kontrollüdür ve Game View'da fare etkileşimi içermez.

## Unity önizlemesi ve manuel kabul

1. Unity Editor'da **Tools → UI → Preview Settings Menu** penceresini açın.
2. Bir senaryo seçip **Show in Game View** düğmesine basın. Araç düzenleme modundan başlatıldığında ayrılmış örnek sahneyle Play Mode açılır. Aktif oyun oturumu varsa önce Play Mode'dan çıkın.
3. Main Menu ve From Pause Menu arka planlarını, Display ve Graphics seçicilerini, Audio slider'larını ve Focused Value durumunu kontrol edin.
4. Game View'a odaklanıp klavyeyle sekme, satır, değer ve alt eylemler arasında geçin. Örnek bir değer değiştirip Apply durumunu, Reset to Defaults ve Back davranışını kontrol edin.
5. **Close preview** veya Escape ile görünümü kapatın. Play Mode kapatıldığında önceki başlangıç sahnesi seçimi geri yüklenir.

Yeni Unity dosyaları `Assets/UI/Editor/SettingsMenuVisualPreview.cs` ve eşleşen `.meta` dosyasıdır. Ortak görünüm Editor'da geçici olarak oluşturulur. Main Menu, Pause ve Settings prefabları yerinde korunur. Yol haritası M4.9 ertelemesini ve M4.10-A görsel kabul kapısını kaydeder.

## Odaklı doğrulama

Unity 6000.3.26f1'de altı durumun her biri 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View çözünürlüklerinde kontrol edildi. **18 yerleşim kontrolünde** TMP metin taşması, kırpılma veya ekran dışına çıkan UI saptanmadı. Altı teslim görüntüsü 1920 × 1080 Game View kaydıdır.

Simüle klavyeyle aynı anda sağ yön ve D kullanıldığında tek değer değişimi, kategori gezinmesi, %5 ses adımı ve Escape ile kapanış doğrulandı. Önizlemedeki Apply akışından sonra `AudioListener.volume`, ekran modu, VSync ve hedef FPS değerleri aynı kaldı. Önizleme Canvas'ında fare raycaster'ı bulunmadığı kontrol edildi.

Ayrı doğrulama kopyasında Editor açılırken Unity Search indeksleme `ArgumentOutOfRangeException` kaydı, kapanışta `JobTempAlloc` uyarıları görüldü. Son önizleme koşusu tamamlandı. Canlı Settings rotaları kod ve mevcut test kaynaklarından incelendi. Bu aşamada Windows build, fiziksel gamepad testi veya tam regresyon çalıştırılmadı.

## Game View görüntüleri

1. [Main Menu](../Art/M4_10_A_Settings_UI/01_Settings_Main_Menu.png)
2. [Display](../Art/M4_10_A_Settings_UI/02_Settings_Display.png)
3. [Graphics](../Art/M4_10_A_Settings_UI/03_Settings_Graphics.png)
4. [Audio](../Art/M4_10_A_Settings_UI/04_Settings_Audio.png)
5. [Focused Value](../Art/M4_10_A_Settings_UI/05_Settings_Focused_Value.png)
6. [From Pause Menu](../Art/M4_10_A_Settings_UI/06_Settings_From_Pause_Menu.png)
