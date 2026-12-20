# M4.10-B — Settings Runtime Integration

M4.10-A ortak Settings görünümü kullanıcı tarafından kabul edildi. Görünüm mevcut Settings prefabının tek ekran örneğinde çalışır. Main Menu, Campaign Pause, Local PvP Pause ve Battle vs AI Pause aynı görünümü ve ayar işlemlerini kullanır. Main Menu tropikal arka planı kullanır. Pause erişiminde açık maçın gerçek görüntüsü mevcut Pause karartma rengiyle görünür.

## Ayar davranışı

| Ayar | Çalışma şekli |
| --- | --- |
| Resolution | Unity'nin bildirdiği pozitif genişlik/yükseklik çiftleri tekrarlar elenerek sıralanır. Mevcut oyun penceresi ölçüsü gösterilir. Destek listesi boşsa Resolution satırı değer değiştirmez. |
| Display Mode | Windows'ta Fullscreen, Borderless ve Windowed. Diğer hedeflerde seçim Borderless ve Windowed ile sınırlı. Geri dönüş, uygulamadan önceki mod ve ölçüyü kullanır. |
| Ekran onayı | Apply geçici ekran ayarını uygular. Ortak Confirmation Dialog, Keep Changes ve varsayılan Revert odağı ile açılır. Sayaç 15 gerçek saniyedir. Revert, Escape/Back veya zaman aşımı önceki ekran ayarını yükler. Keep yalnızca oturum içi kabulü tamamlar. |
| VSync ve FPS Limit | VSync `QualitySettings.vSyncCount`, FPS Limit `Application.targetFrameRate` ile çalışır. 30, 60, 120, 144 ve Unlimited seçenekleri mevcut. VSync açıkken FPS satırı pasiftir ve seçilmiş FPS tercihi saklanır. VSync kapanınca tercih yeniden uygulanır. |
| Master Volume | Mevcut `AudioListener.volume` korunur. Yüzde değeri geçici olarak anında uygulanır. |
| Music ve SFX | Birbirinden bağımsız Audio Mixer grupları ve parametreleri kullanılır. Logaritmik kazanç sonlu tutulur. Kaynağa eklenecek `SettingsAudioRoute`, %0'da kaynağı susturur. Projede yönlendirilecek mevcut müzik/efekt kaynağı veya ses dosyası bulunmadı. |

Apply ekran, grafik ve ses taslağını değerlendirir. Ekran onayı sadece riskli ekran değişikliklerini kapsar. Canlı ses önizlemesi Apply ile oturum için kabul edilir, Back uygulanmamış ses değişikliklerini geri alır. Reset to Defaults, mevcut geçerli çözünürlük, Windowed, VSync Off, Unlimited ve üç %100 ses değeriyle taslak hazırlar. Gerekli ekran değişikliği Apply ve 15 saniyelik onaydan geçer. Kalıcı kayıt ve uygulama yeniden başlatma doğrulaması M4.10-C kapsamındadır.

## Girdi ve Pause güvenliği

- Main Menu için WASD/yön tuşları, Space/Enter ve Escape kullanılır. Sol/sağ, aktif kategoriyi veya seçili değeri değiştirir. Ses satırlarında adım %5'tir. Aynı yöndeki eşdeğer klavye girdileri bir işlemdir.
- Campaign ve Battle vs AI Pause Settings mevcut klavye yolunu kullanır. Local PvP'te yalnızca Pause Menu'yü açan oyuncunun cihazı Settings'i kontrol eder. Atanmış gamepad D-pad/sol analog, alt yüz onayı ve mevcut geri dönüş girdilerini kullanır. Editor ortak klavyesinde P1/P2 ayrımı korunur. Sahip cihazı kaybolursa mevcut ekran onayı geri alınır ve Pause Menu'ye dönülür.
- Settings ekranı açıkken maç pause durumunda kalır. Ekran onayı gerçek zaman kullandığından sayaç ilerler. Back, Settings odağıyla Pause Menu'ye döner. Resume mevcut Pause Menu üzerinden yapılır. Fare etkileşimi kapalıdır.

## Dosyalar

- `SettingsMenuView.cs` onaylı görünümü, girdi gezinmesini ve mevcut Confirmation Dialog sunumunu paylaşır. Editor önizlemesi aynı görünümü bağımsız örnek ayarlarla açar.
- `SettingsState.cs` Unity ayar bağlantılarını, taslak değerleri ve görüntü onayı işlemlerini taşır.
- `SettingsAudioRoute.cs` ve `Assets/UI/Resources/SettingsAudioMixer.mixer` Music/SFX gruplarını ve sıfırda kaynak susturmayı sağlar.
- `ScreenRouter.cs` ve `CampaignPauseMenu.cs` dört canlı giriş yolu, Pause sahibi ve önceki odak dönüşünü bağlar.
- `SettingsStateTests.cs` ve `OfflineMatchIntegrationTests.Settings.cs` odaklı testleri içerir. Mevcut Main Menu Settings testi yeni görünümle güncellendi.

## Teknik doğrulama

