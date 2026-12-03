# M2 Finalization · Görev 07 · Bütünleşik gameplay kabulü

3 Aralık 2026 · Unity 6000.3.26f1

Görev 01–06B raporları ve açık E1–E3/06B kabul kayıtları incelendi. Projenin güncel çalışma ağacıyla Unity’de tüm EditMode ve PlayMode testleri çalıştırıldı.

## Regresyon sonuçları

| Paket | Geçti | Başarısız | Atlandı |
| --- | ---: | ---: | ---: |
| EditMode | 59/59 | 0 | 0 |
| PlayMode | 55/55 | 0 | 0 |
| Toplam | 114/114 | 0 | 0 |

06-B'nin ilk birleşik koşusunda maç açılış servisi olmayan teknik sahnede sonuç denetleyicisi hata veriyordu. Mevcut düzeltme tam koşuda doğrulandı ve `TechnicalHostStillSpawnsOneOwnedBlueZeppelin` geçti. Görev 07'de yeni test hatası veya gameplay kodu değişikliği olmadı. NUnit kayıtları `.utmp/CProject/Task07EditMode.xml` ve `.utmp/CProject/Task07PlayMode.xml`.

| Alan | Birleşik otomatik kapsam |
| --- | --- |
| Hazırlık ve yönlendirme | Steam lobi protokolü, FishNet kimlik ve üyelik kontrolleri, menüler, additive yükleme ve temizleme, Choose Army, kart kilidi ve Campaign ödülü |
| Zeppelin ve bina | Çift klavye ve context işlemleri, Shop, tek tahsilat, taşıma ve geçerli yerleştirme, satış ve tek iade, inşa süresi, HP/bölge büyümesi, footprint ve maden rezervasyonu |
| Territory ve ekonomi | Birleşik sınır sunumu, contested reddi, ayrı bakiyeler, gemi ve maden üretimi, yıkım sonrası kayıtların boşalması |
| Savaş | Top yönü/yörüngesi, doğrudan isabet, sweep, üç seviye ve kalkan katmanları, aktif kalkan upgrade, ayrı mermi duraklamaları, E1 checksum/sıra ve E2/E3 düşüş/yıkım |
| Sonuç ve sunum | Contextual HP ve balon yasağı, Victory/Defeat/Draw, Replay/Retry, Main Menu, yerel online Pause, normal maçta kapalı debug |

## Offline modlar

| Mod | Gerçek MainMenu → additive Level_01 akışı |
| --- | --- |
| Campaign | `SoloModesPlayThroughMainMenuWithOneHuman` ile insan komutları, ekonomi ve oynanış. Ayrı sonuç testinde Retry ve temiz başlangıç. |
| Battle vs AI | Aynı tek oyunculu gerçek menü ve oynanış akışı. Düşman AI savaş davranışı henüz geliştirilmedi. |
| Local PvP | İki oyuncu, Balloon/Mine/Cannon/Shield satın alma ve yerleştirme, satış/inşa, gerçek top isabetleriyle maç sonucu ve Replay. |

Üç modun additive akışı Unity PlayMode'da geçti. Windows oyuncusunda ayrıca Campaign başlangıcı, sahne, başlangıç HUD'u ve pasif altın artışı gözlendi.

## Multiplayer matrisi

| Ortam | Sonuç | Doğrulanan kapsam |
| --- | --- | --- |
| Tek host, gerçek Steam/FishySteamworks | Geçti | Özel lobi oluşturma/ayrılma/yeniden oluşturma, yerel kimlik doğrulaması, FishNet additive sahne üyeliği, teknik sahnede sahipli Blue zeplin. Eksik koltukta oyun başlatma, hasar ve altın harcama engeli. Online Pause yerel girdi kapısını değiştirdi ve global zaman ölçeğini korudu. |
| Ayrı yerel FishNet istemcisi | Geçti | Kurulu Tugboat ile gerçek loopback bağlantısında sıralı komut, yön/tutma, HUD, kalkan teması ve sonuç mesajı alışverişi. Aynı anda gelen ayrı kalkan duraklamaları ve eski/yinelenen girişler izole testlerde doğrulandı. |
| Paylaşılan simülasyon ve replikalar | Geçti | Ekonomi, inşa, satış, savaş/katman, terrain sıralaması, bağımlı bina pozu, terminal yıkım ve yeniden başlatma offline/izole testlerle doğrulandı. |
| İki Steam hesabı, iki bilgisayar | Bekliyor | İki zeplinin birlikte sahipliği, standart klavye, gerçek uzak gameplay senkronizasyonu, Pause açıkken rakibin oynayabilmesi ve iki uçlu ayrılma/yeniden maç kabulü. |

