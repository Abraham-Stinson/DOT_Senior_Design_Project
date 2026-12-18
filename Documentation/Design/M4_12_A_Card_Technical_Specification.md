# M4.12-A — Building Card teknik spesifikasyonu

## Mevcut kart ölçüleri

Ölçüler prefab RectTransform'ları ve çalışma zamanı yerleşim kodundan, 1920 × 1080 referansında çıkarıldı. Font boyutları TMP birimleridir. Üç 16:9 hedefte referans ölçeği sırasıyla 2/3, 1 ve 4/3. Farklı en-boy oranlarında iki Canvas Scaler'ın davranışı ayrışabilir.

| Kullanım | Canvas / Scaler | Kart ölçüsü | Dizilim / aralık | Görsel alanı, yazı ve durum |
| --- | --- | --- | --- | --- |
| Battle Preparation Selected, P1/P2, Campaign legacy ve Steam lobby | MainMenu Screen Space Overlay, Scale With Screen Size 1920 × 1080, Match Width Or Height 0,5 | **118 × 148,8**, oran 0,793 | Beş elle konumlu slot. Başlangıç x 34, adım 126, yatay boşluk 8. | Çalışma zamanı ikon kutusu 63,72 × 80,35, oran korunur. Mevcut iç tile 94 × 94, sol kenardan 12, üstten 10. Ad 118 × 32 / 20 TMP, fiyat 118 × 25,6 / 16 TMP. Başlangıç kartında fiyat satırında `FIXED`. İç highlight 106 × 138, sol 6, üst 4. Boş durum 114 × 70,4. |
| Battle Preparation Choices | Aynı MainMenu Canvas | **114 × 142,8** olağan, geçici Missile kutusu **116,8 × 142,8**, oranlar 0,798 ve 0,818 | İlk satırda x 36 / 162 / 288 / 414 / 538,6, nominal boşluk yaklaşık 12. İkinci satır 156 aşağıda, dikey boşluk 13,2. | İkon kutusu olağan kartta 61,56 × 77,11. Anchors x %23–77 / y %27–81. Ad ayırımı kartın alt kısmında, koşul etiketi 106 × 25,6, sol 4, üst 117,2, 16 TMP. Ayrı fiyat kotası yok. Tam fiyat bilgi panelinden okunur. |
| Canlı HQ Card Shop | Screen Space Overlay, Scale With Screen Size 1920 × 1080, **Expand**. Merkez dünya hedefinden ekrana taşınır. | **62 × 70**, oran 0,886. Normal komşu 0,94×, odak 1,08×. | **382 × 134** panel. Beş elle konumlu slot, yatay adım 68, temel boşluk 6, panelin her ucunda 24. | 39 × 42 ikon, y +8, yatay iç boşluk 11,5 ve üstte 6. 58 × 20 fiyat, y −21, alt 4, 18 TMP. İki kutu 2 birim kesişir. Kart başlığı slot dışında 340 × 25, 10–21 TMP autosize/Ellipsis. Fiyat renk durumu, tile odağı ve BUY/LEAVE ayrı. |

HQ Card Shop ekran düzlemine projeksiyonla gemiye bağlanır. `BattlePresentation` odak noktasının 108 birim altını kullanır, altta yer kalmadığında ofseti ters çevirir ve paneli ekran sınırlarında tutar. Yeni slot varyantının panel genişliğini, dünya takibini, beş slotu, BUY/LEAVE satırını ve başlık konumunu koruması gerekir. 1920 × 1080'de odak slotu 66,96 × 75,60 ve komşu 58,28 × 65,80. [Gameplay HUD kabulü](../QA/M4_4_E_HQ_Card_Shop_Panel_Redesign.md) · [Canlı yerleşim](../../Assets/Gameplay/Scripts/Core/BattlePresentation.cs)

Kaynaklar [MainMenu Canvas](../../Assets/Scenes/MainMenu.unity), [yerel hazırlık](../../Assets/UI/Screens/06_LocalPvP_Preparation.prefab), [AI hazırlık](../../Assets/UI/Screens/07_AI_Preparation.prefab), [Campaign hazırlık](../../Assets/UI/Screens/08_Campaign_Preparation.prefab), [Steam lobby](../../Assets/UI/Screens/10_SteamLobby.prefab), [Campaign_01 Canvas](../../Assets/Gameplay/Scenes/Campaign_01.unity), [Competitive_01 Canvas](../../Assets/Gameplay/Scenes/Competitive_01.unity) ve [LoadoutPresenter](../../Assets/UI/Runtime/LoadoutPresenter.cs).

