# M4.2-C — Campaign UI Unity entegrasyonu

**Durum · Kullanıcı manuel kabulü bekliyor.** Onaylı Campaign artwork’ü mevcut `03_CampaignMap.prefab` ekranında. Varsayılan görünümde First Voyage seçili, statik halo ve bilgi paneli açık.

## Varlıklar ve import

`Assets/UI/Art/Campaign/Sprites` altında 15 kaynak PNG var. `Campaign_WorldMap_Background`, `Campaign_WorldMap_Route` ve `Campaign_Ship` bağımsız katmanlar. UI kiti Progress Track ve Fill, dört Node, Node Glow, Earned ve Unearned Badge, LevelPanel, Back ikonu ve `Campaign_01_Thumbnail` içeriyor. Fight ve Back için M4.1 Primary ve Secondary prefabları, ortak palet ve gerçek Pirata One/Nunito TMP assetleri kullanıldı.

| Grup | Efektif boyut | PPU | Import |
|---|---|---:|---|
| Harita arka planı | 5760 × 2160 | 100 | Standalone Max Size 8192, BC7 High Quality |
| Deniz rotası | 5760 × 2160 | 100 | Standalone Max Size 8192, alfa için RGBA32 |
| Gemi | 400 × 240 | 400 | Max Size 512, sıkıştırmasız RGBA32 |
| UI kiti | 48–160 px kaynak ölçüleri | 100 | Sıkıştırmasız RGBA32. Track 12/9/12/9, Fill 8/6/8/6 ve Panel 24/24/24/24 px 9-slice |
| Thumbnail | 1280 × 720 | 100 | Sıkıştırmasız, panelde 352 × 198 px |

Sprite’lar Single, Full Rect, merkez pivotlu, sRGB, Bilinear ve Clamp. NPOT ölçekleme, mipmap ve Read/Write kapalı. Harita ve rota Windows Editor’da tam çözünürlükte ölçüldü. Bu iki doku yaklaşık 59.33 MiB GPU doku alanı kullanır. Thumbnail, üretimde onaylanmış Campaign_01 Game View kırpımıdır.

## Hiyerarşi ve koordinatlar

`WorldMapViewport` 1920 × 1080 bir stencil maske kullanır. Altındaki `WorldMapContent`, 5760 × 2160 alanında Background, SeaRoute, LevelNodes ve CampaignShip’i birlikte taşır. Sabit `ScreenOverlay`, CampaignHeader, CampaignProgress, LevelInformationPanel ve BackIndicator’ı içerir. `CampaignLevelNode.prefab` ile `CampaignLevelPanel.prefab` yeniden kullanılabilir. MainMenu’nün mevcut EventSystem ve NetworkFoundation bileşenleri kullanılır.

Photoshop’un sol üst orijini ve aşağı artan Y ekseni, `CampaignMapGeometry.ToMapLocal` ile `((x − 2880), (1080 − y))` Canvas koordinatına çevrilir. Unity birimi için aynı vektör 100’e bölünür. Kamera ofseti çerçeve merkezinin ters yerel vektörüdür. Merkez sınırları X 960–4800, Y 540–1620. Başlangıç kadrajı `(0, 907)–(1920, 1987)`.

`CampaignMapGeometry.asset`, [World Map](../../Assets/UI/Art/Campaign/Metadata/World_Map_Metadata.json), [Level Nodes](../../Assets/UI/Art/Campaign/Metadata/Campaign_Level_Nodes.json), [Camera Bounds](../../Assets/UI/Art/Campaign/Metadata/Camera_Bounds.json) ve [Sea Route Spline](../../Assets/UI/Art/Campaign/Metadata/Sea_Route_Spline.json) kaynaklarını referans alır. [Island Geometry](../../Assets/UI/Art/Campaign/Metadata/Island_Geometry.json), [Artwork](../../Assets/UI/Art/Campaign/Metadata/Campaign_WorldMap_Artwork_Metadata.json), [Ship](../../Assets/UI/Art/Campaign/Metadata/Campaign_Ship_Metadata.json) ve [UI](../../Assets/UI/Art/Campaign/Metadata/Campaign_UI_Metadata.json) metadata’ları aynı kaynak klasöründe korundu. Bézier kontrol noktaları ve 3.893 rota örneği mevcut. Rota toplamı 5942.6071 px.

| Bölüm | Photoshop konumu (px) |
|---|---:|
| 01 | (460, 1410) |
| 02 | (975.873, 1085.715) |
| 03 | (1572.539, 1321.087) |
| 04 | (2144.212, 1456.542) |
| 05 | (2556.762, 918.888) |
| 06 | (3104.581, 662.206) |
| 07 | (3644.17, 1068.301) |
| 08 | (4200.498, 912.784) |
| 09 | (4786.359, 678.325) |
| 10 | (5300, 1115) |

Başlangıç, M4.2-B’nin 105 px yay mesafesindeki örneğinden alındı. Rota LUT’u ve kübik segmentten hesaplanan pivot `(543.8987, 1346.9083)` px ve Z açısı `−141.193°`. Gemi 100 × 60 nominal harita pikseli, 96.25 × 39.25 görünür sınır ve `(0.5, 0.5)` normalize merkez pivotuyla kullanılır. Pruva yerel +X yönünde.

## Veri ve giriş akışı

