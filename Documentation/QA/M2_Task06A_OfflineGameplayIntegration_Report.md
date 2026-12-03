# M2 Finalization — Görev 06-A · Offline Gameplay Integration

## Kök neden ve çözüm

`MainMenu` gerçek maç açılırken yüklü kalıyor ve `Level_01` additive yükleniyor. Yerleştirme, kule etkileşimi, ekonomi, CombatTarget hitbox’ları, mermi ve runtime bina desteği `Application.isEditor`, tek yüklü sahne ve aktif sahne kontrollerinin farklı birleşimlerine bağlıydı. İki sahneyle bu kontroller başarısız oluyordu. Zeppelin’in mevcut giriş yolu bu kontrollere bağlı olmadığı için hareket edebiliyordu. Ayrıca seçilen kartlar `BattleLaunchContext` içinde taşınsa bile yerleştirme denetleyicisi sahnedeki prototip slotlarını okuyordu.

`BattleSessionBootstrap` artık gameplay iznini sahneye ve o sahnenin aktif offline maç bağlamına bağlıyor. Sahne nesneleri yüklenirken hitbox kurulumu yapılabiliyor. Simülasyon, geçerli oturum etkinleşince başlıyor ve duraklatma, maç sonucu veya sahne kapanışında duruyor. Local PvP iki takımdan giriş kabul ediyor. Campaign ve Battle vs AI yalnızca insan oyuncunun takımından giriş kabul ederken iki tarafın ekonomi, territory ve gemi bileşenleri kuruluyor. Editor’de doğrudan açılan tek sahneli `Level_01`, geliştirme slotlarıyla çalışabiliyor. Normal offline oturum yolu Editor koşulu taşımıyor ve Steam kimlik doğrulamasına bağlı değil.

Savaş HUD’unda odaklı kalan Pause düğmesinin kırmızı oyuncunun Enter girişini de aldığı görüldü. Offline savaş sırasında EventSystem’in menü gezinmesi kapalı. Pause ve sonuç ekranları gezinmeyi geri alıyor. Duraklatmadan çıkış komutu aynı karede gameplay eylemi tetiklemiyor.

İlk tek-host regresyonunda sahne bootstrap’ının erken çalışması nedeniyle E1 senkronizasyonu aktif araziyi bulamadı ve güvenli çıkışı tetikledi. E1 bağlantısı, sahne nesneleri etkinleştikten sonra bootstrap’ın `Start` adımına taşındı. Terrain doğrulama protokolü aynı kaldı.

## Loadout ve lifecycle

- Beş pozisyon, kilitli Slot 1, boş slotun satın alınamaması ve yinelenen kartın reddi offline bağlamda doğrulanıyor. Yerleştirme denetleyicileri eşleşen takımın doğrulanmış kartlarını sahnedeki mevcut prefab, maliyet ve placement ayarlarına bağlıyor.
- Shield Tower için Level 02 zaferi aranıyor. Kırmızı oyuncunun hazırlık ekranı da aynı ilerleme kuralını kullanıyor. Level 01 düşman dizilimi kodda bölümün bağımsız başlangıç dizilimi olarak tanımlı. Online loadout kodlaması ve lobby protokolü korunuyor.
- Replay/Retry mevcut `BattleLaunchService` üzerinden aynı yapılandırmayla yeni bir `Level_01` instance’ı açıyor. Menüye dönüşte eski sahne ve ona bağlı gameplay bileşenleri kaldırılıyor. Testlerde yeni gemi HP’si, altın, terrain checksum, boş runtime kayıtları ve altın kaynağı doluluğunun temizlenmesi kontrol edildi.
- Ayarlı değerler varlıklar üzerinden korunuyor. Territory yarıçapları 2.75 / 2.25 / 1.50, grid aralığı 1, Shield Tower satın alma bedeli 45. Cannon ve Shield seviye verileri, mermi temas kuralları, bağlı terrain component’ine güvenli iniş ve debug izni korunuyor.

## Dosyalar

| Konum | Değişiklik |
| --- | --- |
| `Assets/Gameplay/Scripts/Core/` | `BattleSessionBootstrap.cs`, `BattleLaunchContext.cs`, `BattleLaunchService.cs`, `BattleFieldHud.cs` |
| `Assets/Gameplay/Scripts/Buildings/` | `BalloonPlacementController.cs`, `BuildingPlacementController.cs`, `BuildingActor.cs`, `BuildingSupport.cs`, `ZeppelinTowerController.cs`, `CannonTower.cs`, `CannonProjectile.cs`, `ShieldTower.cs`, `Upgrades/BuildingUpgrade.cs` |
| `Assets/Gameplay/Scripts/Combat/` | `CombatHealth.cs`, `CombatTarget.cs` |
| `Assets/Gameplay/Scripts/Economy/` ve `Terrain/` | `GoldEconomy.cs`, `MiningCamp.cs`, `DestructibleTerrain.cs` |
| `Assets/UI/Runtime/` | `ScreenRouter.cs` |
| `Assets/UI/Tests/` | Mevcut `EditMode/BattleConfigurationTests.cs` genişletildi. `PlayMode/OfflineMatchIntegrationTests.cs` ve meta dosyası eklendi. |

