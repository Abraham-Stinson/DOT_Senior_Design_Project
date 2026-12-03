# Görev 06-B · Multiplayer gameplay entegrasyonu

3 Aralık 2026 · Unity 6000.3.26f1

## Mimari ve maç akışı

Özel Steam daveti, mevcut Steam kimlik doğrulaması, FishySteamworks taşıyıcısı, FishNet bağlantı ve sahne üyeliği ile MainMenu → Lobby → additive Level_01 akışı kullanılıyor. `BattleRoom` sunucuda iki koltuğu belirliyor, yüklemeyi iki Ready onayından sonra başlatıyor ve iki sahne üyeliği tamamlandığında mevcut ağ zeplinlerini sahiplerine spawn ediyor. Oynanış izni, zeplinlerin bağlanması ve E1 başlangıç terrain checksum onayını da bekliyor. Oyun protokolü **3** oldu. Yeni hazırlık ve oynanış mesajları nedeniyle her iki uçta da aynı sürüm gerekli.

Loadout her oyuncu için ayrı doğrulanıyor. İlk slot zorunlu Territory Balloon. Başlangıç kartlarıyla üç dolu slot, doğrulanmış Level 02 ilerleme beyanıyla Shield Tower dahil dört dolu slot Ready için yeterli. Yinelenen kart, geçersiz slot ve kilitli Shield reddediliyor. Dizilim veya ilerleme beyanı değişince Ready geçersiz oluyor. Host, onaylanan kart kimliğini yerel katalogdan prefab ve maliyetle eşliyor. Editor kart açma ayarı online erişimi etkilemiyor.

## Yetki ve mesajlar

- **Girdi:** `BattleInputAction` güvenilir, sıralı tuş kenarıdır. `BattleInputHeld` sıralı ve güvenilmez yön/tutma örneğidir. Match ID, doğrulanmış FishNet bağlantısı, sahne üyeliği, zeplin sahipliği ve maç durumu denetlenir. Host girdisi aynı doğrulamayı kullanır. Tekrarlı kenarlar ve eski örnekler atılır. Satış süresi hostta ilerler ve kesilen tutma girdisi zaman aşımına uğrar. Her iki online koltuk WASD, Space, X, sol Shift ve Escape kullanır.
- **Ekonomi ve bina:** Host mevcut satın alma, carry, node ve placement doğrulamasını kendi konum ve terrain verisiyle çalıştırır. Territory, desteği, footprint, contested alan ve maden rezervasyonu mevcut kurallarla değerlendirilir. `BattleBuildingCreated` bina kimliğini, kart slotunu, sahibi ve kabul edilen konumu taşır. `BattleBuildingVisual` HP, seviye, inşa ilerlemesi, etkin yarıçap, yön, cooldown ve kalkan maskesini taşır. HP/seviye değişimi ve kalkan temaslarının güvenilir sürümü vardır. Düşüş ve terminal yıkım, satış ve hasar dahil, mevcut E2/E3 kimlik ve yaşam döngüsünü kullanır. E1 kesimleri sıra, revizyon ve checksum ile işlenir. Bağımlı poz ve sunum gerekli terrain sırasını bekler.
- **HUD ve etkileşim:** `BattleSeatView` konuğa kendi altın, gelir, mağaza, etkileşim ve satış ilerlemesini gönderir. `BattleMinePayment` coin efektini tetikler. `BattlePilotView` karşı tarafın taşıdığı kartı ve zeplin görünürlüğünü aktarır. Host karşı koltuğun özel HUD ve node önizlemelerini çizmez. Konuk yerleştirme ve nişan tahminini görsel amaçla kullanır. Territory dokusu gönderilmez, mevcut birleşik renderer eşitlenen kaynakları çizer.
- **Savaş:** Mevcut kuleler, `CombatHealth`, var olan top fiziği ve kalkan katmanları hostta çalışır. `BattleShotView` spawn, her ayrı kalkan duraklaması, isabet ve kaldırmayı güvenilir iletir. Uçuş örnekleri güvenilmez kanaldadır ve önceki temas revizyonuna ait örnekler atılır. Konuk mermiyi görsel olarak hareket ettirir. Aynı anda ulaşan kalkan olayları sıraya alınır, böylece önceki duraklama tamamlanmadan sonraki seviye gösterilmez. Ortak ayarlar top ve kalkan prefabları ile level verilerinden okunur.
- **Sonuç ve kapanış:** `BattleShipView` gemi HP’sini, `BattleOutcomeView` son HP ve tek kesin sonucu taşır. Kişisel Victory/Defeat veya Draw ekranı mevcut menü üzerinden açılır. İki geminin mevcut değerlendirme penceresinde ölmesi Draw üretir. Online sonuç Campaign ilerlemesine yazılmaz. Escape yerel Pause açar ve yerel girdiyi keser. Menü, sahipli zeplin sonradan bağlandığında da yerel girdiyi kapalı tutar. Bağlantı, terrain doğrulaması veya başlangıç hatasında oturum kapatılır ve Multiplayer ekranında hata görünür. Sonuç ekranındaki Main Menu ana menüye döner. Yeni online maç yeni lobi/oturum üzerinden açılır.

## Dosyalar

