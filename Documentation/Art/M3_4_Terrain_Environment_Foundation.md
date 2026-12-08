# M3.4 — Destructible Terrain & Environment Foundation

Level_01’de mevcut arazi maskesine çimen, sıcak toprak ve kayalar ile koyu kesit yüzeyi eklendi. Geçici görseller özgün prosedürel desenlerdir. Onaylı Photoshop kaplamaları daha sonra aynı bileşenin tile alanlarına bağlanabilir. [Photoshop teknik şartları](M3_4_Terrain_Asset_Specifications.md)

## Teknik yöntem

- Level_01’in başlangıç profilinde eğim birleşimleri yuvarlatıldı. Görsel yüzey ve mevcut satır tabanlı collider aynı **800 × 352 / 64 px/birim** maskeyi kullanıyor. Çimen ve kesit renklerinin kenar yumuşatması simülasyon maskesini etkilemiyor.
- Mevcut yıkım ve topoloji akışı devam ediyor. Kesilen hücreler ve topoloji temizliğinde silinen kırıntılar görsel iz bırakıyor. Çimen, toprak ve hasar aynı güncel alfa ile kesiliyor. Yeni kraterlerde sağlam çimen oluşmuyor. Hasar genişliği ve yoğunluğu, çimen kalınlığı, renkler ve tile karışımı Inspector’dan ayarlanabiliyor.
- Her kesimde yalnızca değişen **64 × 64** bloklar ve hasar bandının eriştiği çevre bloklar yeniden hesaplanıyor. Tamponlar tekrar kullanılıyor. Unity’ye her kesimden sonra tek texture güncellemesi gönderiliyor. Ağda mevcut arazi kesim günlüğü ve başlangıç checksum doğrulaması kullanılıyor.
- Düz zeminde Cannon, Shield ve Mining Camp tabanları mevcut ankraja oturuyor. Eğim boşluğu, gameplay ayak izinin görünür kaideden geniş olmasından ve yerleştirmenin en yüksek temas noktasını kullanmasından kaynaklanıyordu. Küçük görsel takoz yalnızca doğrulanmış, kesintisiz ve aynı bileşene ait bir eğim üzerinde çiziliyor. Düşen bina, desteksiz yüzey ve ani uçurum için görünmüyor. Bina kökü, collider, destek ve iniş kuralları korunuyor.

## Harita kategorileri

| Kategori | Tasarım standardı |
|---|---|
| **Test Map** | `Level_01` gameplay, asset entegrasyonu, terrain yıkımı ve ağ geliştirme sahnesidir. Bugünkü sahne adı ve dört modun geçici başlatma yönlendirmeleri korunur. |
| **Campaign Maps** | M4’te bölüm referanslarıyla üretilir. Hikâye, zorluk ve hedefe göre asimetrik adalar, farklı yükseklikler ve kaynak dağılımları uygundur. |
| **Competitive Maps** | Local PvP, Battle vs AI ve Steam Multiplayer için ortak havuz. Yatay simetrik maske ve kaynaklar, eş başlangıç yüksekliği, gemi ve filika başlangıçları, inşa alanı ve stratejik erişim. |

## Doğrulama

Unity 6000.3.26f1 derlemesi başarılı. **7/7 odaklı PlayMode ve 2/2 EditMode testi geçti.** Unity kamera testinde sağlam toprak, kesitte açılan boşluk ve katı kenardaki kararma piksel değerleriyle doğrulandı. Level_01 Local PvP’de gerçek mağaza alımları ve placement node’ları ile düz ve eğimli Cannon, Shield ve Mining Camp yerleşimi kontrol edildi. Kontrollü terrain kesimleri tek krater, üst üste hasar, ayrık bileşen, bina düşüşü ve aynı bağlı zemine yerleşmeyi sınadı. Mevcut ayrık parçaya iniş testi, yıkım kuralını doğruladı. Gerçek Cannon atışı ve Replay testi terrain maskesini ve görsel kesit verisinin sıfırlanmasını kontrol etti.

Level_01’in başlangıç checksum’ı **3024A2D1**. Her iki Steam ucu aynı sürümü kullanmalı. İki bilgisayarlı Steam kabulü bekliyor. [QA kabul listesi](../QA/PendingMultiplayerAcceptance.md)

[Ekran görüntüleri](M3_4_Terrain_Gameplay/)