### Tipografi ve bilgi paneli

Hazırlıkta kısa ad için 20 TMP, fiyat/durum için 16 TMP, HQ fiyatı için 18 TMP mevcut tasarımın alt referansı. 720p'de sırasıyla yaklaşık 13,3, 10,7 ve komşu HQ slotunda 11,3 ekran birimi. Bunlar ölçek hesabıdır ve gerçek optik okunabilirlik eşiği M4.12-F'de değerlendirilmelidir. Kısa adları kart içinde, tam adı ayrı bilgi panelinde veya HQ caption'da göster. Nunito Bold/ExtraBold kullan, fiyat ve durumları tek satıra sığdır. 10 TMP'ye inebilen mevcut HQ caption ayarını yeni fiyat yazısı için hedef alma.

Battle Preparation'da mevcut bilgi paneli 704 × 910. Temel başlık 616 × 41,6 / 26 TMP, açıklama ve kural satırları 616 × 35,2 / 22 TMP, istatistik 616 × 32 / 20 TMP. Çalışma zamanı 85 × 112 portre ekler, ilgili metinleri 99 birim sağa taşır ve genişliği yaklaşık 517'ye indirir. İstatistik alanı 58 yüksekliğe ve 12–16 TMP autosize ile `Truncate` ayarına geçer. Cannon'un birden fazla sütunlu üç seviye satırı ve uzun açıklamalar 720p'de küçük punto, satır kırılması veya kırpılma riski oluşturur. Bu risk yerleşim ve metin kurallarından çıkarıldı. Bu aşamada görsel taşma testi veya panel tasarımı yapılmadı.

Bilgi hiyerarşisi tam ad → kısa açıklama → satın alma fiyatı → kategoriye özgü temel değerler → seviye/bedel → varsa kilit koşulu. Territory için HP ve yarıçap, ekonomi için HP ve altın/tick/tick aralığı ile gold deposit koşulu, saldırı için HP/hasar/cooldown/projectile özellikleri ve upgrade, savunma için HP/kalkan katmanı/yay/cooldown ve upgrade. Kategori dışı alanları gizle. Uygulanmamış konseptlerde açıklama ve açılma koşulu yeterlidir.

## Master ve iki sunum

| Ölçü | Battle Preparation master | Kompakt HQ türevi |
| --- | --- | --- |
| PSD / PNG çalışma alanı | **160 × 200 px, 4:5** | **93 × 105 px, 62:70** |
| Ölçek gerekçesi | En büyük gerçek slot 118 × 148,8, 1440p'de 157,33 × 198,4. | 1440p'de en büyük odaklı slot 89,28 × 100,8. |
| Radius / çerçeve | 12 px radius / 3 px çizgi | 8 px radius / 2 px çizgi |
| Safe area | x 12–148, y 12–188, sol üst başlangıç | x 6–87, y 6–99 |
| Artwork, üst sol başlangıç | x 18–142, y 32–130, 124 × 98 | x 17–76, y 10–71, 59 × 61 |
| Durum / ad / fiyat | Durum x 12–148, y 12–30. Ad x 12–148, y 134–156. Fiyat x 12–148, y 160–184. | Slot altı fiyat x 6–87, y 75–99. Tam ad mevcut ortak caption'da. Durum gerektiğinde ikon/slot sınırında ve BUY satırında. |
| Focus rezervi / önerilen 9-slice | Kenardan 4 px içeri focus rezervi. 16 px slice. | Kenardan 3 px içeri focus rezervi. 11 px slice. |

4:5 master Preparation'daki 0,793–0,818 oran aralığına yakın. Çerçeve ve arka plan 9-slice ile kutuya oturur, bina artwork'ü oranı sabit kalarak kutuya sığdırılır. HQ aynı artwork ve ortak katman dilinden kendi oranında türetilir. İllüstrasyonu germe, silüeti kırpma veya her ekran için ayrı tam kart dokusu üretme. Export önerileri ve koordinatların üretim karşılığı [Art Handoff](M4_12_A_Art_Handoff.md) belgesinde.

## Katmanlar ve durumlar

Önden arkaya sıralama **Focus Border / tutorial işareti → dinamik ad, fiyat, gold icon ve durum etiketleri → yerel state overlay → Card Frame → Building Artwork → Card Background / Empty Slot**. Overlay yalnızca hedeflenen iç bölgede uygulanır. Focus sınırı her durumda görünür kalır. Pressed geçici bir feedback, focus bir UI konumu, equipped bir deste üyeliğidir.