- **EditMode 4/4.** Desteklenen çözünürlük filtreleme, Keep/Revert ve zaman aşımı, platformun uyguladığı ekran durumunun kabulü, taslak ve uygulanmış ayar ayrımı, Reset, VSync/FPS tercihi ve sıfır ses dönüşümü.
- **PlayMode 6/6.** Dört canlı giriş yolu, klavye, simüle gamepad, Local PvP Pause sahibi ve ortak klavye ayrımı, Pause odağına geri dönüş, mixer parametreleri ve %0 kaynak susturma geçti. Battle vs AI Pause sırasında 15 saniyelik otomatik geri dönüş çalıştı ve maç saati sabit kaldı. İlk koşuda Campaign testinin Shift girdisi diyalog başlamadan gönderiliyordu. Test diyalog aşamasını bekleyecek şekilde düzeltildi ve son koşuda geçti.

### Windows Development Build ve görsel doğrulama

- Unity **6000.3.26f1**, Windows x64 Development Build **başarılı**. Son BuildReport 0 hata ve 0 uyarı bildirdi. İlk build, ayrı doğrulama kopyasında eksik Burst `burstRTL_w64.lib` nedeniyle başarısız oldu. Aynı Unity paket sürümünün yerel kütüphanesi doğrulama kopyasına alındı ve build tekrarlandı. Proje Burst ayarları korunuyor.
- Gerçek Windows Player 10 benzersiz çözünürlük bildirdi. **1280 × 720 Windowed**, **1920 × 1080 Borderless** ve **1920 × 1080 Exclusive Fullscreen** istekleri uygulanan mod ve ölçülerle doğrulandı. Önceki çalıştırmada Exclusive isteği Borderless olarak sonuçlanmıştı. Keep, istenen değer yerine Unity'nin fiilen uyguladığı ekran durumunu kaydeder.
- Gerçek Player'da VSync kapalıyken 30 FPS sınırı **30,0 FPS** ölçüldü. VSync açıkken `vSyncCount = 1` ve `targetFrameRate = -1` doğrulandı. VSync kapatılınca 30 FPS tercihi geri geldi. 60, 120 ve 144 ayrı performans ölçümleri bu koşuda yapılmadı.
- Yedi teslim görüntüsü gerçek Unity Game View'da **1920 × 1080** alındı. Ortak panelin Audio bölümü ayrıca **1280 × 720** ve **2560 × 1440** çözünürlüklerde incelendi. Game View kayıtlarında TMP taşması raporlanmadı. Campaign ve Local PvP Pause görüntüleri canlı maçtan alındı.
- Unity Editor kayıt kopyasında açılışta Search indeksleme `ArgumentOutOfRangeException` kaydı görüldü. Kayıt tamamlandı. Mixer ve kaynak susturma testleri gerçek gameplay sesi kabulü kapsamına girmez. Fiziksel gamepad, canlı Steam ve mevcut açık QA kayıtları yol haritasında açık kalır.

## Manuel kabul

1. Main Menu → Settings içinde Display, Graphics ve Audio arasında WASD ve yön tuşlarıyla ilerleyin. Eşdeğer iki yön tuşunun tek değişiklik yaptığını ve fareyle işlem yapılamadığını kontrol edin.
2. Windows oyuncu sürümünde desteklenen bir çözünürlük veya ekran modu seçip Apply uygulayın. Keep Changes, Revert ve 15 saniye tuşa basmadan bekleme yollarını ayrı ayrı deneyin.
3. FPS Limit seçip VSync'i açın. FPS Limit satırı pasif kalmalı. VSync'i kapatıp Apply uyguladığınızda önceki FPS tercihi geri gelmeli.
4. Master, Music ve SFX satırlarının bağımsız hareketini kontrol edin. Apply uygulanmadan Back ile çıkıp değerlerin geri geldiğini doğrulayın. Music/SFX için işitsel kabul, ses kaynakları eklendiğinde yapılabilir.
5. Campaign, Local PvP ve Battle vs AI maçlarında Pause → Settings yolunu deneyin. Maç arka planda durmalı ve Back mevcut Pause Menu'ye dönmeli. Local PvP'te diğer oyuncunun girdileri Settings'i etkilememeli.

## Game View görüntüleri

1. [Main Menu Settings](../Art/M4_10_B_Settings_Runtime/01_Main_Menu_Settings.png)
2. [Display Settings](../Art/M4_10_B_Settings_Runtime/02_Display_Settings.png)
3. [Display Confirmation](../Art/M4_10_B_Settings_Runtime/03_Display_Confirmation.png)
4. [Graphics Settings](../Art/M4_10_B_Settings_Runtime/04_Graphics_Settings.png)
5. [Audio Settings](../Art/M4_10_B_Settings_Runtime/05_Audio_Settings.png)
6. [Campaign Pause Settings](../Art/M4_10_B_Settings_Runtime/06_Campaign_Pause_Settings.png)
7. [Local PvP Pause Settings](../Art/M4_10_B_Settings_Runtime/07_Local_PvP_Pause_Settings.png)
