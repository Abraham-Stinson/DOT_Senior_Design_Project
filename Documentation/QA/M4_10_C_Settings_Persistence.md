# M4.10-C — Settings Persistence & Startup Restoration

M4.10-B kullanıcı manuel kabulünü geçti. Mevcut Settings ekranındaki yedi tercih, Settings ilk defa açılmadan uygulanır ve Main Menu, Campaign ve Skirmish sahne geçişlerinde aynı oturum verisini kullanır. M4.10-C kullanıcı manuel kabulü tamamlandı. [M4.10 kapanış raporu](M4_10_D_Settings_Final_Acceptance.md)

## Kayıt yöntemi ve konumu

Windows oyuncu sürümü, Unity'nin `Application.persistentDataPath` altında `Settings/settings.json` dosyasını kullanır. Projenin mevcut şirket/ürün adıyla kayıt konumu `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Untitled Pirate Game\Settings\settings.json` olur.

Sürümlü JSON nesnesinde Resolution genişlik ve yükseklik olarak, Display Mode Unity modu olarak, VSync, FPS Limit, Master Volume, Music Volume ve SFX Volume ayrı alanlarda tutulur. Var olan geçerli alanlar okunur. Eksik alanlar varsayılan değerleri kullanır. Bilinmeyen ek alanlar kayıt güncellemelerinde korunur. M4.10-B'de bir uygulama ayar kaydı bulunmadığından başka bir oyun kayıt dosyasından aktarım yapılmadı.

Dosya aynı klasörde geçici bir dosyaya yazılır ve başarılı yazım sonrası yerinde değiştirilir. Başlangıç yalnızca tamamlanmış JSON dosyasını okur. Geçici dosya veya bozuk JSON açılışı durdurmaz. Okuma/yazma hataları Unity loguna kaydedilir. İlk ekran denemesinin güvenli başlangıç değeri kaydedilemiyorsa geçici ekran değişikliği uygulanmaz.

Unity Editor normal önizleme ve PlayMode oturumlarında bellek içi kayıt kullanır. EditMode testleri ayrı geçici JSON dosyaları açar. Windows doğrulama kopyası benzersiz ürün kimliğiyle ayrı `LocalLow` klasörü kullanır.

## Onay ve kayıt sınırları

| İşlem | Kayıt davranışı |
| --- | --- |
| Apply | VSync, tercih edilen FPS Limit ve üç ses değerini kaydeder. Ekran denemesinin yeni çözünürlük ve modu Keep Changes'e kadar geçici kalır. |
| Keep Changes | Unity'nin fiilen uyguladığı çözünürlüğü ve ekran modunu kabul edilmiş Display kaydı olarak yazar. |
| Revert / zaman aşımı | Ekran geri alınır ve önceki kabul edilmiş Display kaydı korunur. İlk ekran denemesinden önce Unity'nin önceki geçerli ekran durumu ayrı bir başlangıç değeri olarak tutulur. Böylece Unity geçici pencere geometrisini kendisi hatırlasa bile sonraki açılışta kabul edilmemiş geometri geri gelmez. |
| Ses önizlemesi / Back | Ses değişikliği anlık uygulanır. Apply öncesi diske yazılmaz ve Back kabul edilmiş ses değerlerini geri yükler. |
| Reset to Defaults | Mevcut geçerli çözünürlüğü korur. Windowed, VSync Off, FPS Unlimited ve üç %100 ses değerini taslak olarak hazırlar. Apply gereklidir. Ekran değişikliği varsa Keep Changes güvenliği devam eder. |

Kayıt Settings alanlarıyla sınırlıdır. Campaign ilerlemesi ve diğer kullanıcı verilerine erişim eklenmedi.

Kayıt okuma ve yazma `SettingsStore.cs`, ilk açılış uygulaması `SettingsStartup.cs` içinde. `SettingsState.cs` mevcut Apply ve Keep Changes sınırlarında kaydı günceller. `ScreenRouter.cs` tüm ekran erişimlerinde ortak platform ve kayıt örneğini kullanır.

## Başlangıçta geri yükleme

