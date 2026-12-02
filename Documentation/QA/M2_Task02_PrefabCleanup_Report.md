# M2 Finalization · Görev 02 · Prefab teknik ve görsel düzenleme

Sekiz mevcut prefab, Unity 6000.3.26f1’de kullanılmak üzere basit, özgün 2D sprite’larla güncellendi. Görseller şeffaf PNG, merkez pivotu, 100 PPU, Full Rect, bilinear filtre ve mipmap kapalı olarak içe aktarılıyor. Dünya ölçeği görsel boyutlarına göre eşlendi. Örneğin, Zeppelin’in eski 0,85 × 0,40 görseli artık aynı ölçüdeki 85 × 40 sprite’lardan oluşuyor.

| Prefab | Yeni sprite’lar | Teknik düzenleme |
|---|---|---|
| Ship | ShipHull, ShipTeamSail | Ahşap gövde ile takım yelkeni ayrıldı. Yelken, su çizgisindeki gövdenin üstünde ve sağlık barının altında. |
| Zeppelin | ZeppelinRig, ZeppelinTeamEnvelope | Gondol ve kuyruk nötr. Takım rengi eski ZeppelinVisual renderer’ında kalıyor. |
| Territory Balloon | BalloonRig, BalloonTeamEnvelope | İpler ve sepet nötr. Takım rengi dikey balonda. |
| Mining Camp | MiningCampTimber, MiningCampTeamRoof | Tahta, kapı ve cevher nötr. Takım rengi çatıda. |
| Cannon Tower | CannonTowerBase, CannonTowerTeamPlate, CannonBarrel, CannonPivot | Gövdede takım plakası var. Metal namlu ve pivot göbeği mevcut TurretPivot altında. |
| Shield Tower | ShieldTowerBase, ShieldTowerTeamPlate, ShieldEmitter | Plaka takım renginde. Anten mevcut TurretPivot altında ve sıfır derecede +X’e bakıyor. Görsel kalkan katmanları mevcut runtime sistemiyle çiziliyor. |
| Cannon Projectile | CannonShot | Koyu mermi ayrı ProjectileVisual çocuğunda. Seviye ölçeği root üzerinden uygulanıyor. Çarpışmada mevcut daire sprite’ı kullanılıyor. |
| Gold Deposits | GoldOre | Cevher mevcut Visual nesnesinde. Deposit konumu ve işgal durumuna bağlı görünürlük aynı referansla çalışıyor. |

[PNG sprite klasörü](../../Assets/Gameplay/Art/Placeholders) · [Prefab klasörü](../../Assets/Gameplay/Prefabs)

## Script ve referanslar

`TeamColorVisual.cs` yalnızca seçilen bina renderer’ına takım rengi uygular. `BuildingPlacementController.cs` hem normal yerleştirmede hem de çok parçalı taşıma önizlemesinde bu işaretlemeyi kullanır. Önizleme, kaynak sprite’ların konum, dönme, malzeme ve göreli sıralamasını korur. `BalloonPlacementController.cs` geçersiz yerleştirme saydamlığını iki katmana da verir. Ahşap ve ipler kendi RGB değerlerini korur. `CannonProjectile.cs` mermi sprite’ından çarpışma sprite’ına geçişi görsel düzeyde yapar.

Prefab GUID’leri ve mevcut obje kimlikleri korundu. Root transformları, footprint, combat hitbox, TerritorySource, DockPoint, Muzzle, TurretPivot, ShieldOrigin ve HP/etkileşim/cooldown konumlarını tanımlayan veri alanları denetlendi. Sahne dosyaları değişmedi. Yerleştirmede runtime BuildingActor ve BuildingSupport aynı footprint üzerinden çalışır.

## Network Zeppelin variant’ları

Zeppelin → NetworkZeppelin → NetworkZeppelinBlue ve NetworkZeppelinRed zinciri Unity PrefabUtility ile doğrulandı. Üç variant da baz prefabın iki yeni sprite’ını çözüyor. Kırmızı override mevcut ZeppelinVisual renderer’ını renklendiriyor ve nötr gondola uygulanmıyor. Variant’lara ait YAML dosyaları, FishNet spawnable kayıtları, NetworkObject, sunucu yetkili NetworkTransform ve kurulu ZeppelinNetworkInput bileşenleri korundu. Kontrolün kapsamı prefab importu ve referans çözümlemesidir.