- İlk girişte Campaign_01 açık, 02–10 kilitli. Bilgi paneli numara, ad, gerçek thumbnail, üç rozet ve Fight durumunu alır. Diğer bölümler için oynanabilir sahne, ad ve thumbnail ataması yoktur.
- Progress ve earned rozetler mevcut oturum içi `CampaignPreviewProgress.Stars` ve `StarsFor` değerlerini okur. Hedef 10 × 3 = 30. 0’da dolgu gizlenir. Kısa dolgu sol kenardan kırpılır, dilim geometrisi 21 px asgarî çizim genişliğiyle korunur. Temsili Completed ve doluluk durumları sadece sunuma uygulanır.
- Fight, Enter veya Space ile mevcut Mission hazırlığına girer. Mevcut kartlar, diyalog ve Campaign_01 yükleme zinciri çalışmaya devam eder. Escape ana menüye döner ve Campaign odağı geri gelir. Fare işaretçisi ve pointer etkileşimi mevcut klavye-only altyapıya bağlıdır.
- `CampaignMapScreen.SetShipPose` ve `SetCameraCenter`, M4.2-D için ortak konum ve kadraj girişleridir. Bu görevde bunlar başlangıç kurulumu ile test kadrajları için kullanıldı. Hareket, dinamik kamera, yaklaşma ve giriş animasyonu açık iş olarak kalıyor.

Değişiklikler `03_CampaignMap.prefab`, iki yeni Campaign prefabı, `CampaignMapGeometry`, `CampaignMapScreen`, `CampaignLevelNode`, `CampaignLevelPanel`, `ScreenRouter` ve ortak `MenuKitButton` içindedir. MainMenu’nin önceki sahne bağlantıları ve gameplay sahne varlıkları kullanıldı.

## Doğrulama ve açık bulgu

Unity 6000.3.26f1’de **3/3 odaklı EditMode ve 9/9 ayrı PlayMode vakası** geçti. On node’un runtime ankrajı JSON ile eşleşti. Gemi ve node aynı dönüşümü kullandı. Her iki onay tuşu Mission hazırlığı ve diyalog üzerinden Campaign_01’e ulaştı. Kilitli node onay alamadı. Escape önceki Campaign odağını geri verdi. Fare tıklaması ve scroll Fight’ı tetiklemedi. Campaign_01 ve Competitive_01’in mevcut açılışları geçti.

1920 × 1080, 1280 × 720 ve 2560 × 1440 Game View’da viewport ve panel konumları doğrulandı. TMP taşması görülmedi. Level 01, 04, 07 ve 10 metadata kadrajları kontrol edildi. Deniz üstünde başlık rengiyle örnek arka plan kontrastı 3.25–3.67:1. Açık çimen ve kum örneklerinde 4.59:1 ve 8.17:1 ölçüldü. **Level 10 kadrajında**, Level 09 işareti ve kesikli rota başlıkla örtüşüyor. Bu kadrajda başlık okunabilirliği azalıyor. Artwork ve kadraj koordinatları onaylı metadata değerlerinde tutuldu.

İlk Game View’da RectMask2D’nin yarı saydam tek piksellik kenarı görünüyordu. Stencil maske ile dört kenardaki renk, komşu harita pikseliyle eşleşti. 0 / 30, 15 / 30 ve 30 / 30 durumlarında dolgu alanı 0, 120 ve 240 px olarak doğrulandı. Game View’da dolgu rengi, dilim uçları dahil beklenen genişlikte göründü. 15 PNG ve sekiz JSON kaynağıyla byte düzeyinde eşleşiyor.

## 1920 × 1080 Game View

Aşağıdaki görseller gerçek Unity PlayMode kayıtları. Seyahat, Completed ve uzak kadrajlar statik test durumlarıdır. Temsili rozetler sunum nesnelerine uygulandı.

1. [Campaign başlangıcı](../Art/M4_2_C_Campaign_Gameplay/01_Campaign_Start.png)
2. [Statik seyahat önizlemesi · Level 04 kadrajı](../Art/M4_2_C_Campaign_Gameplay/02_Campaign_Travelling_Preview.png)
3. [Available node](../Art/M4_2_C_Campaign_Gameplay/03_Campaign_Available_Level.png)
4. [Kilitli Level 02](../Art/M4_2_C_Campaign_Gameplay/04_Campaign_Locked_Level.png)
5. [Temsili Completed node](../Art/M4_2_C_Campaign_Gameplay/05_Campaign_Completed_Level_Example.png)
6. [First Voyage paneli ve temsili rozetler](../Art/M4_2_C_Campaign_Gameplay/06_Campaign_Level_Information_Panel.png)
7. [Level 10 kamera önizlemesi](../Art/M4_2_C_Campaign_Gameplay/07_Campaign_Level_10_Camera_Preview.png)

## Manuel kabul

1. `Assets/Scenes/MainMenu.unity` sahnesinde Play’e basın. Campaign’i Enter veya Space ile açın. İlk kadrajda seçili 01 node’u, halo, yakınındaki gemi, First Voyage paneli ve 0 / 30 sayacı görünmeli.
2. 1920 × 1080’de paneli ve gerçek thumbnail’i inceleyin. Gemi ve seçili node panelin üstünde kalmalı. Fare hareketi, tıklama ve scroll herhangi bir eylem başlatmamalı.
3. Fight ile mevcut hazırlık ve diyalog akışından Campaign_01’i açın. Escape ile Campaign’den Main Menu’ye döndüğünüzde Campaign odağını kontrol edin.
