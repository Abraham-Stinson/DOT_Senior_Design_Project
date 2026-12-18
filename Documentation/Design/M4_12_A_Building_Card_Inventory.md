# M4.12-A — Bina ve kart envanteri

## Sayım ve veri kaynakları

**Dört katalog binası, dört gerçek kart, dört oynanış implementasyonu.** Yedi satırlı hazırlık kataloğunda ayrıca üç planlanan kart bulunur. `DevelopmentBuilding.prefab` bir geliştirme prefabıdır ve kart kataloğunda yer almaz. HQ sahne bileşenidir ve satın alınabilir deste kartı değildir.

[BuildingCards.asset](../../Assets/Gameplay/Data/BuildingCards.asset) bina adı, satın alma bedeli, gameplay prefabı ve kart ikonunu tanımlar. Ayrı bir Building ID alanı bulunmadığından tabloda aynı sıfır tabanlı katalog indeksi hem bina hem kart kimliği olarak kullanılır. [PreviewCatalog.asset](../../Assets/UI/PreviewCatalog.asset) kısa ad, açıklama ve açılma koşulunu sağlar. [BattleCards](../../Assets/Gameplay/Scripts/Core/BattleLaunchContext.cs) deste indekslerini paketler. Shield için kullanılan slot biti yeni bir kart kimliği değildir. Kategori etiketleri bu envanterin düzenidir.

| Building ID / Card ID | Gerçek ad / hazırlık kısa adı | Kategori ve işlev | Satın alma | Gameplay prefabı | Mevcut kart sprite'ı |
| --- | --- | --- | ---: | --- | --- |
| 0 / 0 | Territory Balloon / Balloon | Territory. Yerleştirildiğinde takımın inşa bölgesini genişletir. | 20 G | [TerritoryBalloon](../../Assets/Gameplay/Prefabs/Buildings/TerritoryBalloon.prefab) | [Blue Composite](../../Assets/Gameplay/Art/TerritoryBalloon/TerritoryBalloon_Blue_Composite.png). `TeamBuildingArt.IconFor` Red kompozitini ilgili takımda kullanır. |
| 1 / 1 | Mining Camp / Mine | Ekonomi. Geçerli gold deposit üzerinde üretim yapar. | 15 G | [MiningCamp](../../Assets/Gameplay/Prefabs/Buildings/MiningCamp.prefab) | [Blue Composite](../../Assets/Gameplay/Art/MiningCamp/MiningCamp_Blue_Composite.png). Red dünya artwork'ü mevcut, kart için bugün katalog ikonu kullanılır. |
| 2 / 2 | Cannon Tower / Cannon | Saldırı. Dock edilmiş oyuncu açıyı ve gücü ayarlayıp topu ateşler. | 45 G | [CannonTower](../../Assets/Gameplay/Prefabs/Buildings/CannonTower.prefab) | [CannonTowerBase](../../Assets/Gameplay/Art/Placeholders/CannonTowerBase.png), geçici kart ikonu. |
| 3 / 3 | Shield Tower / Shield | Savunma. Oyuncu yönlendirilebilir katmanlı kalkanı etkinleştirir. | 45 G | [ShieldTower](../../Assets/Gameplay/Prefabs/Buildings/ShieldTower.prefab) | [ShieldEmitter](../../Assets/Gameplay/Art/Placeholders/ShieldEmitter.png), geçici kart ikonu. |

### Gameplay değerleri

- **Territory Balloon** — 5 HP, gameplay sağlık çubuğu kapalı, territory yarıçapı 2,25 dünya birimi. Upgrade, saldırı ve gelir yok. Mevcut kurallarda satılamaz.
- **Mining Camp** — 10 HP. Geçerli altın yatağındaki tamamlanmış maden 5 saniyede 5 G üretir, dakikada 60 G. Upgrade ve saldırı yok. Kendi territory kaynağı yok.
- **Cannon Tower** — [Upgrade verisi](../../Assets/Gameplay/Data/Upgrades/CannonTowerUpgradeData.asset) aşağıdaki değerleri sağlar. [Projectile prefabında](../../Assets/Gameplay/Prefabs/Projectiles/CannonProjectile.prefab) gravity scale 1 ve ömür 8 sn. Oynanışta açı, güç, yerçekimi ve çarpışma menzili belirler. Prefabda minimum fırlatma hızı 1, başlangıç açısı 38°, başlangıç güç oranı 0,7. Patlama yarıçapı seviyeye bağlıdır ve araziyi etkileyebilir.
- **Shield Tower** — [Upgrade verisi](../../Assets/Gameplay/Data/Upgrades/ShieldTowerUpgradeData.asset) ve [ShieldTower](../../Assets/Gameplay/Scripts/Buildings/ShieldTower.cs) aşağıdaki değerleri sağlar. Kalkan yayı 90°, dış yarıçap 2 dünya birimi, katman aralığı 0,1. Bu yapı için genel upgrade varlığındaki projectile alanları kart istatistiği olarak kullanılmamalıdır.
- Cannon ve Shield gelir veya territory üretmez. Satın alma fiyatı ve upgrade bedeli ayrı veri alanlarıdır. Balon ve maden için geçersiz istatistik alanlarına yapay sıfır veya seviye eklenmemelidir.

