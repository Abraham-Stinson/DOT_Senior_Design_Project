# M4.13 — Enemy AI uygulama ve doğrulama raporu

**M4.13 teknik olarak tamamlandı.** M4.13-A ve B kullanıcı tarafından kabul edildi. M4.13-C–J uygulandı ve M4.13-K teknik doğrulaması tamamlandı. Nihai kullanıcı oynanış kabulü ve M4.14 balans değerlendirmesi açık.

## İlerleme kaydı

- **Temel.** Kullanıcı M4.13-A teknik tasarımını ve M4.13-B pilot altyapısını kabul etti. Önceki pilot ve hareket kuralları temel alındı.
- **C–D.** Gerçek takım ekonomisi, mevcut deste, düğüm üretimi ve pilot üzerinden satın alma, taşıma, yeniden doğrulama ve yerleştirme bağlantıları eklendi. Otomatik maç doğrulaması sürüyor.
- **E–H.** Mevcut kule kontrolüne yatay ve dikey nişan girdisi, atış ve yükseltme bağlandı. Mevcut mermi tahmini, utility kararları, kargo kurtarma ve üç zorluk profili eklendi. Taktik doğrulama sürüyor.
- **I–J.** Rakip pilot ve karar sistemi yalnız Campaign ve Battle vs AI rakip koltuğuna bağlandı. İlk Competitive koşusunda başlangıçta kapalı HQ mağazası tespit edildi ve pilot mevcut OPEN SHOP işlemini kullanacak şekilde düzeltildi. Sonraki Normal koşusunda Red takım gerçek Mining Camp, Territory Balloon ve Cannon Tower inşa etti ve mermisi rakip HQ'ya ulaştı.
- **K.** Birleşik koşuda Campaign_01 tutorial gerçek tuş girdileriyle tamamlandı. Rakip, ilk serbest savaş senaryosunda 11 bina yerleştirdi, maden ödemesi aldı, topu yükseltti ve 9 atış yaptı. HQ sağlığı gerçek mermi hasarıyla sıfıra ulaştı. Geçerli Shield destesinin bulunduğu ayrı senaryoda rakip iki katmanlı Shield etkinleştirdi ve mevcut 45 G bedelle yükseltti. Diğer sonuçlar kapanış tablosunda kaydedilir.

İlk birleşik koşu **EditMode 3/3 ve PlayMode 9/9** geçti. Bu koşu üç zorlukta satın alma, inşa ve ateşi, Normal'de gerçek HQ hasarını, Campaign'de gerçek HQ yıkımını, geçerli Shield destesinde savunma ve yükseltmeyi, ayrıca eski pilot, Local PvP duraklatma ve simüle gamepad sonuç menüsü senaryolarını içerdi.

Son genişletilmiş koşuda **EditMode 3/3 ve PlayMode 6/7** geçti. Campaign'de gerçek tutorial sonrasında AI 12 bina yerleştirdi, 13 mermi ateşledi, iki upgrade yaptı ve maden ödemesi aldı. Gerçek mermi hasarı HQ'yu sıfırladı ve sonuç arayüzü açıldı. Skip Tutorial, Pause/Resume, cihaz ayrımı, gerçek arazi revizyonundan sonra pilotun yeniden planlaması ve Shield aktivasyonu da geçti. Normal Competitive maçında AI top mermileriyle rakip HQ'yu yok etti ve sonuç arayüzü açıldı. Rematch testi, sonuç ekranının tuş bırakma koruması açılmadan gönderdiği onayla zaman aşımına uğradı. Test girdi korumasını bekleyecek şekilde düzeltildi.

Düzeltilen odaklı **PlayMode 1/1** geçti. Normal AI gerçek ekonomi, inşa ve atışla yeniden maç sonucuna ulaştı. Aynı anda gönderilen Space ve Enter tek Rematch başlattı. Yeni Versus sırasında rakip yeniden oluşturuldu, atış sayacı sıfırlandı, Normal profil korundu ve gameplay kapısı kapalı kaldı. Doğrulama loglarında beklenmeyen gameplay istisnası görülmedi.

## Mimari ve gerçek gameplay bağlantıları