Görev 06-A’da sahne ve prefab asset’leri düzenlenmedi. Çalışma ağacında bulunan Görev 04 sonuç ekranı ve ilgili önceki değişiklikler korundu.

## Doğrulama

MainMenu PlayMode testleri mevcut ekran düğmelerini çalıştırdı. Steam’i kapatıp normal additive yükleme akışını başlattı. Gameplay adımlarında Unity Input System üzerinden tuş girdileri gönderdiler. Testler, atış mesafesini ve yakınlık koşullarını tekrarlanabilir kılmak için bazı mevcut sahne nesnelerini konumlandırdı. Yeni testlerde hasar HP’ye doğrudan yazılmadı ve hedef prefab’ları test tarafından oluşturulmadı.

| Akış | PlayMode’da doğrulanan davranış |
| --- | --- |
| Campaign | MainMenu ve diyalogdan additive açılış. Yalnız Mavi insan girdisine yanıt verdi. Boş slot altın harcatmadı. Düşman başlangıç dizilimi, iki tarafın pasif geliri, Cannon alımı, yerleştirme, dock, ateş ve otomatik undock doğrulandı. |
| Battle vs AI | MainMenu ve hazırlıktan additive açılış. Zorluk bağlama taşındı. Yalnız Mavi insan girdisine yanıt verdi. Her iki takımın gemi hitbox’ı ve pasif geliri, Mavi’nin Cannon alımı, yerleştirme ve kule kullanımı doğrulandı. |
| Local PvP | Bağımsız hareket ve loadout. Pause ve Enter ayrımı. Gerçek tuşlarla Territory Balloon, Mining Camp ve Cannon alımı/yerleştirme, 5 altın maden ödemesi ve geçerli unlock ile Kırmızı Shield Tower alımı/yerleştirme. Nişan ve yörünge, gerçek mermiyle kalkan katmanı kırma, aktif kalkan upgrade’i, doğrudan bina ve gemi hasarı, arazi maskesi değişikliği, altı gerçek gemi isabetinden Victory, Replay ve Main Menu dönüşü doğrulandı. |
| Doğrudan Level_01 | Editor prototipinde gerçek projectile ile sonuç, gerçek top yerleştirme, terrain support, güvenli iniş ve footprint temizliği odaklı test edildi. |
| Online PvP | Tek-host Steam/FishySteamworks başlatma, lobby doğrulaması, FishNet sahne üyeliği, E1 doğrulaması tamamlanmadan arazi değişikliğinin reddi, E3 mesajının host-local serileştirilmesi ve güvenli çıkış geçti. İkinci koltuk ve uzaktan senkronizasyon açık. |

- Unity 6000.3.26f1 derlemesi başarılı. EditMode **11/11**. İlk birleşik PlayMode turu **12/13**. Yukarıda açıklanan E1 bootstrap sıralaması düzeltildikten sonra dört offline girdi senaryosu ve tek-host regresyonu yeniden çalıştırıldı, **5/5** geçti. Atlanan test yok.
- Windows player oluşturulmadı. Geniş Görev 03 paketi ve iki bilgisayarlı Steam kabulü çalıştırılmadı.

## Açık işler ve kısa manuel kabul

- Campaign Level 02 ve Enemy AI henüz mevcut değil. Shield yetkisi otomatik testte yalnız bellekte oluşturulan geçerli Level 01 ve Level 02 galibiyetleriyle doğrulandı. Kullanıcı kayıtlarına ilerleme yazılmadı. Campaign ve Battle vs AI için bireysel sonuç/Retry otomasyonu mevcut. Bu iki modda gerçek top atışlarıyla gemi yok etme ve uçtan uca sonuç kabulü manuel olarak açık.
- Level_01 HUD’daki ekonomi/HP gösterimi ve menüden gameplay komutları Görev 05 entegrasyonuna açık. Dünya üzerindeki etkileşim ve cooldown göstergelerinin görsel kabulü manuel. Combat, ekonomi, yerleştirme ve sonuçların ağ üzerinden yetkilendirilmesi ve aktarımı 06-B kapsamına bırakıldı.
- MainMenu’den üç offline modu ayrı açın. Campaign ve Battle vs AI’da Mavi ile geminin yanından satın alın, geçerli node’a yerleştirin ve kuleyi kullanın. Kırmızının klavye ile hareket, satın alma ve kule komutlarını almaması gerekir.
- Local PvP’de Mavi için WASD, 1–5, Space, E ve Sol Shift. Kırmızı için yön tuşları, NumPad 1–5, Enter, Sağ Ctrl ve Sağ Shift. Karşılıklı gemileri ve kuleleri doğal konumlarıyla kullanarak kalkanı kırın, bina ve terrain isabetlerini ayırın ve gerçek gemi imhasıyla maçı bitirin. Shield için kalıcı ilerlemeyi değiştirmeden ilgili PlayMode senaryosunu çalıştırabilirsiniz. Pause’dan Enter ile dönüşte satın alma yapılmadığını ve Replay sonrası aynı loadout ile temiz maç açıldığını kontrol edin.
