# M2 Finalization — Görev 05 · Gameplay Presentation ve Choose Army

14 referansta görülen bağlamsal komut, gemiye bağlı mağaza, iki ayrı kart onayı ve birleşik territory hiyerarşisi projenin kendi placeholder’larıyla uyarlandı. Son Unity karşılaştırmasındaki boş HUD, sürekli HP çubukları ve ada ile deniz üzerine binen daireler ayrı ayrı ele alındı. [Cannon Brawl resmî referansı](https://store.steampowered.com/app/230860/Cannon_Brawl)

## Oyuncu akışı

- Tek komut önceliği Cancel/Sell → Upgrade → Context Action. Mevcut durum Space veya Enter'ı DOCK, BUY, PLACE, FIRE ya da USE işlemine yönlendirir. Bir basış bir işlem tüketir. X veya Backspace ile ayrılma, taşıma iptali veya odaklı tamamlanmış binanın satışı yapılır. Sol/Sağ Shift ilgili takımın upgrade komutudur.
- Gemiye bağlanınca Zeppelin görünür ve hareket durur. A/D veya sol/sağ oklar beş kart arasında geçer. Gerçek harcama carry durumunu açar. Sahadaki node’lar uygun kart, territory, footprint ve terrain geçerliliğinden üretilir. Esc mevcut Pause ekranını açar.
- Choose Army mevcut hazırlık panellerinde beş slotu, kart havuzunu ve harita önizlemesini içerir. Level 02 zaferi öncesinde üç, sonrasında dört gerçek kart yeterlidir. Local PvP’de P1 ve P2 ayrı onay verir. İlk sıradaki Territory Balloon sabittir. Online lobby mevcut Ready protokolünü kullanır.
- `Tools → Gameplay → Unlock All Implemented Cards` Editor oturumu içinde geçici erişim sağlar. Erişim offline hazırlık ve maç bağlamında geçerlidir. Bu seçenekle açılan Campaign maçları ilerleme ödülü üretmez.

## Gameplay ve sunum

| Alan | Uygulama |
| --- | --- |
| İnşa | Footprint ve varsa maden işgali yerleştirmede rezerve edilir. İnşa 1 HP ve sıfır territory ile başlar. Tür başına Inspector süresi 1,5 saniye. İnşa boyunca yalnızca kazanılan HP eklenir ve alınan hasar korunur. Tamamlanana kadar kule ve maden üretimi kapalıdır. Mevcut arazi desteği ve ölüm akışı sürer. |
| Satış | Tamamlanmış dost binada X/Backspace 1,5 saniye tutulur. Hedef değişirse, menzil kaybolursa, tuş bırakılırsa veya maç biterse ilerleme sıfırlanır. Ortak lifecycle `Sold` sebebiyle cleanup yapar. Satın alma ve ödenmiş upgrade tutarının Inspector’daki %50 oranı aşağı yuvarlanarak bir kez iade edilir. |
| Territory | Takım başına bir raster maske ve iki kenar mesafesi geçişi kullanılır. İç kesişim çizgisi oluşmaz. Maskeler hareket, radius ve kaynak listesi değişince yenilenir. Sprite sırası −12, deniz −10, terrain 0. Buildable coverage ve Contested kuralı mevcut TerritorySystem’de kalır. |
| Ekonomi | Tekli modda bir, Local PvP’de iki köşe göstergesi. Ship ve aktif Mining Camp ayarından gerçek Gold/min okunur. Altın ödeme anında harcanabilir. Maden ödemeleri tekrar kullanılan coin görsellerini ilgili keseye gönderir. |
| Dünya göstergeleri | Yakınlık, kontrol, inşa veya hasar sırasında segmentli HP ve seviye göstergesi. Varsayılan kritik eşik 5 HP, Inspector’dan ayarlanabilir. Kısa alev, duman, toz ve parıltı yalnızca görseldir. Mine sparkle yalnız serbest ve tek takım territory’sindeki kaynakta görünür. Kule sayaçları gerçek kalan cooldown ve başlangıç süresine bağlıdır. |

`BuildingCards.asset` gerçek maç mağazası ve Choose Army için ortak fiyat, prefab ve ikon kaynağıdır. Kule HP, hasar, hız, patlama ve cooldown bilgileri mevcut upgrade asset’lerinden okunur. Satın alma değerleri Balloon 20, Mining 15, Cannon 45, Shield 45. Territory yarıçapları 2,75 / 2,25 / 1,50 ve grid aralığı 1. Kule upgrade değerleri, nişan, kalkan katmanı ve mermi davranışları korunur. Tek sahneli doğrudan Editor prototipi mevcut test girişleriyle çalışmaya devam eder.

## Değişen varlıklar ve kod

- `Level_01.unity` · Territory sırası, iki yerleştirme kataloğu, süreler ve Battle Canvas sunum bağlantısı.
- `06_LocalPvP_Preparation.prefab`, `07_AI_Preparation.prefab`, `08_Campaign_Preparation.prefab`, `PreviewCatalog.asset` · Mevcut hazırlık ekranları ve kart verisi. Gameplay prefab GUID’leri korundu.
- Yeni `BuildingCards.asset`, `WalletPurse.png`, `IncomeCoin.png`, `BuildingCardCatalog.cs`, `BuildingConstruction.cs`, `BattlePresentation.cs`, `ImplementedCardsMenu.cs`, `WorldFeedback.cs` ve `TerritoryUnionMask.cs`.
- Mevcut kodda `BuildingActor`, `BuildingDestruction`, `BuildingPlacementController`, `BuildingUpgrade`, `CannonTower`, `ShieldTower`, `TowerInteractionView`, `ZeppelinTowerController`, `CombatHealth`, `CombatTarget`, `BattleFieldHud`, `BattleLaunchContext`, `BattleMatch`, `BattleSessionBootstrap`, `GoldDeposit`, `GoldEconomy`, `MiningCamp`, `TerritoryGridView`, `TerritorySource`, `LoadoutPresenter`, `PreviewCatalog` ve `ScreenRouter` genişletildi.
- `OfflineMatchIntegrationTests`, `NavigationTests` ve `BattleConfigurationTests` yeni akış ve kurallarla güncellendi.

## Doğrulama

Unity **6000.3.26f1** ile derleme başarılı. EditMode **12/12** ve birleşik odaklı PlayMode **22/22** geçti. Son menzil, efekt ve panel hizalama düzeltmelerinden sonra doğrudan etkilenen PlayMode senaryoları **17/17** geçti. Duraklatma, mevcut Campaign yönlendirmesi ve tek sahneli prototip için odaklı regresyon çalıştırıldı.

- **Campaign** · MainMenu → Choose Army → diyalog → Level_01. Kilitli Shield, eksik dizilimle onayın reddi ve gerçek klavyeyle mağaza, Cannon alımı / inşası / kullanımı.
- **Battle vs AI** · MainMenu → harita → hazırlık → Level_01. Zorluk, ekonomi ve insan oyuncunun mağaza, inşa, top ve otomatik undock akışı.
- **Local PvP** · İki bağımsız Ready ve giriş. Gerçek tuşlarla alım, yerleştirme, maden geliri, Shield kullanımı ve upgrade, gerçek vuruşlar ve Victory/Replay. Construction hasarı ve terminal durum kontrollü CombatHealth komutuyla ayrı sınandı. Tekrar üretilebilir atışlar için mevcut test hedefleri konumlandırıldı.

## Ekran görüntüleri

QA kopyasında Unity PlayMode sahnesi ve Canvas birlikte iki çözünürlükte kaydedildi. Son görsel ayarlar ve ilk HP etiketi kontrolünü içeren additive akış tekrarında **5/5** senaryo geçti.

| Durum | 1920×1080 | 1280×720 |
| --- | --- | --- |
| Ready onayı | [PNG](M2_Task05/GameViews/01_Ready_1920.png) | [PNG](M2_Task05/GameViews/01_Ready_1280.png) |
| Choose Army | [PNG](M2_Task05/GameViews/02_ChooseArmy_1920.png) | [PNG](M2_Task05/GameViews/02_ChooseArmy_1280.png) |
| Normal savaş | [PNG](M2_Task05/GameViews/03_NormalBattle_1920.png) | [PNG](M2_Task05/GameViews/03_NormalBattle_1280.png) |
| Gemiye yaklaşma | [PNG](M2_Task05/GameViews/04_ShipApproach_1920.png) | [PNG](M2_Task05/GameViews/04_ShipApproach_1280.png) |
| Ship Shop | [PNG](M2_Task05/GameViews/05_ShipShop_1920.png) | [PNG](M2_Task05/GameViews/05_ShipShop_1280.png) |
| Taşıma ve node | [PNG](M2_Task05/GameViews/06_Carry_1920.png) | [PNG](M2_Task05/GameViews/06_Carry_1280.png) |
| İnşa | [PNG](M2_Task05/GameViews/07_Construction_1920.png) | [PNG](M2_Task05/GameViews/07_Construction_1280.png) |
| Birleşik territory | [PNG](M2_Task05/GameViews/08_TerritoryUnion_1920.png) | [PNG](M2_Task05/GameViews/08_TerritoryUnion_1280.png) |
| Shield kontrolü | [PNG](M2_Task05/GameViews/09_ShieldDock_1920.png) | [PNG](M2_Task05/GameViews/09_ShieldDock_1280.png) |
| Cooldown | [PNG](M2_Task05/GameViews/10_Cooldown_1920.png) | [PNG](M2_Task05/GameViews/10_Cooldown_1280.png) |
| Satış | [PNG](M2_Task05/GameViews/11_Selling_1920.png) | [PNG](M2_Task05/GameViews/11_Selling_1280.png) |
| Cannon kontrolü | [PNG](M2_Task05/GameViews/12_CannonDock_1920.png) | [PNG](M2_Task05/GameViews/12_CannonDock_1280.png) |
| Maden geliri | [PNG](M2_Task05/GameViews/13_MineIncome_1920.png) | [PNG](M2_Task05/GameViews/13_MineIncome_1280.png) |

## Manuel kabul ve açık işler

1. MainMenu’den Campaign veya Battle vs AI açın. Hazırlıkta X ile düzenlemeye dönün. Aynı kartı eklemeyi deneyin ve üç kullanılabilir kartla Space ile onaylayın. Local PvP’de P2 Enter onayı gelene kadar maç beklemeli.
2. Level_01’de gemiye yaklaşın, mağazayı açın ve kart değiştirin. Yapıyı valid node’a yerleştirin. İnşa bitene kadar kuleye dock olunmamalı. Maden için dolu veya Contested kaynakta yerleştirme işareti çıkmamalı.
3. Bir kuleyi ateşleyin veya kalkanı etkinleştirin. Otomatik undock, cooldown, upgrade ve kritik hasar efektini kontrol edin. Satış tuşunu erken bırakın, sonra tam süre tutun. Yalnız biten satış iade vermeli. 1920×1080 ve 1280×720’de iki oyuncu aynı noktaya geldiğinde panellerin yerleşimine bakın.
4. Online kampanya kilitlerini ve lobby akışını mevcut protokol taşır. İnşa, satış, ekonomi ve oyuncu komutlarının yetkili ağ aktarımı Task 06-B için açık. Enemy AI ve Campaign Level 02 uygulanmadı. Windows build ve iki bilgisayarlı Steam kabulü bu görevde çalıştırılmadı.
