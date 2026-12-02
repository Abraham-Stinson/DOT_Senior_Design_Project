# M2 Finalization · Görev 03 · Gameplay QA

Unity 6000.3.26f1 · 2 Aralık 2026

## Konfigürasyon ve düzeltmeler

| Öncelik | Sorun ve kök neden | Kalıcı düzeltme |
|---|---|---|
| Yüksek | BlueBuildingPlacement ve RedBuildingPlacement, Level_01 içinde Shield Tower için boş prefab başvurusu ve 50 altın taşıyordu. Satın alma, boş referansta işlemi reddediyordu. | İki sahne slotu mevcut ShieldTower prefab GUID’ine bağlandı ve maliyet 45 olarak kaydedildi. Yeni controller varsayılanı da 45. |
| Yüksek | Normal bina radius alanı iki sahne controller’ında kayıtlı değildi. Kod 2,75 varsayılanını uyguluyordu. | Her iki Level_01 instance ve kod varsayılanı 1,50. |
| Orta | Level_01 balon satın alma akışı 2,25 kullanıyordu. Balon prefabı ve sahnedeki pasif eski balon kaynağında 2,75, controller varsayılan slotunda 3,50 kalmıştı. | Prefab, eski kaynak ve iki controller varsayılanı 2,25 ile eşlendi. |
| Orta | Yerleştirme gemi koruması tüm SpriteRenderer sınırlarını tarıyordu. Görev 02’de yelken eklenince yelkenin boş köşeleri bile gameplay engeli oluşturabiliyordu. Her aday node yeni bir renderer dizisi de oluşturuyordu. | Adaylar, önbelleğe alınan CombatTarget ve mevcut gemi hitbox boyut/offset verisi üzerinden karşılaştırılıyor. Gemi görselleri ve hitbox değişmedi. |
| Test | Üç BuildingFall testi aynı bileşendeki oyuk tabanını eski DifferentSurfaceLayer kuralına göre reddetmeyi bekliyordu. | Eski beklenti yerine açık, kapalı ve dinamik oyuklarda geçerli bileşen üzerinde aşağıya iniş ve terminal olay üretmeme sınandı. Bağımsız arazi ve kopmuş parça ret testleri korundu. |

Doğrulanan kayıtlı konfigürasyon gemi/balloon/normal radius 2,75/2,25/1,50, grid 1 ve oyuncu başına 100 altın ile 1 altın/sn pasif gelir. Mining Camp 15 altın, 5 altın/5 sn. Balloon 20 altın. Gemi/Balloon/Mining HP 30/5/10.

| Kule | L1/L2/L3 değerleri |
|---|---|
| Cannon Tower | HP 15/20/25, hasar 5/7/10, hız 5,5/8,5/12,5, patlama yarıçapı 0,30/0,45/0,60, cooldown 12/13/14 ve maliyet 45/60/90 |
| Shield Tower | HP 15/17/20, katman 2/3/4, cooldown 33/36/38 ve maliyet 45/45/60. Dış yarıçap 2,0, açı 90°, katman aralığı 0,10 ve mermi duraklaması 0,12 sn |

L1 satın alma maliyeti sahne slotunda yaşar. Upgrade varlığındaki L1 upgrade maliyeti 0 ve sonraki seviyeler tabloyla eşleşir. Nişan ve hareket Inspector değerleri korunmuştur.

## Dosyalar

- Sahne ve prefab. [Level_01](../../Assets/Gameplay/Scenes/Level_01.unity) ve [TerritoryBalloon](../../Assets/Gameplay/Prefabs/Buildings/TerritoryBalloon.prefab).
- Runtime. [BuildingPlacementController](../../Assets/Gameplay/Scripts/Buildings/BuildingPlacementController.cs), [BalloonPlacementController](../../Assets/Gameplay/Scripts/Buildings/BalloonPlacementController.cs) ve [CombatTarget](../../Assets/Gameplay/Scripts/Combat/CombatTarget.cs).
- Testler. [GameplayConfigurationTests](../../Assets/UI/Tests/EditMode/GameplayConfigurationTests.cs), [LocalGameplayTests](../../Assets/UI/Tests/PlayMode/LocalGameplayTests.cs), yeni Unity .meta dosyaları ve güncellenen [BuildingFallTests](../../Assets/UI/Tests/PlayMode/BuildingFallTests.cs).

## Gameplay doğrulama matrisi

