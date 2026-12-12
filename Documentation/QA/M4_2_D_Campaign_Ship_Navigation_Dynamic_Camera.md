# M4.2-D — Campaign gemi navigasyonu ve dinamik kamera

## Uygulama

- `CampaignMapGeometry`, mevcut `Sea_Route_Spline.json` verisini `CampaignSeaRoute` üzerinden bir kez hazırlar. 11 kübik Bézier segmenti ve 3893 yay uzunluğu örneği kullanılır. Sorgu rota mesafesini ikili aramayla spline parametresine çevirir. Konum ve teğet orijinal eğriden hesaplanır.
- `CampaignRouteMotion`, hareketi işaretli hız ve rota mesafesiyle yürütür. Hızlanma ve frenleme sırasında alınan yol, kare içinde hız değişimi ve sabit hız bölümleri ayrı hesaplanarak bulunur. Yön ters çevrilirse gemi önce frenler. Mesafe 0 ile 5942,607 px arasında kalır ve sınırda dışa doğru hız sıfırlanır.
- `ScreenRouter`, yalnız Campaign açıkken mevcut Unity Input System klavyesini okur. WASD ve yön tuşları aynı eksenleri paylaşır. Karşıt girdiler birbirini iptal eder. Normalize giriş ile yerel teğetin skaler çarpımı yönü belirler. Hareket eşiği 0,28, aynı yönü sürdürme eşiği 0,18. Çapraz girdi hızı artırmaz. Doğu yönüne en düşük yatay teğet uyumu 0,525 olduğundan D veya → tüm rotada ilerler. A veya ← ters yönde çalışır.
- Gemi seyahat yönünün teğetine en kısa Z dönüşüyle yaklaşır ve durduğunda son açısını korur. Başlangıç 105 px rota mesafesinde, harita pikseli olarak yaklaşık (543,90, 1346,91) ve −141,193°. Gemi görselinin 100 × 60 px nominal alanı, 96,25 × 39,25 px görünür sınırı ve merkez pivotu kullanılır.
- `CampaignMapScreen` gemiden sonra kamerayı günceller. Takip, `03_CampaignMap.prefab` içindeki `WorldMapContent` konumunu değiştirir. Harita, rota, gemi ve node’lar birlikte hareket eder. Başlık, ilerleme çubuğu, Back ve bilgi paneli ekran katmanında kalır. `MainMenu.unity` ve gameplay sahnelerinde M4.2-D sahne değişikliği yoktur.

## Inspector değerleri

| Alan | Varsayılan |
| --- | ---: |
| Max Move Speed | 300 harita px/sn |
| Acceleration Time | 0,25 sn |
| Deceleration Time | 0,20 sn |
| Rotation Speed | 540°/sn |
| Camera Smooth Time | 0,30 sn |
| Horizontal Dead Zone | ±120 harita px |
| Vertical Dead Zone | ±80 harita px |

## Kamera ve güvenli alan

`Camera_Bounds.json` içindeki 1920 × 1080 referans kadrajı, 5760 × 2160 harita üzerinde izlenir. Kamera merkezi X 960–4800 ve Y 540–1620 aralığına, hedef ve sonuç aşamalarında sınırlandırılır. Takip, metadata’daki (0, +90) px ofset etrafındaki tolerans aşılınca hedefi kaydırır ve `SmoothDamp` ile yanaşır. Sabit 16:9 Canvas ölçeklemesi tüm konumları aynı oranda çevirir. Çözünürlük geminin harita pikseli cinsinden hızını değiştirmez.

Doğu uçtaki son 640 px boyunca hedef Y, metadata güvenli alanının alt bölümüne doğru kademeli olarak kaydırılır. Ağırlık geminin rota mesafesinden gelir. Game View’da Level 09 işaretinin merkezi, doğu uçta ekran üstünden yaklaşık 212 px aşağıda ölçüldü. Bu karede rota ve Level 09 başlıkla örtüşmedi, gemi yaklaşık 649 px ekran Y konumunda güvenli alan içinde kaldı. Kamera pasif node’ları izlemiyor. M4.2-E’de animasyonlu panel ile aktif node’un çakışması ayrıca değerlendirilmeli.