| Bina | Seviye | O seviyeye upgrade | HP | Hasar | Azami projectile hızı | Patlama yarıçapı | Cooldown | Kalkan katmanı |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Cannon | 1 | Başlangıç | 15 | 5 | 5,5 | 0,30 | 12 sn | — |
| Cannon | 2 | 60 G | 20 | 7 | 8,5 | 0,45 | 13 sn | — |
| Cannon | 3 | 90 G | 25 | 10 | 12,5 | 0,60 | 14 sn | — |
| Shield | 1 | Başlangıç | 15 | — | — | — | 33 sn | 2 |
| Shield | 2 | 45 G | 17 | — | — | — | 36 sn | 3 |
| Shield | 3 | 60 G | 20 | — | — | — | 38 sn | 4 |

### Kilit, deste ve oyun modu

| Kart | Varsayılan | Açılma / seçilme | Kullanım |
| --- | --- | --- | --- |
| Balloon | Açık, başlangıç destesinde, fixed | Koşulsuz. Slot 1 sabit. Choices alanında tekrar ekleme seçeneği olmaz. | First Voyage, yerel Skirmish, Steam loadout. |
| Mine | Açık, başlangıç destesinde, çıkarılabilir | Koşulsuz. | First Voyage otomatik, Skirmish ve Steam hazırlığında düzenlenebilir. |
| Cannon | Açık, başlangıç destesinde, çıkarılabilir | Koşulsuz. | First Voyage otomatik, Skirmish ve Steam hazırlığında düzenlenebilir. |
| Shield | Başlangıçta kilitli, açıldığında çıkarılabilir | Campaign zafer seviyesi en az 2. Campaign_02 henüz normal oyuncu akışında oynanabilir içerik değildir. Editor'da implement edilmiş kartlar için ayrı geçici açma seçeneği vardır. | Uygun katalog ve deste doğrulaması ile Skirmish ve Steam. First Voyage otomatik destesinin dışında. |

Oyuncu başına beş slot vardır. Başlangıç dizisi `0, 1, 2, -1, -1`. Geçerli bir kart aynı oyuncunun destesinde en fazla bir kez bulunur. P1 ve P2 kendi destelerinde aynı kartı kullanabilir. İlk slot çıkarılamaz. Yerel hazırlık doldurulabilir kart sayısına göre hazır olmayı doğrular. Online doğrulaması normalde üç, Shield açıldıysa dört kart ister ve beşinci slot açık kalabilir. Campaign zafer bilgisi oturumluk olduğundan kalıcı unlock kaydı mevcut değildir. [PreviewLoadout](../../Assets/UI/Runtime/PreviewCatalog.cs) · [BattleCards](../../Assets/Gameplay/Scripts/Core/BattleLaunchContext.cs)

**Planlanan üç kayıt** — Repair Tower / Repair (gereksinim 4), Missile Tower / Missile (6), Laser Tower / Laser (8). Bunlar sırasıyla hazırlık kataloğunun 4, 5 ve 6. indeksleridir. Tanım, kısa açıklama ve kilit satırı vardır. Oynanış kimliği, maliyet, istatistik, kayıtlı gameplay prefabı veya doğrulanmış bina artwork'ü yoktur. Unlock koşulunu gösteren UI kaydı bu kartları hazır desteye alabilen bir oynanış implementasyonuna dönüştürmez. Geçici UI'da kart fiyatı/HP alanları doldurulmuş gibi okunmamalıdır.

### Artwork ve implementasyon sınıflandırması

