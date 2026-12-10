# M3.5-F2 — Competitive_01 Unity entegrasyonu

**Durum · Kullanıcı manuel kabulü bekliyor.** `Competitive_01.unity` ayrı bir iki takımlı test sahnesi olarak entegre edildi. Her iki takım aynı dört karta ve 100 başlangıç altınına erişir. Başlangıçta kurulmuş bina yoktur.

## Sahne ve koordinatlar

Üç adanın 12 kaynak PNG’si byte düzeyinde doğrulandı. Her `TerrainArtworkDefinition` ortak sol alt orijini kullanır. Artwork 192 px/birim ve fizik maskesi 64 px/birim. Her adanın ayrı fizik maskesi, collider’ı, topology kimliği ve dinamik görsel maskesi var. Çizim sırası, maskelenen arka bitki / gövde / ön bitki için −1 / 0 / +24. Batı ve doğu fizik maskeleri X = 0 ekseninde piksel piksel ayna eşidir. Merkez maskesi kendi ekseninde simetriktir.

| Ada ve ID | Sol alt orijin (X, Y) | Dünya ölçüsü | Artwork / fizik (px) |
|---|---|---|---|
| Batı · 21 | (−6.625, −5.4375) | 5.125 × 5 | 984 × 960 / 328 × 320 |
| Doğu · 22 | (+1.5, −5.4375) | 5.125 × 5 | 984 × 960 / 328 × 320 |
| Merkez · 23 | (−2.25, −0.5625) | 4.50 × 2.125 | 864 × 408 / 288 × 136 |

Tüm ada kökleri Z = 0, rotasyon 0° ve birim ölçekte. Gemi kökleri `(±8.2, −3.4, 0)`, yanaşmış Air Tender kökleri `(±9.295, −2.695, 0)`. Soldaki filo sağa, sağdaki filo sola bakar. İki oyuncu da mağaza kapalı ve aynı yuva durumunda başlar. Kamera `(0, 0, −10)`, ortografik boyut 5.625 ve oyun alanı 20 × 11.25. Campaign_01’in Sky, Clouds, Distant Islands, Distant Sea, Underwater Decoration, Underwater Overlay ve Sea Surface katmanları aynı varlıkları kullanır. `Environment/Sea/Surface` üzerindeki `SeaLevel`, görsel su çizgisi ve gameplay için Y = −3.4 sağlar.

| Gold ID | Ada | Sahne ankrajı (X, Y) |
|---|---|---|
| 1 | Batı | (−5.95, −2.25) |
| 2 | Batı | (−4, −0.953125) |
| 3 | Doğu | (+5.95, −2.25) |
| 4 | Doğu | (+4, −0.953125) |
| 5 | Merkez | (0, +1.296875) |

## Yerleşim, hâkimiyet ve ekonomi

Gerçek Local PvP açılışında iki takımın dış maden yatağı kendi gemisinin 2.75 birimlik hâkimiyetine giriyor. Üst yataklar ve orta yatak başlangıçta tarafsız. Beş yatağın runtime konumu tabloda verilen ankrajla eşleşti. Sırayla dış, üst ve orta yataklarda 15 altınlık Mining Camp kuruldu. Gemi geliri +60/dk, her tamamlanan kampın katkısı +60/dk. Üç etkin kamp toplam geliri +240/dk yaptı. Sahiplenilen cevherde Glow gizlendi.

Her iki takım da önerilen dört hava düğümünü yakalayıp 2.25 birim etkili dört Territory Balloon kurdu. Rota **80 altın**, ilk dış Mining Camp ile birlikte **95 altın** tuttu. İki açılış 100 başlangıç altınıyla yapıldı. Aynı anda iki rota tamamlandığında orta cevher contested kaldı ve iki takımın kamp komutu reddedildi. Tek taraf genişlediğinde merkez kampı ile Cannon ve Shield kurulabildi. İleri inşa ve yıkım senaryolarında test ekonomisine altın eklendi.