| Alan | Otomatik kapsam | Açık kalan |
|---|---|---|
| Territory ve yerleştirme | Takım birliği, contested nokta reddi, uzak/geçersiz konum, footprint çakışması, balon havaya kurulum, iki takım Shield Tower satın alma/yerleştirme, tek tahsilat, yetersiz bakiye, tek iade, çok parçalı önizleme, görünür node işareti, node’suz küçük ölçek ve yakalanınca tam ölçek | Tüm saha boyunca node’ların görsel okunabilirliği |
| Ekonomi ve maden | Bağımsız bakiye, pasif üretim eşiği, iki madenin toplu üretimi, gerçek satın alma ile yalnız uygun cevhere yerleştirme, aynı cevhere ikinci kampın reddi ve ölümden sonra yeniden yerleştirme, destek kaybında üretim durması, geçerli/geçersiz upgrade maliyeti | Uzun süreli üretim ve yeniden yerleştirmenin elle takibi |
| Kule etkileşimi | Takım filtresi, en yakın kule, yerel iki oyuncunun birlikte dock olması, taşıma sırasında dock reddi, büyüyen highlight, kontrol ve görünürlük değişimi, Space/Enter ile otomatik undock ve çift işlem koruması, cooldown sayacı, dock dışında cooldown upgrade’i, yıkımda serbest kalma | Klavye ve ekran üzerinden uzun oturum kullanım hissi |
| Cannon ve direct hit | Dört yön, hızlanma ve üç hız sınırı, yeşil preview, kapalı sarı impact, taramalı hızlı çarpışma, yaşam süresi, düşman bina/gemi hasarı, komşunun hasar almaması ile dost hedef ve Zeppelin geçişi, arazi isabeti ve alansal hasar olmaması, upgrade sırasında alınmış hasar ve havadaki mermi değerleri | Farklı framerate ve çok sayıda eşzamanlı mermi altında görsel kabul |
| Zemin ve yıkım | Gerçek satın alınmış Cannon Tower krater düşüşü ve hareket eden territory, geçici binada sivri tepe/tekrar düşme, bağımsız arazi ve kopmuş parça reddi, alt sınır, X ve rotasyon, destek/lifecycle ve registry temizliği | Gerçek Mining Camp ve Shield Tower için tüm eğim/tepe/ada düşüş varyasyonlarının ayrı ayrı elle tekrarı |
| Kalkan | 3×3 × sağlam/bir katman kırık, ayrı fiziksel temaslar, duraklama boyunca sabit poz ve hız, sürüm düşüş istatistikleri, tahmin ve gerçek temas noktası, dost geçişi, 360° nişan örnekleri, iç katman upgrade’i, kırık katmanın geri gelmemesi, cooldown/açı koruması ve kapasiteyle yeniden etkinleşme | Bütün açılarda görsel çizgi ve çok uzun fizik oturumları |
| Prefab ve debug | Sprite ve variant zinciri, FishNet spawn listesi ve otorite ayarı, normal maçta geliştirme binası olmaması, normal tıklama, gerçek mermiyle terrain kesme, açık izinle eski araçlar | Windows oyuncusu ve iki hesaplı Steam kabulü kapsam dışı |

## Derleme ve test sonuçları

| Paket | Geçti | Başarısız | Atlandı | Kayıt |
|---|---:|---:|---:|---|
| EditMode | 54 | 0 | 0 | [NUnit sonucu](M2_Task03/EditMode.xml) |
| PlayMode | 42 | 0 | 0 | [NUnit sonucu](M2_Task03/PlayMode.xml) |

Unity derlemesi başarılı. Son PlayMode koşusuna gerçek tek hesaplı Steam lobi/host ve teknik sahne regresyonları dahil. 3×3 kalkan testi sağlam ve bir katmanı kırılmış durumda 18 alt senaryo çalıştırdı. Testler Level_01’i ve mevcut prefabları kullanıyor. Yeni test sahnesi eklenmedi.

İlk hedefli koşulardaki başarısızlıklar ayrıştırıldı. Eski tasarım beklentisi oyuk testleriyle ilgiliydi. Test düzeneği sorunları, açık oyuk patlamasının uzakta ürettiği ek bileşenin toplam sayıya katılması, boş pikselin zemin referansı olarak seçilmesi, fizik temas pozlarında tam float eşitliği ve bir test importunun eksikliğiydi. Oyuğun gerçek zemin bağlantısı, başarılı iniş ve temasın piksel altı toleransı artık doğrudan denetleniyor. Son koşulda açık otomatik test hatası kalmadı. Windows build, iki bilgisayarlı Steam ve matristeki manuel kabul maddeleri çalıştırılmadı.

## Teknik borç ve entegrasyon sınırı

Üretim kodu yalnız somut konfigürasyon ve gemi/yerleştirme hataları için değişti. GoldEconomy, MiningCamp, Cannon/Shield ve CombatTarget içindeki yerel tek sahneli Editor guard’ları korunuyor. MainMenu üzerinden yüklenen ek Level_01 ve çevrimiçi maç, entegre yerel üretim, satın alma ve savaş döngüsü için kabul edilmiş değildir. İleride savaş oturumu otoritesi, giriş komutları, economy/placement/aim/health senkronizasyonu ve yayınlanan olayların sonlandırma politikası birleştirilmelidir. Prefab ve mevcut Steam host regresyonu, bu savaş sistemlerinin iki uçta çalıştığını kanıtlamaz.

Sahne kapanışı oda ve ağ testleri dışında yerel kule, territory, footprint ve deposit registry’lerinin boşalmasıyla kontrol edildi. Aktif gameplay kodunda HP/altın alt sınırları ve tek kullanımlı mermi patlama kilidi mevcut. Toplu fizik yükü altında Physics2D.SyncTransforms ve trajectory tarama maliyetleri profil ölçümü bekliyor.

## Kısa manuel kontrol

1. Level_01’i Editor’da tek başına açın. Debug izni kapalıyken sol tıkla arazi değişmediğini ve test binaları bulunmadığını görün. İki takımla gemi yakınında Shield Tower satın alın ve 45 altın düşüşünü doğrulayın.
2. Bir Cannon Tower ve bir Shield Tower kurun. İki tarafta dock, nişan, birlikte ateş/kalkan kullanımı ve otomatik undock yapın. Taşıma önizlemesinin yakalama halinde tam ölçeğe geçişini ve cooldown/hit barlarını kontrol edin.
3. Maden alanında ikinci Mining Camp’i aynı cevhere yerleştirmeyi deneyin. Mevcut kamp kaldırıldıktan sonra cevherin yeniden alınabildiğini kontrol edin.
4. Düşük ve yüksek seviyeli mermilerle kalkanı kırın. Aktif kalkanı yükseltip kırılmış dış katmanın dönmediğini ve yeni iç katmanı görün. Yeni Play oturumunda zemini ve kayıtların temiz başladığını doğrulayın.