| Sınıf | Binalar | Üretim durumu |
| --- | --- | --- |
| Gameplay ve temel artwork hazır, mevcut kartta bağımsız kompozit var | Territory Balloon, Mining Camp | İki takım kompoziti ve katmanlı PSD mevcut. Madenin REV-001 zemin temeli açık. Kart için temiz Level 1 silüeti mevcut. |
| Gameplay ve Level 1 dünya artwork'ü hazır, kart görseli geçici | Cannon Tower, Shield Tower | Her iki takım için PSD ve parçalı oyun sprite'ları mevcut. Kart portresi Level 1 kaynağından hazırlanmalı. Ayrı Level 2/3 sprite seti bulunmadı. |
| Artwork hazır, gameplay eksik | — | Bu kapsamda doğrulanmış gerçek katalog binası yok. |
| Yalnızca tasarım / placeholder | Repair, Missile, Laser | Hazırlık UI kayıtları var. Üretilebilir gerçek bina kaynağı doğrulanmadı. |

Dört türün Level 1 gerçek kaynakları kart üretimine girdi olabilir. İki türün mevcut RGBA kompoziti doğrudan referans olabilir. Ortak kart standardında nihai olarak onaylanmış artwork sayısı **0**. Takım listesi, sprite kapsamı ve PSD yolları [Art Handoff](M4_12_A_Art_Handoff.md) belgesinde.

## Kartların kullanıldığı ekranlar

| Alan | Mevcut ekran / prefab | Sunum ve veri |
| --- | --- | --- |
| Campaign hazırlık | [08_Campaign_Preparation](../../Assets/UI/Screens/08_Campaign_Preparation.prefab), MainMenu sahnesindeki legacy hazırlık | `ScreenRouter` ve `LoadoutPresenter`, P1 Selected/Choices ve bina bilgi paneli. First Voyage normal akışında bypass, `BattleCards.Starters` ile Balloon, Mine ve Cannon otomatik donatılır. |
| Local PvP | [06_LocalPvP_Preparation](../../Assets/UI/Screens/06_LocalPvP_Preparation.prefab), MainMenu | P1 Selected, P2 Selected ve oyuncu odaklarına göre Choices. Ayrı `PreviewLoadout` durumları, ortak `PreviewCatalog` ve `BuildingCardCatalog`. |
| Battle vs AI | [07_AI_Preparation](../../Assets/UI/Screens/07_AI_Preparation.prefab), MainMenu | İnsan P1 Selected ve Choices, bilgi paneli, aynı kart veri yolu. Rakip AI karar davranışı bu ekranın parçası değildir ve M4.13 kapsamındadır. |
| Steam | [10_SteamLobby](../../Assets/UI/Screens/10_SteamLobby.prefab), MainMenu | Ayrı bir yeni Battle Preparation sahnesi yerine lobby içi yerel kart düzenleme akışı. `LobbyPresenter` ve ortak `LoadoutPresenter`. `BattleRoom` oyuncu bazlı deste ve hazır durumu taşır/doğrular. Diğer oyuncunun kartları için yerel düzenleme hakkı yoktur. |
| Campaign, Skirmish ve Steam maç içi | `Campaign_01`, `Competitive_01`, `Level_01` sahnelerindeki `BattlePresentation` | Gameplay sırasında canlı HQ Card Shop. `BuildingPlacementController` seçili oyuncu slotunu, maliyeti ve satın alma uygunluğunu sağlar. `TeamBuildingArt` mevcut takım ikonunu seçebilir. Legacy `12_Battle_HUD` / `13_Battle_ShipShop` UI rotası bu canlı panelin ölçü kaynağı değildir. |
| First Voyage tutorial | [TutorialHUD](../../Assets/UI/Components/TutorialHUD.prefab) ve canlı HQ slotu | `CampaignTutorialSession`, `BattlePresentation.VisibleTutorialCard` ve `TutorialTargetIndicator` açık mağazadaki hedef slotu vurgular. Tutorial işareti klavye odağından bağımsızdır. |

[ScreenRouter](../../Assets/UI/Runtime/ScreenRouter.cs) · [LoadoutPresenter](../../Assets/UI/Runtime/LoadoutPresenter.cs) · [LobbyPresenter](../../Assets/UI/Runtime/LobbyPresenter.cs) · [BattleRoom](../../Assets/Gameplay/Scripts/Networking/BattleRoom.cs) · [BattlePresentation](../../Assets/Gameplay/Scripts/Core/BattlePresentation.cs)

M4.8-B kullanıcı manuel kabulü tamamlandı. Her iki Skirmish rotası Map Selection sonrasında mevcut hazırlık ekranını açıyor. Kart envanteri bu ekranların statik ve çalışma zamanında kurulan yerleşimlerini inceler. Yeni ekran, oynanış testi veya canlı Steam kabulü bu incelemenin parçası değildir. [Geliştirme yol haritası](../Development_Roadmap.md)