## Gameplay değerleri ve mevcut farklılıklar

- Level_01’de gemi alanı 2,75, balon yerleştirme alanı 2,25 ve grid aralığı 1. Cannon Tower HP 15/20/25, hasar 5/7/10, hız 5,5/8,5/12,5, yarıçap 0,30/0,45/0,60, cooldown 12/13/14 ve satın alma/upgrade maliyetleri 45/60/90.
- Shield Tower HP 15/17/20, katman sayıları 2/3/4, yarıçap 2,0, açı 90°, cooldown 33/36/38 ve upgrade maliyetleri 45/60. Mermi kalkan duraklaması şu an 0,12 sn. Yeşil trajectory ve kapalı sarı impact preview ayarları korundu.
- **Mevcut veri farkı**. Normal bina territory değeri Level_01’de serialize edilmiyor ve mevcut BuildingPlacementController varsayılanı 2,75. İstemde hedef 1,50. İki Shield Tower slotunda prefab alanı boş ve maliyet 50 kayıtlı. İstemde satın alma değeri 45. Bu farklar görsel teslimde olduğu gibi bırakıldı. Hasar değerlerinin maç içi uygulanması, aktif kalkan upgrade’i ve zemin düşüş kuralları bu odaklı koşunun kapsamı dışındaydı.
- Çalışan mermi hasar ve terrain ayrımına, kalkan katmanı duraklamasına ve bağlantılı zemin iniş koduna müdahale edilmedi. Görev 01 debug izni varsayılan olarak kapalı.

## Görsel kayıtlar ve kullanıcı kontrolü

[Kule taşıma · Level_01](M2_Task02/Task02-Carry.png) · [Placeholder görselleri · Level_01](M2_Task02/Task02-Level01.png)

İkinci kare, aynı Level_01 sahnesinin doğrulama kopyasında bazı prefabların geçici olarak yerleştirildiği bir görünüm. Sahne kaydedilmedi. Kalkan katmanları runtime’da etkinleştirildi.

Unity’de Level_01’i doğrudan açın ve normal kontrol için debug iznini kapalı bırakın. Gemi yakınında Cannon Tower satın alın. Taşıma sırasında gövde ve döner parçaları görün. Geçerli zemin noktasına yerleştirip dock ve ateş sonrası undock ile iki Zeppelin katmanını kontrol edin. Shield Tower’ı görsel olarak görmek için mevcut prefabı Level_01’in geçici Editor örneğine yerleştirin. Böylece boş satın alma slotuna dokunmadan anten, ShieldOrigin ve DockPoint’i inceleyebilirsiniz.

## Son doğrulama · 2 Aralık 2026

Unity Editor derlemesi başarılı. Son odaklı PlayMode koşusunda 3/3 test geçti. Unity import kontrolü sekiz prefab ve üç network variant’ında eksik script, boşa düşmüş nesne bağlantısı veya çözülemeyen sprite bulmadı. Önceden var olan BuildingFallTests.cs içindeki CS0252 uyarısı derleme çıktısında görüldü.

Level_01’de iki takımın Ship ve Zeppelin sprite’ları kontrol edildi. Gerçek Cannon Tower satın alma ve yerleştirme yolu çok parçalı önizlemeyi, BuildingActor eklenmesini ve tabanın mevcut terrain desteğine oturmasını doğruladı. Cannon namlusu döndü ve Muzzle mevcut pivotu izledi. Dock işleminde iki Zeppelin renderer’ı kapandı, undock çağrısında ikisi de geri geldi. HP barı ve cooldown sayacı mevcut yüksekliklerinde, yeşil highlight mevcut renderer’da görüldü. Otomatik tuşla undock bu sınırlı koşuda doğrulanmadı.

Mining Camp gerçek satın alma akışında iki parçalı taşındı, mevcut cevher node’una yerleşti ve işgal edilen Gold Deposit görseli kapandı. Doğrulama kopyasına eklenen Shield Tower’da anten pivotu döndü, başlangıç noktası doğru Transform’da kaldı ve iki runtime katmanı etkinleşti. Mevcut Cannon Projectile regresyonunda gerçek çarpışma 626 terrain pikseli kaldırdı. Bu görev için kapsamlı QA, Windows build veya iki bilgisayarlı Steam koşusu gerçekleştirilmedi.