1. İlk sahne açılırken kayıt okunur. Sayısal ve mantıksal alanlar ayrı doğrulanır. Ayarlar, Unity penceresi ve mixer hazır olduğunda başlangıç bileşeninin `Start` aşamasında uygulanır.
2. Platformun bildirdiği çözünürlükler ve ekran modlarıyla Display eşleştirilir. İlk açılış ve eksik Display alanlarında Unity'nin geçerli başlangıç değerleri kullanılır. Kayıtlı çözünürlük artık desteklenmiyorsa listeden 1280 × 720 sınırını aşmayan en büyük seçenek, bulunmazsa listedeki ilk seçenek kullanılır. Liste boşsa geçerli çalışma ölçüsü korunur. Desteklenmeyen kayıtlı mod Windowed'a döner. Unity mod geçişinden sonra geçici olarak masaüstü ölçüsünü kullanırsa istenen pencere ölçüsü bir kez tekrar uygulanır.
3. VSync ve FPS uygulanır. Geçersiz FPS değeri Unlimited olur. VSync açıkken ayrı FPS tercihi korunur ve etkin hedef Unity'de `-1` olur.
4. Başlangıç bileşeninin `Start` aşamasında Master Volume ve Music/SFX mixer seviyeleri uygulanır. Eksik veya türü geçersiz ses alanı %100 olur. Aralık dışı sayılar %0–100'e sınırlanır.
5. Kullanıcı Settings'i açtığında ekran, o andaki Unity çözünürlüğü ve modunu, etkin VSync'i, korunan FPS tercihini ve uygulanmış ses değerlerini okur. Campaign ve Skirmish geçişleri yüklemeyi tekrar tetiklemez.

## Teknik doğrulama

- **EditMode 8/8.** Eksik, bozuk, kısmi ve geçersiz kayıtlar, desteklenmeyen çözünürlük, yedi tercihin yeniden yüklenmesi, Keep/Revert ve zaman aşımı, ilk denemenin başlangıç değerini koruma, VSync altında FPS tercihi, ses taslağı ve Reset doğrulandı.
- **PlayMode 7/7.** Başlangıçtan sonra Campaign ve Skirmish'e geçildiğinde ve Pause Settings tekrar açıldığında ayarlar korundu. Dört canlı giriş yolu, cihaz sahipliği, simüle gamepad, 15 saniyelik Pause onayı ve mevcut mixer testleri geçti.

### Windows x64 Development Player

Unity 6000.3.26f1 ile son Development Build başarılı oldu. BuildReport 0 hata ve 0 uyarı bildirdi. Dört ayrı Windows Player süreci aynı izole Settings dosyasını kullandı.

| Süreç | Doğrulama |
| --- | --- |
| İlk açılış | Dosyasız varsayılanlar görüldü. 1280 × 720 Windowed, VSync On, 144 FPS tercihi ve Master/Music/SFX %65/%40/%85 kaydedildi. VSync açıkken etkin hedef FPS `-1` kaldı. |
| Yeniden açılış ve geçici deneme | Kaydedilen değerler Settings açılmadan Unity durumundan, sonra gerçek Settings UI satırlarından doğrulandı. 1920 × 1080 Borderless geçici olarak uygulandı. Kabul edilmiş dosya aynı kaldı ve test süreci onay beklerken dışarıdan sonlandırıldı. |
| Kesintiden sonra açılış ve Reset | 1280 × 720 Windowed ve önceki grafik/ses tercihleri geri geldi. Reset'in Windowed değişikliği Keep Changes gerektirdi. Doğrulama için Reset öncesinde kabul edilen 1920 × 1080 çözünürlük korundu. |
| Reset sonrası açılış | Yeni süreçte 1920 × 1080 Windowed, VSync Off, FPS Unlimited ve üç %100 ses değeri runtime ve Settings UI üzerinde eşleşti. |

İlk Windows koşuları mod değiştirirken pencere ölçüsünün masaüstü ölçüsüne dönmesini ve kapatılan bir denemeden sonra Unity'nin erken ekran isteğini başlangıçta değiştirebilmesini ortaya çıkardı. Son uygulama, ayarı pencere hazır olduğunda uygular ve gerekirse mod geçişinden sonra boyutu bir kez yeniden ister.

## Manuel kabul

1. Windows oyuncu sürümünde Settings'i açıp yedi tercih için mevcut değerlerden farklı seçimler yapın. Apply ardından ekran değişikliğine Keep Changes verin.
2. Oyunu tamamen kapatıp tekrar başlatın. Ayarları açmadan pencere modunu ve ölçüsünü kontrol edin. Ardından Settings'teki Display, Graphics ve Audio değerlerini kontrol edin.
3. Başka bir ekran değişikliği başlatın ve onay vermeden oyunu kapatın. Tekrar açıldığında önceki kabul edilmiş ekran ayarları gelmeli. Revert ve 15 saniye bekleme yollarını ayrı ayrı deneyin.
4. Reset to Defaults ardından Apply seçin. Ekran onayı görünürse Keep Changes verin. Oyunu kapatıp açarak Windowed, VSync Off, FPS Unlimited ve üç %100 değerini kontrol edin. Çözünürlük Reset öncesindeki geçerli değerini korumalı.
5. Campaign ve Skirmish Pause Settings üzerinden değerleri kontrol edip Pause Menu'ye dönün.

## Açık bulgular

Projede mevcut müzik ve gameplay ses efekti bulunmadığı için işitsel kabul açık. Music ve SFX doğrulaması mixer parametrelerini kapsar. Fiziksel gamepad kabulü, canlı iki bilgisayarlı Steam kabulü, Campaign Replay zaman aşımı ve mevcut REV maddeleri açık kalır.