| Ölçüm koşulu | Geçerli Blue sütunları | Geçerli Red sütunları |
|---|---|---|
| 4 balon ve orta kamp, Cannon taşıma | Batı −5, merkez −2 / −1 / +1 **(4)** | Doğu +5, merkez −1 / +1 / +2 **(4)** |
| Dış sütunda Cannon var, iç balon eklendi, Shield taşıma | Batı −3 / −2, merkez −2 / −1 / +1 **(5)** | Doğu +2 / +3, merkez −1 / +1 / +2 **(5)** |

Sütunlar temas ankrajına göre yazıldı. Alt teraslarda X = ±3 ve ±2 için doğal destek Y = −2.546875, kule gameplay kökü Y = −2.096875. Solver iki tarafta da fiziksel poz buldu. Dört balonluk merkez rotasında alt teras `OutsideTeamTerritory` nedeniyle kapalıydı. `(−3, −1)` veya `(+3, −1)` konumundaki beşinci balonla iki sütun da açıldı. İlk dört balona göre maliyet 20 altın arttı. Dış kule, kendi dolu ±5 sütununu diğer bina için kapattı.

Merkez yan düzlüklerinin temas noktaları X = ±1, Y = 0.953125. Merkezin eğimli dış basamaklarındaki X = ±2 oturma pozları sol Y = 0.838281, sağ Y = 0.833807 çıktı. Eğimli önizleme kökleri yaklaşık X = −2.258058 ve +2.264677. Ayna eş maskede mevcut solver’ın örnekleme farkı bir fizik hücresinden küçük ve geçerli sütun sayısı iki tarafta aynı. Gerçek PvP açılış stratejileri ve uzun süreli maç dengesi kullanıcı kabulü ve daha geniş oyun testleri gerektirir.

## Yıkım, Water Death ve ağ

- Gerçek Lv3 Cannon atışı batı adasında görsel ve fizik maskesini aynı anda kesti. Doğu ve merkez maskelerinin özetleri değişmedi. Dış Gold Deposit aynı adadaki daha alçak yüzeye düştü ve yeniden kullanılabilir oldu. Her takımın dış kampı satıldığında Gold Deposit sahipliği ve Glow geri geldi.
- Kontrollü kuru terrain kesiklerinde batıdaki Cannon aynı bağlı parçaya daha alçak bir pozda yeniden oturdu. Merkez adanın eğimli dış kenarından batı adasına düşen Cannon, `DifferentTerrain` nedeniyle yok oldu. Batı adasının maskesi bu merkez kesiğinde değişmedi.
- Kontrollü su altı kesikleri, Y = −3.4 altında fizik ve görsel maskeyi birlikte güncelledi. Altta sağlam su altı arazisi varken kule tabanı suya girip düşmeye devam etti. `WaterDeathPoint` deniz çizgisine ulaştığında bir `WaterDeath` bildirimi ve bir patlama oluştu. Su altı yüzeyi test takımı hâkimiyetinde olduğu halde kara düğümü üretmedi. Aynı maçta kuru merkez adaya yeni Cannon kurulabildi.
- Yerel FishNet’te bağımsız artwork maskelerine terrain olaylarının uygulanması ve ayrı istemcinin gameplay mesaj alışverişi doğrulandı. Competitive_01 açılışı Editor Local PvP kapsamındadır. Campaign açılışı, bağlı sahne akışı ve su çizgisi kontrolleri mevcut sahnede geçti. İki bilgisayarlı Steam manuel kabulü bekliyor. [Bekleyen Steam QA](PendingMultiplayerAcceptance.md)

## Odaklı Unity testi

Unity **6000.3.26f1** derlemesi başarılı. Seçili koşuların son sonuçlarında **12/12 ayrı vaka** geçti. Testler gerçek sahne ve prefabları, mağaza ve inşa için klavye girdisini kullanır. Test sürücüsü senaryo noktalarına Air Tender konumunu ayarlayarak ilerler.

| Kapsam | Son sonuç |
|---|---:|
| Competitive_01 başlangıç, iki ayrı takım teras ve maden akışı, contested, iki farklı iniş ve Water Death | 7/7 |
| Campaign_01 ana menü açılışı, teras/düşüş ve su çizgisi | 3/3 |
| Yerel FishNet ayrı istemci ve bağımsız terrain maskeleri | 2/2 |

