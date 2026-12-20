# M4.10-D — Settings UI & Persistence nihai kabul ve kapanış

**M4.10 Settings UI & Persistence tamamlandı.** M4.10-A görsel kabulü ve M4.10-B ile M4.10-C manuel kabulleri kullanıcı tarafından verildi. Ortak Settings ekranı Main Menu, Campaign Pause, Local PvP Pause ve Battle vs AI Pause üzerinden çalışıyor.

## Kabul edilen kapsam

| Aşama | Teslim ve kullanıcı kabulü |
| --- | --- |
| M4.10-A — Audit & Visual Design | Mevcut ayar ve erişim yolları incelendi. Display, Graphics ve Audio kategorileriyle ortak, klavye kontrollü görsel önizleme hazırlandı. Kullanıcı görsel kabulü geçti. [Teknik rapor](M4_10_A_Settings_UI_Audit_Visual_Design.md) |
| M4.10-B — Runtime Integration | Dört canlı erişim yolu bağlandı. Desteklenen çözünürlükler, ekran modu, VSync/FPS Limit ve üç ses ayarı uygulamaya bağlandı. Gerçek zamana dayalı 15 saniyelik ekran onayı, Pause cihaz sahipliği ve önceki menü odağı korundu. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_10_B_Settings_Runtime_Integration.md) |
| M4.10-C — Persistence & Startup Restoration | Yedi tercih yerel, sürümlü JSON kayıtlarına yazılır ve oyun başlarken uygulanır. Onay bekleyen ekran değişikliği kabul edilmiş Display kaydına yazılmaz. Eksik, bozuk veya artık desteklenmeyen değerler güvenli değerlerle karşılanır. Kullanıcı manuel kabulü geçti. [Teknik rapor](M4_10_C_Settings_Persistence.md) |

Oyun ayarları `Application.persistentDataPath/Settings/settings.json` altında tutulur. Çözünürlük ve ekran modu **Keep Changes** ile kabul edilir. Revert, zaman aşımı ve onay sırasında kapanma önceki kabul edilen ekran durumunu korur. Apply, grafik ve ses tercihlerini kaydeder. VSync etkinken FPS Limit tercihi saklanır. Reset to Defaults mevcut geçerli çözünürlüğü korur ve ekran modu değişirse aynı onay akışından geçer. Ayar kaydı Campaign ilerlemesinden bağımsızdır.

## Önceki doğrulama sonuçları

Sonuçlar ilgili aşamalarda çalıştırılan doğrulamalara aittir. M4.10-D kapsamında Unity testleri veya Windows build yeniden çalıştırılmadı.

| Aşama | Kayıtlı doğrulama |
| --- | --- |
| A | Altı Game View durumu 1280 × 720, 1920 × 1080 ve 2560 × 1440 çözünürlüklerde incelendi. **18 yerleşim kontrolünde** metin taşması, kırpılma veya ekran dışına çıkan UI görülmedi. Simüle klavyeyle gezinme, ses taslağı ve önizlemenin oyun ayarlarına dokunmadığı doğrulandı. |
| B | **EditMode 4/4**, **PlayMode 6/6**. Dört giriş yolu, Pause kilidi ve cihaz ayrımı, gerçek zamanlı onay, VSync/FPS ve mixer parametreleri doğrulandı. Windows x64 Development Build başarılıydı. Gerçek Windows Player'da 1280 × 720 Windowed, 1920 × 1080 Borderless ve Exclusive Fullscreen doğrulandı. 30 FPS sınırı **30,0 FPS** ölçüldü. Main Menu ve gerçek Pause akışlarından yedi Game View kaydı alındı. |
| C | **EditMode 8/8**, **PlayMode 7/7**. Ayar dosyası geri yükleme, eksik/bozuk kayıt, desteklenmeyen çözünürlük, ekran onayı, Reset ve sahne geçişi testleri geçti. Windows x64 Development Build başarılıydı. Dört ayrı gerçek Windows Player sürecinde kabul edilmiş ayarlar, onay beklerken kapatılan süreçten sonra geri dönüş ve Reset sonrası yeniden açılış doğrulandı. Uygulanan değerler Settings ekranıyla eşleşti. |

Önceki Editor görsel doğrulama kopyalarındaki Unity Search indeksleme kaydı ve kapanıştaki `JobTempAlloc` uyarısı A ve B raporlarında kayıtlıdır. Kapanışta Git diff incelendi. Settings kapsamındaki ve yeniden kullanılan 20 Unity dosya ve klasörünün .meta eşleşmeleri ile GUID benzersizliği doğrulandı.

## Açık revizyonlar ve QA

- **Music ve SFX işitsel kabulü** — Mixer parametreleri, bağımsız ses seviyeleri ve %0 kaynak susturma doğrulandı. İşitsel kabul, müzik ve gameplay ses efektleri üretildikten sonra yapılacak.
- **REV-001** — Mining Camp doğal temeli. [Zorunlu revizyonlar](M3_4_Required_Revisions.md)
- **REV-002** — Normal ve hasarlı arazide bina yerleşim verimliliği. [Zorunlu revizyonlar](M3_4_Required_Revisions.md)
- **REV-004** — Kalıcı font seçimi için kullanıcı kararı bekleniyor. [Font karşılaştırması](REV_004_A_Typography_Font_Comparison.md)
- **REV-005** — Battle Preparation görsel ve etkileşim revizyonu. Nihai görsel kabul ilk sürüm öncesi zorunlu. [Geçici kabul](M4_8_C4_Battle_Preparation_Provisional_Acceptance.md)
- **Fiziksel gamepad kabulü** — Klavye + gamepad ve iki ayrı fiziksel gamepad. Kayıtlı testlerde simüle cihazlar kullanıldı. [Cihaz QA](M4_8_C1_Local_PvP_Input_Device_Separation.md)
- **İki bilgisayarlı Steam kabulü** — Canlı Steam oturumu doğrulaması bekliyor. [Steam QA](PendingMultiplayerAcceptance.md)
- **Campaign Replay zaman aşımı** — Önceden kayıtlı ayrı senaryo açık. [Karşılaştırmalı doğrulama](M4_8_C1_Local_PvP_Input_Device_Separation.md)

## Geliştirme sırası

**M4.13 — Enemy AI** sıradaki aktif geliştirme olarak kaydedildi. M4.9 Multiplayer UI ve M4.11 Credits UI ertelendi. Milestone numaraları korundu. [Geliştirme yol haritası](../Development_Roadmap.md)
