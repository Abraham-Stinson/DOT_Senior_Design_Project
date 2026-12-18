# M4.12-A — Building Card Art Handoff

Bu belge M4.12-B Master PSD üretimi için bağımsız teslim tarifidir. Photoshop kaynağı `C:/Users/TULPAR/Desktop/Pirate_Game_Art`, Unity kaynakları `C:/Users/TULPAR/Documents/GitHub/DOT_Senior_Design_Project` altında. Aşağıda mevcut yollar ait oldukları köke göredir. Export seti adları yeni üretim önerisidir.

## Üretim ölçüleri

| | Büyük kart master | Kompakt HQ |
| --- | --- | --- |
| Canvas ve oran | **160 × 200 px, 4:5** | **93 × 105 px, 62:70** |
| Referans gerçek slotlar | Selected 118 × 148,8, Choices çoğunlukla 114 × 142,8 | 62 × 70, odakta 66,96 × 75,60 |
| 2560 × 1440 azami kullanım | 157,33 × 198,4 | Odakta 89,28 × 100,8 |
| Radius / frame çizgisi | 12 px / 3 px | 8 px / 2 px |
| Güvenli içerik sınırları | x 12–148, y 12–188 | x 6–87, y 6–99 |
| Artwork kutusu | x 18–142, y 32–130 | x 17–76, y 10–71 |
| İsim / fiyat kılavuzu | Ad x 12–148, y 134–156. Fiyat x 12–148, y 160–184. | Fiyat x 6–87, y 75–99. Tam ad canlı mağazanın mevcut caption'ında. |
| Durum / focus | Durum x 12–148, y 12–30. Dış kenardan 4 px focus payı. | Focus için 3 px. Durum etiketi gerekiyorsa kısa gösterim, fiyat ve silüet korunur. |
| 9-slice başlangıcı | 16 px dört kenar | 11 px dört kenar |

Koordinatlar sol üstten ölçülür. İki ölçü de 720p/1080p/1440p kullanımına yöneliktir. Artboard'lar ve tüm PNG export'ları sRGB, RGBA, gerçek alfa ile hazırlanır. Binanın transparan boşluğunu mümkün olduğunca azaltıp alan içinde optik olarak ortala. Çizgi ve küçük ayrıntılar için %100 ve kompakt ölçeği ayrı gözden geçir. HQ Card Shop'ın 382 × 134 paneline, beş slotuna, gemi takip konumuna ve BUY/LEAVE alanına yeni görsel alan yükleme. Kompakt türevi aynı artwork'ten ve oranı koruyan yeni frame yerleşiminden çıkar.

## PSD katmanları ve PNG teslimi

PSD'yi düzenlenebilir adlandırılmış gruplarla hazırla. Vektör şekilleri, gruplar, clipping mask ve gerektiğinde düzenlenebilir Smart Object'ler kullan. Soluk kenarlar, hafif radius ve şeffaf gövde ile kabul edilmiş oyun UI dilini sürdür. Orijinal bina PSD'lerini referans olarak aç. Dünya sprite'larını yeni çizim üretiminde düzleştirip izleme veya raster kopyala-yapıştırla yeniden paketleme. Gerçek Level 1 silüetini, parçalarını ve oranlarını koruyan düzenlenebilir kart portresi hazırla. Aynı bina için iki takım portresi onaylanırsa silüet, hizalama, ölçek ve detay farkı oluşmadan ortak geometri kullan.