İlk koşulardaki test sorunları deniz değerinin kayan nokta toleransı, geminin `TerritorySource` alt bileşeni, eşzamanlı maden ödemesi, patlama nesnesinin kısa ömrü ve yıkım sonrası kontrol konumuyla ilgiliydi. Testler gerçek satın alma kesintisini gelirlerden bağımsız ölçer. Oyuncu kurallarında değişiklik gerekmedi. Tam regresyon, Windows build ve iki bilgisayarlı Steam testi bu entegrasyon kapsamı dışında kaldı.

## Game View kanıtları

Yedi PNG gerçek Unity PlayMode Game View’dan **1920 × 1080** olarak alındı. Başlangıç kadrajı üç adayı, iki rıhtımı ve su çizgisini gösteriyor. Açık mavi arka plan üzerinde mavi territory sınırı ve yerleştirme düğümleri seçilebiliyor.

1. [Başlangıç görünümü](../Art/M3_5_F2_Competitive_01_Gameplay/01_Competitive_Start.png)
2. [Mavi hâkimiyet ve düğümler](../Art/M3_5_F2_Competitive_01_Gameplay/02_Blue_Territory_Placement.png)
3. [Kırmızı hâkimiyet ve düğümler](../Art/M3_5_F2_Competitive_01_Gameplay/03_Red_Territory_Placement.png)
4. [Merkezi ada ve Mining Camp](../Art/M3_5_F2_Competitive_01_Gameplay/04_Central_Island_Access.png)
5. [İki takımın madenleri ve savaş binaları](../Art/M3_5_F2_Competitive_01_Gameplay/05_Mines_And_Combat_Buildings.png)
6. [Contested territory](../Art/M3_5_F2_Competitive_01_Gameplay/06_Contested_Territory.png)
7. [Gerçek Cannon kesiti ve taşınan cevher](../Art/M3_5_F2_Competitive_01_Gameplay/07_Terrain_Destruction.png)

## Geliştirici erişimi ve manuel kabul

1. Unity 6000.3.26f1 ile `Assets/Scenes/MainMenu.unity` açın ve Play’e basın. Menü açıkken **Tools → Gameplay → Test Competitive_01 (Local PvP)** komutunu seçin. Bu komut ortak additive savaş açılışını kullanır ve iki koltuğa aynı test kartlarını verir. Campaign ilerlemesi, oyuncu menüsü ve Windows Gameplay build profili kendi mevcut akışlarını kullanır.
2. Başlangıçta 100’er altın, kıçta yanaşmış Air Tender’lar, üç ada ve beş cevher kontrol edin. Gemiye en yakın cevherde iki taraf da Mining Camp kurup geliri izlesin. İki takımın aynı bina kartlarına eriştiğini doğrulayın.
3. Mavi için `(-7, -1) → (-5, 0) → (-3, 1) → (-2, 2)` hava düğümlerine sırayla birer balon kurun. Kırmızı için X işaretlerini değiştirin. Her balonun inşası bitince sonraki düğümü deneyin. Bir takım önce varırsa merkezde madeni ve iki yan kule terasını kontrol edin. İki takımın zinciri kurulu iken boş merkez cevherinin Mining Camp’e kapandığını doğrulayın.
4. Dış ±5 sütununa bir kule kurun. Dört balondan sonra alt ±2 ve ±3 sütunlarının hâkimiyet dışında kalmasını gözleyin. Aynı tarafta `(±3, −1)` düğümüne bir balon daha kurup alt terasları tekrar deneyin. Dolu sütuna ikinci kule kurulamadığını kontrol edin.
5. Gerçek Cannon atışıyla cevherin altını kesin. Diğer iki adanın aynı kaldığını, cevherin düşüp yeni temas bulduğunu, görsel ve fizik maskelerinin birlikte değiştiğini izleyin. Su çizgisinin altına kadar bir kuleyi düşürün. Temel üstündeki `WaterDeathPoint` Y = −3.4’e ulaştığında tek patlama olmalı. Su altında kara düğümü oluşmamalı.