## First Voyage

`Campaign_Level_Nodes.json` verisindeki 0–108 px yaklaşma aralığı First Voyage için kullanılır. Alan içindeyken statik halo, panel ve Fight etkinleşir. Alan dışındayken panel ve halo kapanır, klavye odağı Back’e geçer. Enter ve Space alan dışında bölüm başlatmaz. Klavye onayı mevcut Mission → Dialogue → Campaign_01 akışına gider. Campaign’e girişte kullanılan onay tuşu önce bırakılmalıdır. Escape Main Menu’ye, Campaign odağına döndürür. Ekran tekrar açılınca gemi başlangıç pozuna kurulur.

## Odaklı doğrulama

- Unity 6000.3.26f1 EditMode **5/5**. On bölümün referans spline koordinatları, iki rota sınırı, tam doğu ve batı seyahati, hızlanma, frenleme, ters yön, çapraz ve dik girdi ile açı kontrolü. 30, 60 ve 144 FPS karşılığı zaman adımları.
- Gerçek MainMenu sahnesinde PlayMode **7/7**. WASD ve yön tuşlarını basılı tutma, karşıt girdiler, dönüş, kilitli bölgeden geçme ve onayın reddi, Escape, yeniden açılış, Main Menu akışları ve Enter/Space ile Campaign_01 hazırlık, diyalog ve gameplay. Fare tıklaması, hareketi ve kaydırmanın gemi konumuna etkisi için yapılan ek koşu **1/1**.
- 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View’da viewport, harita kaplaması ve TMP taşması kontrol edildi. 1920 × 1080 kayıtta rota baştan sona gidilip geri dönüldü. Başlık kamera hareketi boyunca sabit kaldı.
- Beş içe aktarılmış geometri dosyası art projesindeki kaynaklarıyla birebir eşleşti. On kıyı poligonuna karşı 3893 örnekte rota merkezinin minimum açıklığı 210,91 px ölçüldü. Nominal 100 × 60 px gemi alanı ve örnek aralığı için muhafazakâr alt sınır 151,60 px. Gemi metadata’sı görünür sprite için 160,66 px doğruluyor.
- [Sekiz Game View görüntüsü](../Art/M4_2_D_Campaign_Gameplay/) ve [ileri–geri seyahat videosu](../Art/M4_2_D_Campaign_Gameplay/09_Campaign_Navigation.mp4) yerel Unity Editor’dan alındı. Odaklı koşular derleme hatası veya C# uyarısı üretmedi. Steam kapalı uyarısı yerel UI testlerini etkilemedi.

## Manuel kabul

1. Main Menu’den Campaign’i aç. Açılış tuşunu basılı tutarken Mission açılmamalı. Gemi First Voyage’a bakmalı, panel ve statik halo görünmeli.
2. D veya → tuşunu basılı tutarak doğu uca git. Eğimlerde geminin rotada dönmesini ve kameranın iki eksende takip etmesini kontrol et. Kilitli bir node yanında Enter veya Space’e bas. Campaign ekranı açık kalmalı.
3. A veya ← ile geri dön. Tuşu yolda bırakıp kısa frenlemeyi, ardından ters yöne dönüşü kontrol et. Her iki uçta dışarıya ilerlememeli. Uçtan ters yönde kalkabilmeli.
4. First Voyage’a dönünce Fight’ı Enter veya Space ile onayla. Hazırlık ve diyalog akışını kontrol et. Ayrı bir denemede Escape ile Main Menu’ye dönüp Campaign’i yeniden aç. Seçim ve başlangıç pozu geri gelmeli.

M4.2-E için aktivasyon ve tutma aralığı, halo ve panel animasyonları, giriş onayından sonra geminin merkezlenmesi ve bölüm geçişi bekliyor. M4.2-D manuel kabulü açık.