- `EnemyAiBrain` gerçek bakiye ve dakika başı geliri, aktif madenleri, kendi kulelerini, kullanılabilir yatakları, HQ sağlığını ve gözlemlenen mermileri okur. İhtiyaca göre ekonomi, genişleme, saldırı, savunma, upgrade veya toparlanma planı seçer.
- `AiPilotDriver` görev sürerken aynı planı yürütür. Hareket ve HQ yanaşması mevcut motordan gelir. Alış, iptal, kule etkileşimi ve atışlar maç ve takım yetkisi açıkken mevcut işlemlerden geçer.
- Düğüm ön taraması ve canlı yerleşim aynı üreticileri kullanır. Geçerli deste, sahiplik, su seviyesi, güncel arazi desteği, kargonun fiziksel açıklığı ve çakışma denetlenir. İnşa sırasında pilot mevcut yakalamadan aldığı isteği kullanır. Maden kartı yalnız canlı deposit düğümüne yerleşir.
- Kargo taşırken hedef değişirse en çok üç yaklaşma denenir. Ardından standart iptal ve iade işlenir. Aynı kartın art arda üç başarısız işleminden sonra yeni bir arazi revizyonu veya başarılı başka bir inşa beklenir. Yeni karar reddedilen konumun bekleme süresini de dikkate alır.
- `AiShotPlanner` mevcut namlu konumu, yükseltme hızı, yerçekimi, mermi yarıçapı ve shield etkileşimleriyle sınırlı yörünge örnekleri üretir. Dost temel riski kontrol edilir. Vektör, mevcut nişan rampasıyla hazırlanır ve gerçek atış cooldown kontrolünden geçer. Mermi hasarı ve arazi kesintisi mevcut projectile sistemine aittir.
- Shield yalnız geçerli destede mevcutsa ve uygun saha bulunursa satın alınır. AI gözlenen tehdit yönüne nişan alır ve mevcut katman aktivasyonunu kullanır. Upgrade gerçek maliyetle ve geçerli kule etkileşiminden yapılır.

## Mod, zorluk ve maç yaşam döngüsü

| Profil | Karar aralığı | Reaksiyon | Açı / güç sapması üst sınırı | Hedef kısa listesi | Yeniden deneme aralığı |
| --- | ---: | ---: | ---: | ---: | ---: |
| Easy ve Campaign_01 | 1,45 sn | 1,15 sn | 7° / %6,5 | 2 | 1,8 sn |
| Normal | 0,90 sn | 0,65 sn | 4,5° / %4,5 | 3 | 1,15 sn |
| Hard | 0,55 sn | 0,38 sn | 2,8° / %2,5 | 4 | 0,75 sn |

Ekonomi, genişleme, savunma ve yükseltme ağırlıkları `AiDifficultyProfile` içinde tutulur. Campaign ayrıca ilk saldırı kararını 12 aktif AI saniyesi geciktirir. Başlangıç değerleri oynanış ve balans kabulüne açıktır.

Campaign'de mevcut Free Combat izni ve Battle vs AI'da mevcut Versus sonrası maç izni kullanılır. Rakip mevcut maç destesini ve yüklenen haritayı kullanır. Pause ve sonuç AI iznini keser. Restart ve Rematch yeni sahnede yeni karar vericiyi ve pilotu oluşturur. Local PvP ve Multiplayer rakip AI koltuğu açmaz. Editör debug aracında mevcut görevi ve bütçeyi izlemek veya pilotu kontrollü olarak devralmak mümkündür.

Otomasyon uzun maç senaryolarında Unity zaman ölçeğini artırdı ve tekrarlanabilir nişan için sabit test tohumu kullandı. Normal çalışma zamanı profilleri rastlantısal sapma kullanır. Shield senaryosu mevcut geliştirme açma seçeneğiyle geçerli bir deste kurdu ve tehdit girdisini HQ sağlığı üzerinden verdi. Satın alma, bina inşası, kalkan katmanları ve upgrade bedeli gerçek gameplay işlemlerinden geldi.

## Sınırlamalar ve M4.14

Satış, otomatik stratejiye eklenmedi. Navigasyon ve placement araması mevcut collider ve düğümlerle sınırlı. Bir yörüngenin mevcut fizik kurallarında mümkün olması veya Hard profilinin daha iyi nişan alması kesin isabet anlamına gelmez. Gelecek denge çalışmasında ilk tehdit zamanı, ileri balon sayısı, top başına harcama, maden geri dönüş süresi, Easy isabet sıklığı ve Shield önceliği gerçek maçlarla ölçülmeli.

Önceden açık olan Campaign Replay zaman aşımı, fiziksel gamepad ve canlı Steam kabulü mevcut QA maddeleridir. REV-001, REV-002, REV-004 ve REV-005 kapsamı korunur.
