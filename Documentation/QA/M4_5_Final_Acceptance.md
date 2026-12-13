# M4.5 — Pause Menu Final Acceptance

13 Aralık 2026. Kullanıcı M4.5-A görsel tasarımına ve M4.5-B/C birleşik Campaign akışına manuel kabul verdi. M4.5-D/E kapsamında mevcut doğrulama kanıtları incelendi ve M4.5-A–E tamamlandı. Sıradaki aşama **M4.6 — Victory & Defeat UI**.

## Kabul edilen Campaign akışı

Pause, gerçek First Voyage sahnesi üzerinde lacivert karartma, Pirata One **PAUSED** başlığı ve Nunito metinli beş ortak Primary Menu Button ile açılır. Altın vurgu klavye odağını gösterir. Escape menüyü açar ve kapatır. W/S ve yukarı/aşağı ile gezinilir, Space veya Enter ile seçim yapılır. Resume varsayılan odaktır. Fare etkileşimi kapalıdır.

| Seçenek | Davranış |
| --- | --- |
| Resume | Mevcut savaş durumu ile devam eder. Onay ve yön girdileri bırakılana kadar oynanış girdisi açılmaz. |
| Restart | Aynı bölümü yeni maçla yükler. Versus → Dialogue → Objective yeniden oynatılır. Card Selection atlanır ve Territory Balloon, Mining Camp, Cannon Tower otomatik donatılır. |
| Settings | Mevcut Settings ekranını açar. Escape veya Back, maç duraklatılmışken Settings seçili Pause Menu’ye döner. |
| Return to Campaign | Doğrudan Campaign World Map’e döner. First Voyage tekrar erişilebilir. |
| Main Menu | Mevcut ana menüye doğrudan döner ve TitleScreen bypass akışını korur. |

Restart ve iki dönüş ortak Confirmation Dialog kullanır. Varsayılan seçim No’dur. Escape veya No önceki Pause seçimine döner. Yes sonrası sahne geçişi bir kez çalışır. Geçici pause ve girdi durumları temizlenir. Tamamlanmamış deneme zafer kaydı oluşturmaz ve oturumluk yıldızlar ile bölüm ilerlemesi korunur. Kalıcı Campaign kaydı açık geliştirme maddesidir.

## Duraklatma ve doğrulama

Mevcut Campaign duraklatma bağlantısı Air Tender kontrolünü, altın üretimini, aktif maç süresini ve Speed sayacını durdurur. Fizik adımları ve uçan top mermileri bekler. Docking ve bina taşıma durumu korunur. Resume fizik ve maç süresini devam ettirir. Yarım kalan Hold to Sell için yeni X basışı gerekir. Resume onayı satın alma veya ateşleme tetiklemez.

| Önceki koşu | Sonuç ve kanıt |
| --- | --- |
| M4.5-A | Odaklı PlayMode **1/1**. Dört buton durumu, 1280 × 720, 1920 × 1080 ve 2560 × 1440 yerleşimi, Pause/Resume. [Görsel tasarım raporu](M4_5_A_Pause_Menu_Visual_Design.md) |
| M4.5-B/C | Odaklı PlayMode **3/3**. Gerçek Campaign_01 menü, onay ve geçiş akışı, docking ve taşıma, uçan mermi, Hold to Sell, Competitive_01 yerel PvP Pause. Son Campaign girdi koruması tekrarı **1/1**. Beklenmeyen çalışma zamanı exception sayısı **0**. [Entegrasyon raporu](M4_5_BC_Pause_Menu_Integration_Confirmation.md) |
| Kullanıcı manuel kabulü | **Başarılı.** M4.5-A–C kabul edildi. |

Önceki birleşik koşu kapanış kapsamını karşıladığı için bu aşamada yeni Unity testi çalıştırılmadı. Çalışma ağacındaki kod, sahne ve prefablar doğrulama girdileriyle, Unity `.meta` dosyaları ve prefab referanslarıyla karşılaştırıldı. [M4.4 kapanışı](M4_4_Final_Acceptance.md)

## Açık geliştirmeler

- Victory & Defeat UI, ertelenmiş Building Card Design, Settings ve Credits nihai tasarımları, Skirmish UI ve nihai Skirmish Pause entegrasyonu, Multiplayer UI ve Pause tasarımı.
- Campaign_01 Tutorial, Enemy AI, gameplay ve challenge dengesi, kalıcı Campaign progression ve save sistemi, Campaign_02–10 içerikleri.
- Competitive_01 yerel PvP mevcut Pause davranışını korudu. Canlı Steam testi yapılmadı. Canlı maçta yerel menü ve simülasyon davranışının doğrulaması ile gerçek iki bilgisayarlı Steam kabulü açık. [Steam kabul listesi](PendingMultiplayerAcceptance.md)
- REV-001 Mining Camp doğal temel görünümü ve REV-002 normal ve hasarlı arazide bina yerleşim verimliliği açık. [Zorunlu teknik revizyonlar](M3_4_Required_Revisions.md)
- İlk sürüm sonrasında kaptan kimlikleri, karakter konseptleri, artwork ve portreler, Versus gemilerinin karakterlerle değiştirilmesi ve Story Dialogue’da karşılıklı karakterler ile konuşmacının tarafında açılan diyalog kutuları zorunlu kalır. [İlk sürüm sonrası revizyonlar](Post_Release_Required_Revisions.md)