| Durum | Koşul ve mevcut kaynak | Önerilen sunum / alan | Birlikte bulunabilir |
| --- | --- | --- | --- |
| Normal | Kullanılabilir veya dolu slot. `PaintCard`, HQ tile. | Ortak background, frame, artwork, dinamik ad/fiyat. Preparation ve HQ. | Equipped veya Fixed taban görünümü. |
| Focused | Hazırlık oyuncu navigasyon konumu/Outline, HQ `SelectedIndex` ve 1,08 ölçek. | Dinamik en üst border. İki oyunculu hazırlıkta mevcut oyuncu ayrımı sürer. Altın ortak vurgu veya tek oyunculu kullanım için aday. | Locked/Disabled/Empty/Equipped/Fixed/Unaffordable. |
| Pressed | Mevcut onay/BUY işlemi. Kart üzerinde ortak Pressed katmanı yok. | Onay kabul edildiğinde kısa Unity tint, aday #C99B42. Hazırlık ve HQ. | Focused. Erişilemeyen onay eylemi için tetiklenmez. |
| Equipped | `PreviewLoadout.Contains`, Selected slotu veya Choices `EQUIPPED` etiketi. HQ slotları zaten eldeki desteyi gösterir. | Dinamik `EQUIPPED` etiketi veya durum işareti. Öncelikle hazırlık. | Focused, Fixed ve Choices tarafında tekrar eklemeyi önleyen Disabled. |
| Fixed | Territory Balloon, slot 1. Hazırlık fiyat satırı ve düzenleyici kuralı. | Sabit durum etiketi, kilit açma simgesinden ayrı anlam. | Equipped ve Focused. Çıkarma işlemi kapalı olabilir. |
| Locked | `IsAvailable` ve zafer eşiği/uygulanabilirlik. Mevcut Choices `WIN L…` ve ikon davranışı. | Okunur kısa koşul etiketi, artwork alanına kısıtlı overlay. Hazırlık. | Focused ve Disabled. |
| Unaffordable | HQ bakiye < kart maliyeti, fiyat rengi ve `CanBuy` kontrolü. | Fiyat/BUY durumundan ve gerekirse kısa durum işaretinden dinamik geri bildirim. | Focused/Equipped/Fixed, onay kapalı. |
| Disabled | Düzenleme kapalı, boş slot veya onay bağlam gereği geçersiz. View enable ve gameplay uygunluk kontrolleri. | Yerel pasif tint, focus ve durum metni üstte. Hazırlık ve HQ. | Locked/Equipped/Fixed/Empty/Unaffordable ve odaklanabilir bağlamda Focused. |
| Empty Slot | Deste slotu `-1`. Hazırlık boş işareti, HQ sprite kapalı ve fiyat `—`. | Ortak boş zemin/işaret, fiyat ve bina atlas görseli olmadan. | Focused ve Disabled. |

Statik katmanlar olarak ortak background, frame ve ayrı bina artwork'ü yeterli. Focus çizgisi 9-slice çerçeve veya Unity Outline, etiketler TMP, Locked/Unaffordable/Disabled katmanları dinamik tint ve alpha ile sağlanabilir. Boş slot için mevcut işaret yaklaşımı veya ortak alpha maske yeterli. Bina adı, fiyat, gold icon, istatistik, unlock koşulu, durum ve player focus bilgisi Unity'de özelleşir. Tutorial halkası bağımsız ve onun dışındaki gerçek focus görünür kalmalıdır.

Katalog fiyatı `BuildingCardCatalog` üzerinden, ayrıntılı değerler mevcut prefab/upgrade verisinden, unlock ve kısa metinler hazırlık kataloğundan okunmalı. Prepared ve HQ sunumları aynı veri bağlantısını paylaşabilir. Ayrı tam kart dokuları kombinatoryal maliyet yaratır. Frame/background için 9-slice tek ortak kaynak, artwork için bina başına bir şeffaf sprite veya onaylı takım varyantı önerilir. Aktif özel kart Sprite Atlas varlığı bulunmadı. Küçük ortak UI atlası ancak hazırlık ve HQ profillemesi batch kazancı gösterirse M4.12-D/E'de değerlendirilebilir. Atlas için alfa kenarlarında padding ve ölçek kontrolü, parçalı dünya sprite'larıyla kart dokularının gereksiz eşzamanlı yüklenmemesi önceliklidir.
