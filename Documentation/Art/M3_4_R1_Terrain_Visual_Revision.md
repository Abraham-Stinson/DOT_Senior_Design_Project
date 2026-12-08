# M3.4-R1 — Terrain görsel revizyonu

Level_01 test haritasında arka çimen kütlesi kalınlaştırıldı. Açık üst yüzey, değişken uzunlukta uçlar ve koyu sarkan kümeler oluşturuldu. Ayrı ön çimen, Cannon Tower, Shield Tower ve Mining Camp tabanları ile Gold Deposit’in alt kayalarını kısmen örtüyor. Toprak kaplamasında yatay tortular, farklı ölçekte kayalar ve aralarında açık toprak bölgeleri bulunuyor.

Ön ve arka çimen aynı yıkım verisini kullanıyor. Bir çimen kökü kazılırsa iki katman da o kökü kaldırıyor. Birleşen kraterlerde katı zemine bağlı sıcak kahverengi kesit bandı kalıyor. Test sarmaşıkları yerel kök noktalarını izliyor. Bir kesim bağlantılarını veya hat üzerindeki desteği kopardığında görünmez oluyorlar.

Düz zeminde temas gölgesi kullanılıyor. Eğimde kısa, yüzeyi izleyen dokulu ahşap destek çiziliyor. Bina düşmeye başladığında destek ve gölge kaldırılıyor. Cevherde yalnızca görsel çocuk destekli zeminde gömülüyor. Maden düğümü, claim konumu ve ekonomi mevcut değerlerini kullanıyor.

Bileşen Inspector’ında çimen kalınlığı, uç yüksekliği, sarkma ve ön çimen kapsamı ayarlanabilir. Ahşap rengi, temas gölgesi opaklığı, cevher gömme derinliği, toprak ve kaya ölçeği, hasar genişliği ve kararma yoğunluğu aynı bileşende. Yıkım maskesi, başlangıç checksum’ı, topoloji ve ağ protokolü önceki M3.4 sürümündeki değerleri koruyor.

## Doğrulama

Unity 6000.3.26f1 derlemesi, **4/4 odaklı PlayMode** ve **2/2 EditMode** testi başarılı. Level_01’de düz ve eğimli top yerleşimi, Shield Tower ile Mining Camp tabanları, cevherin görsel gömülmesi, çimen kökünün kesimle kaybı, birleşen kraterler, parçalanma, düşüşte destek ve gölgenin kaybolması, bağlantılı zemine yeniden oturma ve Replay sıfırlaması kontrol edildi. Placement Node ve Territory Area doğrulaması da geçti.

İlk kamera kontrolü değişken çimen uçlarının üstünde bir piksel örnekliyordu. Örnek noktası gerçek yüzey bandına alındı ve çimenin collider üstünde görünmesi ile kesimden sonra kaybolması kamera çıktısında doğrulandı.

## Kanıtlar

Ekran görüntüleri Level_01 Local PvP’de Unity kamerasından alındı. Yakın planlar aynı sahnenin detay çekimleri. Karşılaştırma, önceki M3.4 oyun görüntüsü ile bu revizyonun oyun görüntüsünü yan yana gösteriyor.

- [Unity ekran görüntüleri](M3_4_R1_Terrain_Gameplay/)
- [Güncellenen Photoshop teknik şartları](M3_4_Terrain_Asset_Specifications.md)

İki bilgisayarlı Steam görsel kabulü bekliyor.
