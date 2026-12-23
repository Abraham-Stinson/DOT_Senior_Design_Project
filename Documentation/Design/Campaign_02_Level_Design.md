# Campaign_02 · Kırık Geçit

**Görev** Batıdaki güvenli madeni işlet, karşı kıyıya ileri üs kur ve doğudaki düşman HQ’yu yok et. Oyuncu alçak geçitte hızlı ama kırılgan bir mevziyle yüksek yan rafta daha uzun bir genişleme rotası arasında seçim yapar.

![Campaign_02 onaylı yan görünüş şeması](../Art/Campaign_02_Layout/Campaign_02_Schematic.png)

| Alan | Önerilen tasarım |
| --- | --- |
| Harita ve inşa | Mevcut kamera ve su çizgisini referans al. Batı ve doğu terasları düz ve kuru ilk inşa yüzeyleri sağlar. Alçak orta ada çekişmeli altın yatağını taşır. Ayrık üst raf üzerinden orta adaya yukarıdan ateş edilebilir. Doğu sırtı top hatlarını böler. Ana teraslar maden ve kuleye, raf tek kuleye yer verir. |
| Başlangıç ve ekonomi | Blue HQ batıda, Red HQ doğuda. İki Air Tender bağlı başlar. Hazır bina yok. Taraf başına 100 G ve mevcut 60 G/dk pasif gelir başlangıç önerisidir. Batı ve doğuda birer korunaklı yatak, ortada genişleme ödülü vardır. |
| AI | Önce doğu yatağına yatırım yapar, ardından çekişmeli sahayı gören top mevzisi kurar. Shield Tower ile doğu mevzisine savunma kurması, oyuncunun bu kartla Campaign’deki ilk karşılaşmasını sağlar. Orta yüzey hasarlıysa güncel destek ve menzil kontrolleriyle alternatif doğu adayı seçer. Mevcut satın alma, bütçe ve fizik kuralları kullanılır. |
| Blue oyuncu | Territory Balloon, Mining Camp, Cannon Tower. |
| Red AI | Territory Balloon, Mining Camp, Cannon Tower, Shield Tower. |
| Bölüm ilerlemesi | Campaign_01 zaferi Campaign_02 erişimi için önerilir. |
| Yıldızlar | Zafer için düşman HQ’yu yok et. Hız için aktif savaş süresi en fazla 6 dakika. Hayatta Kalma için Blue HQ canı en az %50. Bu eşikler oynanış testlerine göre dengelenecek. |

## İlk zafer ödülü

1. İlk Campaign_02 zaferi Shield Tower’ı kalıcı olarak açar ve ödülün alındığını kaydeder.
2. Kart kazanma animasyonu Victory UI açılmadan önce oynar. Animasyon tamamlanınca Victory UI gösterilir.
3. Oyuncu Enter ile animasyonu geçip doğrudan Victory UI’a ulaşabilir. Kalıcı açılım geçişten bağımsızdır.
4. Tekrar zaferlerinde Victory UI doğrudan açılır. Kart kazanma sekansı bir kez oynar.

Onaylı yan görünüş şeması üretim referansıdır. Yükseklikler, kule yörüngeleri ve krater sonrası destek Unity entegrasyonunda sınanacak. Kalıcı açılım ve ödül animasyonu uygulama için onaylı tasarım kararlarıdır.