| Üstten alta PSD grubu | Photoshop içeriği | Önerilen PNG / Unity karşılığı |
| --- | --- | --- |
| `00_Guides_Dynamic` | Safe area, artwork bounds, ad, fiyat, gold icon, durum kılavuzları. Örnek Nunito metinler ayrı görünürlükte. | Export kapalı. Ad/fiyat/durum/istatistik/kilit metni Unity TMP, gold icon mevcut sprite. |
| `01_Focus_And_State_Preview` | Focus border referansı, Equipped ve Fixed etiket konumları, Locked / Unaffordable / Disabled örnek tint'leri. | Unity Outline veya tek ortak `Card_Focus_Large.png` / `Card_Focus_Compact.png` 9-slice. State preview yazıları export kapalı. |
| `02_Card_Frame` | Şeffaf içli ortak çerçeve, radius ve slice sınırları. | `Card_Frame_Large.png`, `Card_Frame_Compact.png`. Kenar alfa ve slice iyi sonuç verirse Unity aynı kaynağı paylaşabilir. |
| `03_Building_Artwork` | Ortak ışık ve görüş yönünde tek Level 1 bina, arka plan ve metin içermez. | `Card_Art_TerritoryBalloon_Lv1.png`, `Card_Art_MiningCamp_Lv1.png`, `Card_Art_CannonTower_Lv1.png`, `Card_Art_ShieldTower_Lv1.png`. Portre alanı için 124 × 98 px şeffaf export, kompakt aynı sprite. İki takım seçilirse adın sonuna `_Blue` veya `_Red`. |
| `04_Card_Background` | Lacivert ortak arka plan, world artwork'ten ayrı. | `Card_Background_Large.png`, `Card_Background_Compact.png`. İç merkez tekrar kullanılabilir, kenarlar 9-slice. |
| `05_Empty_Slot` | Gerekirse sade boş slot işareti ve zemin örneği. | Mevcut eşdeğer yeterliyse ayrı export gerekmez. Gerekirse `Card_EmptySlot_Mark.png`, ortak arka plan üzerinde Unity'de konumlanır. |

Önerilen PSD adı `Building_Card_Master.psd`. Adlandırmada ASCII ve sabit `Card_` öneki kullan. Full-card render'lar yalnızca PSD içi tasarım karşılaştırması için değerlendirilebilir. Unity tesliminde ayrı RGBA layer export'ları kullan. Locked/Unaffordable/Disabled karartması çalışma zamanında bir Image tint ile kurulabilir. Zorunlu özel şekil çıkarsa tek renksiz maske üzerinden tint uygula. Slot fiyatı, istatistik ve etiketlerin artwork'e gömülmesi ileride veriyle eşzamanlı güncellemeyi engeller.

## Gerçek bina kaynakları

Unity'deki aşağıdaki dosyalar şeffaf PNG sprite kaynaklarıdır. Dört binanın Blue/Red Level 1 görünümü mevcut. Kuleler için bağımsız Level 2/3 render seti doğrulanmadı. Mevcut Sprite Atlas dosyası bulunmadı.

| Bina | Unity kaynak yolu ve örnek ölçü | Parça / kart hazırlığı |
| --- | --- | --- |
| Territory Balloon | `Assets/Gameplay/Art/TerritoryBalloon/TerritoryBalloon_Blue_Composite.png`, `Assets/Gameplay/Art/TerritoryBalloon/TerritoryBalloon_Red_Composite.png` — 130 × 186 | İki takım, toplam 10 PNG. Envelope, Collar, Basket, Ropes ve kompozit. Kart için tam şeffaf kompozit ve katmanlı referans hazır. |
| Mining Camp | `Assets/Gameplay/Art/MiningCamp/MiningCamp_Blue_Composite.png`, `Assets/Gameplay/Art/MiningCamp/MiningCamp_Red_Composite.png` — 318 × 310 | İki takım, toplam 26 PNG. Body 309 × 221, Drum/DrumCap/ConnectingArm/Cart/Rocker/RockerArm/Pole/Gear/Roof/Flag/Awning ayrı. Hareketli maden mekanizmasını tek dinlenme pozunda göster. REV-001 zemin temeli tamamlanmadan kartta yeni bir zemin tasarlama. |
| Cannon Tower | `Assets/Gameplay/Art/Cannon/Lv1/CannonTower_Lv1_Blue_Body.png`, `Assets/Gameplay/Art/Cannon/Lv1/CannonTower_Lv1_Red_Body.png` — 171 × 256 | Klasörde toplam 18 PNG. Barrel, BearingSupport, CannonHead, RotationMechanism, TeamColorPanel, TeamPlate, ortak MechanicalSupport/BrassGear ve iki projectile. Nişan alan namluyu nötr pozda portreye al. Geçici kart ikonu `Assets/Gameplay/Art/Placeholders/CannonTowerBase.png`. |
| Shield Tower | `Assets/Gameplay/Art/Shield/Lv1/ShieldTower_Lv1_Blue_Base.png`, `Assets/Gameplay/Art/Shield/Lv1/ShieldTower_Lv1_Red_Base.png` — 186 × 252 | Klasörde toplam 12 PNG. Dish, Scissor, Emblem, TeamPanel ve iki ShieldLayer. Kartta yapının dinlenme pozunu kullan. Geçici kart ikonu `Assets/Gameplay/Art/Placeholders/ShieldEmitter.png`. |