## Windows x64 Development

**Başarılı. 0 hata ve 3 uyarı.** Mevcut `Windows_Gameplay` profili, `MainMenu` ve `Level_01` sahneleriyle kullanıldı. Unity'nin saydığı üç uyarı FishNet'te bir erişilemez kod (`CS0162`, Tugboat CommonSocket) ve iki kullanılmayan alan (`CS0414`, ObserverManager ve NetworkObject) uyarısıdır.

- Çıktı `Builds/WindowsGameplay_M2_Final/Untitled Pirate Game.exe`. Build kimliği `58e4f8ed0c11452db40ac4f20b246c6a`. EXE SHA-256 `B7CCA8B82003185F22644D0EE1C23B3640DE1B996802D4F5D0501E287011AFA6`.
- Gerçek oyuncuda başlık ve ana menü açıldı. Campaign → First Voyage → Fight → diyalog → Level_01 tamamlandı. İlk HUD 100 altın ve +60/min gösterdi. Pasif altın artışı izlendi. Standalone logu Steam API başlangıcını, Campaign modunu, 800×352 terrain maskesini ve pencere kapatıldıktan sonra Steam API temiz kapanışını kaydetti.
- Varsayılan komut satırında debug kapalıydı. Sahnede geliştirme binası görünmedi ve normal sol tıklamada terrain değişmedi. Eski kısayolların kapalı olduğu birleşik PlayMode'da doğrulandı. Standalone otomasyonunda klavye adımı için girişin Unity'ye ulaştığı ayrıca doğrulanamadı.
- EditMode’da ağ prefab referansları ve kayıtları çözüldü. Unity build varlık listesinde `NetworkZeppelinBlue.prefab` ve `NetworkZeppelinRed.prefab` bulunuyor. Bu çıktı Development oyuncusudur. Kayıtlar `.utmp/Task07Build.log` ve `.utmp/Task07Standalone.log`.

## İki bilgisayarda Steam 1v1 kabulü · Bekliyor

İki fiziksel bilgisayarda iki farklı Steam hesabıyla oturum açın. İki uçta da aynı Development çıktı kopyasını ve aynı ağ protokolünü (**3**) kullanın. EXE ve `Untitled Pirate Game_Data` klasörü birlikte kopyalanmalı. Ana menüden **Multiplayer → Create Private Lobby → Invite Friend** yolunu kullanın. Kutuları her iki yönde tekrar etmek için ikinci maçta host/guest rollerini değiştirin.