| Alan | Bu görevde eklenen veya değiştirilen dosyalar |
| --- | --- |
| Ağ | `OnlineBattle.cs`, `OnlineBattleMessages.cs` ve Unity meta dosyaları, `BattleRoom.cs`, `ZeppelinNetworkInput.cs`, `SteamNetworkSettings.cs`, `SteamNetworkSettings.asset` |
| Oturum ve UI | `BattleLaunchContext.cs`, `BattleLaunchService.cs`, `BattleMatch.cs`, `BattleSessionBootstrap.cs`, `BattleFieldHud.cs`, `BattlePresentation.cs`, `LobbyPresenter.cs`, `ScreenRouter.cs` |
| Ortak gameplay | `BuildingActor.cs`, `BuildingConstruction.cs`, `BuildingPlacementController.cs`, `BuildingSupport.cs`, `ZeppelinTowerController.cs`, `CannonTower.cs`, `CannonProjectile.cs`, `ShieldTower.cs`, `ShieldLayer.cs`, `BuildingUpgrade.cs`, `CombatHealth.cs`, `CombatTarget.cs`, `GoldEconomy.cs`, `MiningCamp.cs`, `DestructibleTerrain.cs`, `TerrainSync.cs` |
| Testler | `OnlineBattleTransportTests.cs` ve meta dosyası, `BattleConfigurationTests.cs`, `NetworkFoundationTests.cs`, `NavigationTests.cs` |

Task 05/05-B sahne, prefab ve sanat değişiklikleri çalışma ağacında zaten bulunuyordu. Bu görevde Unity scene/prefab varlığı, prefab GUID’i, ağ prefab kaydı veya paket sürümü düzenlenmedi.

## Doğrulama

| Kontrol | Sonuç | Kapsam |
| --- | --- | --- |
| Unity derlemesi | Başarılı | 6000.3.26f1 ile son odaklı PlayMode çalıştırması derlendi ve tamamlandı. |
| EditMode | 36/36 geçti | Oyun protokolü 3 uyumluluğu, koltuk bazlı Ready ve loadout, Campaign ödülü ve gameplay ayarları. |
| İlk birleşik PlayMode | 32/33 geçti | Offline Campaign, Battle vs AI ve Local PvP, paylaşılan terrain ve bina yaşam döngüsü, kalkan ve doğrudan isabet, tek-host Steam ve yerel FishNet taşıma. Teknik zeplin sahnesi başarısız oldu. |
| Sonuç/teknik sahne düzeltmesi | 6/6 geçti | Teknik zeplin sahipliği, gerçek sonuç ve Replay/Retry akışları, tek-host Steam. |
| Son odaklı PlayMode | 6/6 geçti | Tek-host Steam ve yerel Pause, ayrı FishNet istemcisi, tekrarlı/eski giriş, biriken kalkan temaslarının sırayla görünmesi, çevrimdışı kalkan matrisi ve gerçek Local PvP galibiyeti/Replay. |
| İki hesaplı Steam 1v1 | Bekliyor | Uzak komutların gerçek gameplay akışı ve iki ekrandaki eşitleme kabulü. |

Tek-host Steam testi gerçek FishySteamworks bağlantısı ve teknik sahne üyeliğini kullandı. Eksik koltukla gameplay başlamadı, hasar ve altın harcama engellendi, terrain maskesi korunarak oturum kapandı. Yerel taşıma testinde ayrı FishNet sunucusu ve Tugboat istemcisi gerçek loopback bağlantısında komut, yön/tutma, koltuk HUD’u, kalkan teması ve sonuç mesajlarını alışveriş etti. Geçen offline testler gerçek oyuncu komutlarıyla MainMenu üzerinden satın alma, inşa, satış, top atışı ile sonuç ve Replay akışlarını kapsadı.

Teknik zeplin sahnesinde yapılan ilk birleşik çalıştırma, maç açılış servisi bulunmayan teknik sahnenin sonuç dinleyicisi kurarken istisna ürettiğini gösterdi. `BattleMatch` artık online sonuç denetleyicisini yalnızca maç açılış servisi bulunan sunucuda başlatıyor. Teknik zeplin sahnesi ve gerçek maç sonuçları takip çalıştırmasında geçti.

## Sınırlar ve iki bilgisayarlı kabul

- Steam üzerinden iki ayrı hesapla gerçek 1v1 oynanış henüz gözlemlenmedi. Tugboat testi yerel mesaj taşıma ve serileştirme testidir. Steam davetini, iki zeplinin birlikte sahiplenilmesini veya uzaktaki satın alma, nişan, fizik ve görsel eşitlemeyi uçtan uca doğrulamaz.
- Campaign ilerlemesi yerel kayıt kaynaklıdır. Host kart içeriğini ve bildirilen seviye için erişimi doğrular. Değiştirilmiş bir istemcinin yerel ilerleme beyanını bağımsız doğrulayacak güvenilir sunucu kaydı yoktur.
- Terrain checksum ayrışması mevcut E1 güvenli kapanışını tetikler. Maç içi yeniden bağlanma, durum aktarımıyla toparlanma ve host migration kapsam dışıdır. Online Replay iki taraflı bir sözleşme olmadan gösterilmez.
- Windows build bu görev kapsamında üretilmedi. İki makineli kabul için aynı protokol 3 sürümü kullanılmalı. Mevcut Campaign kaydı korunmalı. Shield kontrolünde hâlihazırda açılmış profil veya geçici QA profili kullanılmalı.

[İki bilgisayarlı kabul adımları ve açık E1–E3 kayıtları](PendingMultiplayerAcceptance.md)