**Art projesindeki mevcut düzenlenebilir PSD kaynakları**

- `03_Units/Territory_Balloon/Photoshop_R1/Source/TerritoryBalloon_Blue.psd` ve `03_Units/Territory_Balloon/Photoshop_R1/Source/TerritoryBalloon_Red.psd`
- `02_Buildings/Mining_Camp/Source/MiningCamp_Blue.psd` ve `02_Buildings/Mining_Camp/Source/MiningCamp_Red.psd`
- `02_Buildings/Cannon_Tower/Lv1/Photoshop_R1/Source/CannonTower_Lv1_Blue.psd` ve `02_Buildings/Cannon_Tower/Lv1/Photoshop_R1/Source/CannonTower_Lv1_Red.psd`
- `02_Buildings/Shield_Tower/Lv1/Photoshop_R1/Source/ShieldTower_Lv1_Blue.psd` ve `02_Buildings/Shield_Tower/Lv1/Photoshop_R1/Source/ShieldTower_Lv1_Red.psd`

**İlk üretim seti** Territory Balloon ve Mining Camp için mevcut şeffaf kompozit ve PSD'ler portreye referans sağlar. Cannon Tower ve Shield Tower için aynı aşamada Level 1 PSD parçalarından ilk düzenlenebilir kart portresi üretilir. Repair, Missile ve Laser için doğrulanmış bina PSD'si, gerçek Unity prefabı ve kart portresi bulunmuyor. Bu üç kayıt için generic kilitli UI kullanılabilir. Yeni bina portresi gameplay ve artwork hazır olduğunda ayrı ele alınır.

## Ortak UI kaynakları

| Kullanım | Mevcut Unity yolu |
| --- | --- |
| Lacivert panel ve 9-slice referansı, 24 px border | `Assets/UI/Art/Design_System/Sprites/UI_Button_Normal.png` |
| Focus ve basılı görsel referansı | `Assets/UI/Art/Design_System/Sprites/UI_Button_Selected.png`, `Assets/UI/Art/Design_System/Sprites/UI_Button_Pressed.png`, `Assets/UI/Art/Design_System/Sprites/UI_Secondary_Focus.png` |
| Pasif UI referansı | `Assets/UI/Art/Design_System/Sprites/UI_Button_Disabled.png` |
| Mevcut oyun içi kart tile ve keycap dokusu | `Assets/UI/Art/Harbor/HarborParchment.png`, `Assets/UI/Art/Harbor/HarborKeycap.png`. Tile bugün kullanılan geçici görünümü gösterir. |
| Gold Indicator altın kesesi | `Assets/Gameplay/Art/Placeholders/WalletPurse.png` |
| Nunito TMP | `Assets/UI/Art/Design_System/Fonts/Nunito/Nunito-Bold SDF.asset`, `Assets/UI/Art/Design_System/Fonts/Nunito/Nunito-ExtraBold SDF.asset` |
| Ortak runtime tema | `Assets/UI/Resources/HarborPresentation.asset` |
| Mevcut boş slot ve kilit sunumu | `Assets/UI/Screens/06_LocalPvP_Preparation.prefab` seçili boş slotu ve Choices kilit bileşenlerini içerir. `Assets/UI/Screens/13_Battle_ShipShop.prefab` legacy referanstır. `Assets/UI/Art/Campaign/Sprites/Campaign_Node_Locked.png` harita düğümüdür. Paylaşılan bağımsız kart kilidi PNG'si doğrulanmadı. |
| Tutorial keycap ve hedef işareti bağlantısı | `Assets/UI/Components/TutorialHUD.prefab`, `Assets/UI/Runtime/TutorialTargetIndicator.cs` |