| İşlem | Host beklenen | Konuk beklenen | Geçme ölçütü ve hata kanıtı |
| --- | --- | --- | --- |
| Hazırlık, sahiplik ve kontrol | Tek Ready ile Start engellenir. Loadout değişince Ready düşer. İki Ready ile harita bir kez yüklenir. | Davetle aynı lobi ve sahneye girer. WASD, Space, X ve sol Shift yalnız kendi zeplininde çalışır. | İki eşleşen oyuncu/sahip, tek sahne, doğru kartlar. Sorunda lobi protokolü, Ready/sahiplik ve FishNet sahne satırlarını alın. |
| Shop, ekonomi ve inşa | Her iki oturum için tek tahsilat, geçerli node/occupancy ve 1 HP’den inşa belirler. | Kendi bakiye ve komutlarını, rakibin taşımasını ve inşasını görür. Rakibin özel mağazası ve node’ları gizli kalır. | Tek Space tek satın alma. Boş/yetersiz/contested işlem altın düşürmez. Sorunda oyuncu, slot, altın önce/sonra, bina ID ve pozisyonunu kaydedin. |
| Satış, kule ve kalkan | Kısa tutuşu/menzil kaybını iptal eder. Geçerli satış bir kez iade verir. Cannon/Shield upgrade ve bekleme kuralları çalışır. | Aynı yıkımı, cooldown ve ayrı kalkan temaslarını görür. Rakip kuleyi yok edince zeplin ayrılır. | Her seviye geçişi ayrı duraklar. Aktif Shield upgrade yalnız bir yeni iç katman ekler. Sorunda atış seviyesi, katman sırası, süre, HP/altın ve iki ekran kaydını ekleyin. |
| Arazi, düşüş ve yıkım | Gerçek top kesimlerini sıralar. Bağlı parçaya güvenli iniş ve ayrık parçaya terminal yıkım üretir. | Terrain güncellemesini önce, hareket ve terminal durumu sonra görür. | `[Terrain E1]` maç/sıra/revizyon/checksum ile `[Building E3]` ID/neden/son poz eşleşmeli. Her iki logu olayın öncesi ve sonrasıyla alın. |
| Sonuç ve yerel Pause | Konuğun menüsü host simülasyonunu durdurmaz. Gemi ölünce sonuç bir kez kesinleşir ve oyun durur. | Menü açıkken kendi girdisi kesilir. Victory/Defeat doğru perspektifte görünür. | Her iki takım galibiyetini deneyin. Mümkün olursa aynı değerlendirme adımındaki iki ölümle Draw doğrulayın. Sorunda son HP, sonuç ekranı, alan ve zaman bilgilerini saklayın. |
| Bağlantı ve yeni maç | Yüklemede ve oyunda konuğu ayırın, Multiplayer ekranına ve yeni lobiye dönün. | Sonraki turda host ayrılınca bağlantı mesajıyla menüye dönün. | Yeni maçta varsayılan HP/altın/terrain, yeni maç ID, temiz binalar, mermiler ve sonuç. Sorunda bağlantı durumu, menü mesajı ve son sahne olaylarını alın. |

**Shield Tower erişimi.** Bu sürümde Campaign ilerlemesi `CampaignPreviewProgress` içinde oturum belleğinde tutuluyor. Oynanabilir bölüm Level 01 ile sınırlı. EditMode testi izole nesnede art arda iki uygun Campaign galibiyeti kaydediyor ve gerçek kart doğrulamasından geçiyor. Windows’ta Shield’e bağlı 1v1 adımları için ayrı QA kopyasında oturum başında aynı geçerli iki sonuç `RecordResult` ile yüklenmeli ve aynı QA çıktısı iki uçta kullanılmalı. Bu koşu ayrıca kayıt altına alınmalı. Normal çıktıdaki kart kilidi ve doğrulaması geçerli kalır.

Bir hata olduğunda her iki uçta exe SHA-256, UTC saat, lobi/maç kimliği, kullanılan takım ve adım numarasını kaydedin. `Player.log` varsayılan konumu `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Untitled Pirate Game\Player.log`. Her tekrar başında önceki logu ayrı adla saklayın.

## Teknik kapanış

M2 yerel ve otomatik teknik kabulü tamamlandı. Uzak Steam 1v1 kabulü açık. Oynanabilir Level 02, kalıcı Campaign profili, güvenilir ilerleme doğrulaması ve Enemy AI mevcut kapsamın dışında. E1 terrain checksum uyuşmazlığında güvenli çıkış var, maç içi toparlanma ve yeniden bağlantı yok.

[Önceki 06-B kanıtları](M2_Task06B_MultiplayerIntegration_Report.md) · [Bekleyen multiplayer kabul kayıtları](PendingMultiplayerAcceptance.md)