Palet ana yüzey #1E4056, koyu lacivert #19384C, açık krem #FFF4DE, altın #F4CA70, basılı geri bildirim #C99B42 ve pasif #70838D. Soluk durum alanları için metin ile zemin kontrastını koru. Fokus, takılı kart ve kilit durumu tek renk paylaşsa bile geometrik konum veya kısa etiketle ayırt edilsin. Takımlı Local PvP'de oyuncu odağını birbirinden ayıran mevcut renk bilgisi korunur. REV-004 kullanıcı seçimi bekliyor. Metin rehberlerinde Nunito korunur.

## Takım ve upgrade kararı

- **Önerilen ilk seçenek** iki takımda ortak, Level 1 tabanlı portre ve Unity'de takıma bağlı küçük live vurgu. En az export gerektirir ve kartın işlevini sabit kimlikle gösterir. Ortak portre için rozet, bayrak ve renkli parçaların nötr renkleri kullanıcı tarafından onaylanmalı.
- **Alternatif** gerçek Blue/Red Level 1 portreleri. Dünya görünümüyle en doğrudan eşleşme. Territory Balloon'u bugün ayrıştıran `TeamBuildingArt.IconFor` yaklaşımı referans alınabilir. Takım seçimi artwork sprite'ını değiştirir, frame/background/metin ortak kalır.
- **Dinamik renklendirme** tüm PNG'yi tint etmek yerine yalnızca ayrılmış team panel maskesi ile uygulanabilir. Tüm binayı boyamak metal ve ahşap kontrastını değiştirir. Ayrı maske ve UI bağlama maliyeti var.
- **Level 1 önerisi** kart satın alma anındaki binayı tanıtır. Upgrade seviyeleri ayrı bilgi panelinde dinamik verilerle okunur. L2/L3 portre üretimi ilk aşama için gerekli görülmedi.

Kullanıcı onayı gereken başlıklar ortak veya Blue/Red portre seçimi, kart çerçevesinin görsel karakteri ve küçük HQ'da durum vurgusunun sınır/ikon/BUY metni üzerinden dağılımıdır. Kule portreleri için nötr açı referansına ve maden temelinin portrede çerçeve dışında bırakılmasına ilk PSD incelemesinde bakılmalı.

## Unity import önerisi

PNG, Sprite (2D and UI), Single, sRGB ve Alpha Is Transparency. UI için mipmap kapalı, bilinear filtre, Clamp, Read/Write kapalı, NPOT ölçekleme kapalı. 9-slice katmanlarda Full Rect mesh, uygun border ve Canvas PPU tutarlılığı. 160 × 200 ve 93 × 105 export'ları büyütmeden alacak 256 üst sınırı ilk kart setine yeter. Orijinal bina export'ları farklı amaçlı gameplay texture'ları olarak kalır. Önce şeffaf kenar ve ince çerçeveyi kayıpsız referansta kontrol et. Compression ancak 720p–1440p ince çizgi ve alfa kalitesi doğrulandıktan sonra platform bazlı seçilir. Gerekirse küçük ortak UI atlasında padding ve sıkıştırma denemesi yapılabilir. Bu aşamada import ayarı değiştirilmez.

Sonraki üretim ve uygulama sırası [yol haritasında](../Development_Roadmap.md). [Bina ve kart envanteri](M4_12_A_Building_Card_Inventory.md) · [Unity yerleşim ve durum spesifikasyonu](M4_12_A_Card_Technical_Specification.md)
