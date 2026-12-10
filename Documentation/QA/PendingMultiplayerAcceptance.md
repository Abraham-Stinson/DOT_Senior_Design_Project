# Bekleyen çok oyunculu kabul testleri

10 Aralık 2026 · Campaign_01 harita altyapısı manuel kabulü geçti. Gerçek iki bilgisayarlı Steam kabulü bekliyor. [Campaign_01 kapanış kaydı](M3_5_C_Campaign_01_Final_Acceptance.md)

29 Kasım 2026 · İki fiziksel bilgisayar ve iki ayrı Steam hesabı henüz kullanılamıyor. Aşağıdaki satırların tümü **bekliyor**. Önceki M0 ve M2.2 Steam/zeplin kabul sonuçları geçerlidir.

Her satırı geçildi olarak işaretlemek için tarih, build kimliği, host ve konuk Player.log dosyaları, gözlem ve kanıt yolunu ekleyin. Bir regresyon görülürse ilgili satıra yeniden üretme adımlarını ve son geçen build’i yazın. İki hesabın rollerini değiştirerek tekrarlayın.

| Kayıt | İki bilgisayarda yapılacak işlem | Beklenen sonuç | Durum |
|---|---|---|---|
| E1-01 | Host sağlam zemini kessin | İki ekranda aynı delik, tek sıra | Bekliyor |
| E1-02 | Konuk sağlam zemine kesim istesin | Host kabulü, aynı sıra ve maske | Bekliyor |
| E1-03 | İki oyuncu peş peşe ve eş zamanlı kessin | Kesimler aynı sırada uygulanır | Bekliyor |
| E1-04 | Küçük ve izole bir piksel parçası bırakın | Aynı kalıntı temizliği ve checksum | Bekliyor |
| E1-05 | İnce bir arazi boynunu koparın | Aynı ayrılma ve collider sınırı | Bekliyor |
| E1-06 | Başlangıcı ve tüm kesim satırlarını karşılaştırın | Aynı maç, arazi, sıra, revizyon ve checksum | Bekliyor |
| E1-07 | Host bir kez tek tıklasın, aynı boşluğa yeniden tıklasın | Host kesimi iki kez uygulamaz, boşluk revizyon üretmez | Bekliyor |
| E1-08 | Yüklemede ve aktif maçta bir ucu kapatın | Diğer uç güvenle menüye döner | Bekliyor |
| E1-09 | Yeni lobby’de ikinci maç başlatın | İlk arazi ve yeni sıra başlangıcı | Bekliyor |
| E1-10 | Uzun kesim dizisi sonrası iki logu inceleyin | Açıklanamayan sıra/özet farkı veya uzak eşitleme hatası görülmez | Bekliyor |
| E2-01 | Her iki hesap ayrı ayrı binanın altına kesim istesin | Her bina için tek sunucu simülasyonu, iki uçta aynı kimlik | Bekliyor |
| E2-02 | Destek kaybı ve krater inişini izleyin | Konukta düzgün dikey düşüş, son Grounded konumu sunucuyla aynı | Bekliyor |
| E2-03 | Sivri zemine iniş ve ikinci düşüş oluşturun | İki uçta aynı iniş ve tekrar Falling → Grounded | Bekliyor |
| E2-04 | İki oyuncu bina düşerken yeni kesimler oluştursun | Bina pozu ilgili E1 sırasından önce sunulmaz, geride kalan poz son durumu bozmaz | Bekliyor |
| E2-05 | Her geçişte konum ve rotasyonu karşılaştırın | Sabit X, Z ve rotasyon, eşleşen son poz | Bekliyor |
| E2-06 | Oyuk çatısını veya aşağıya kadar desteği kaldırın | İki uçta Destroyed, eski durumla geri gelmez | Bekliyor |
| E2-07 | Düşüşte bağlantıyı kapatın, ardından yeni maç kurun | Eski bina kaybolur, yeni maçta başlangıç desteği ve yeni maç kimliği | Bekliyor |

Ayrıntılı adımlar [E1 teknik raporunda](../M2_3_E1/Rapor.md) ve [E2 teknik raporunda](../M2_3_E2/Rapor.md) bulunur.

## M2.3-E3 · Bina yıkım yaşam döngüsü

E2 offline manuel kabulü geliştirici tarafından üç offline modu kapsayacak şekilde **12/12 geçti** olarak bildirildi. E1 ve E2 için yukarıdaki uzak kabul satırları açık kalıyor. Aşağıdaki E3 satırları, iki ayrı Steam hesabı ve iki bağlı fiziksel bilgisayar gerektirir.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| E3-01 | Host destek kaybı veya geliştirme komutuyla binayı yok eder. Aynı ID iki ekrandan kalkar. | Bekliyor |
| E3-02 | İki logdaki neden, son poz, kaynak arazi, revizyon, maç ve E1 sırası aynıdır. | Bekliyor |
| E3-03 | Host aynı tuşa tekrar basar. Her uçta ilgili bina için tek E3 bildirimi vardır. | Bekliyor |
| E3-04 | Konuk Shift+F8/F9 dener. Her iki binanın yetkili durumu korunur. Konuğun geçerli arazi kesimi yine host üzerinden çalışır. | Bekliyor |
| E3-05 | Düşüş sırasında art arda arazi kesilir. Bağımlı yıkım, konuğun ilgili arazi kesiminden sonra sunulur. | Bekliyor |
| E3-06 | Bina düşerken host geliştirme yıkımını tetikler. Pozlar eşleşir ve eski Falling güncellemeleri binayı geri getirmez. | Bekliyor |
| E3-07 | Son bildirim ulaştığında bina iki uçta da görünmez ve etkisizdir. Hayalet bina, etkin collider veya tekrar yıkım yoktur. | Bekliyor |
| E3-08 | E3.1 build’ini her iki bilgisayarda normal başlatın. Önce sol Shift + F9 ile soldaki ID 1’i, sonra sol Shift + F8 ile sağdaki ID 2’yi kaldırın. İki kimliğin sonuçları bağımsızdır. | Bekliyor |
| E3-09 | Canlı bina varken maçtan çıkın ve bağlantı kaybını deneyin. Kapanış yıkım bildirimi üretmez. Yeni maçta bina ve abonelikler yeniden kurulur. | Bekliyor |

Otomatik E3 kapanışı 45 EditMode ve 28 PlayMode testi içerir. FishNet terminal mesajı tek bir gerçek host bağlantısında doğrulandı. E3-01–E3-09 için her iki fiziksel uçtan kayıt bekleniyor. [Adımlar, tuşlar ve beklenen loglar](../M2_3_E3/Rapor.md)

E3.1 için aynı iki bina varsayılan olarak açılır. İki hesaplı kabul satırları bekliyor. [E3.1 doğrulama raporu](../M2_3_E3_1/Rapor.md)


## Görev 06-B · Online gameplay kabulü

3 Aralık 2026 · Steam ağ protokolü 3. Aynı kaynak sürümünü iki bilgisayarda iki ayrı Steam hesabıyla çalıştırın. Eski E1–E3 geliştirme senaryoları için ilgili kabul sürümünü ve açık debug iznini kullanın. Bu tablodaki normal maçlarda debug kapalı kalmalı. İlk maçtan sonra roller değiştirilmeli ve senaryolar tekrarlanmalı.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| 06B-01 | Host özel lobi açıp Steam arkadaşı davet eder. Tek Ready ile Start engellenir. Bir kartı çıkarınca Ready kalkar. İki doğru loadout onaylandığında her uçta aynı harita bir kez yüklenir, iki sahipli zeplin görünür. | Bekliyor |
| 06B-02 | İki uçta WASD, Space, X, sol Shift ve Escape denenir. Her uç yalnızca kendi zeplinini kontrol eder. Konuk HUD’unda Enter/Backspace görünmez. Escape açıkken yalnızca menüyü açan kişinin girdisi durur. | Bekliyor |
| 06B-03 | İki takım kendi gemisine yaklaşır, dock olur, farklı loadout ile satın alır. Yetersiz altın ve boş slot altın düşürmez. Bir Space tek satın alma yapar. Rakip carry ve zeplin davranışını görür, özel mağaza ve node işaretlerini görmez. Cancel mevcut tutarı bir kez iade eder. | Bekliyor |
| 06B-04 | İki takım Balloon, Mining Camp, Cannon ve izinli Shield kurar. Rakip/contested alan, paylaşılan footprint ve dolu kaynak reddedilir. İki uçta 1 HP’den inşa, hasarlı inşanın devamı ve territory büyümesi görünür. İnşaat bitmeden kule ve maden çalışmaz. | Bekliyor |
| 06B-05 | Gemi ve maden gelirini iki hesapta ayrı izleyin. Kısa tutma ve menzil terk etme satışı iptal eder. Geçerli satış tek iade verir ve maden kaynağı ile bölgeyi serbest bırakır. Balloon, gemi, tamamlanmamış bina ve rakip bina satılamaz. Coin animasyonu yalnızca ilgili oyuncunun çantasına gider. | Bekliyor |
| 06B-06 | Her oyuncu Cannon ve Shield ile dock, nişan, upgrade, FIRE/USE ve otomatik undock yapar. Kontrol edilen kuleyi rakip yok edince zeplin açılır. İsabet, hasar ve cooldown iki uçta eşleşir. Nişan ve rakip kule dönüşü normal gecikmede okunabilmelidir. | Bekliyor |
| 06B-07 | Seviye 1/2/3 atışlarını farklı sağlam ve eksik katmanlara gönderin. Her temas, seviye düşüşü ve duraklama iki ekranda ayrı görünür. Aktif kalkan upgrade’inde eski kırık katman geri gelmez, yeni iç katman gelir ve yön/cooldown korunur. | Bekliyor |
| 06B-08 | Her iki oyuncu gerçek topla terrain vurur. Her iki logda E1 sırası, revizyon ve checksum eşleşir. Aynı bağlı parçaya iniş güvenlidir. Ayrık komponent, ayrı arazi veya dünya sınırı E3 neden/son poz ile tek terminal olay üretir. Art arda kesimde eski poz binayı geri getirmez. | Bekliyor |
| 06B-09 | Her iki galibiyet perspektifini iki ayrı maçta gerçek gemi hasarıyla görün. Aynı simülasyon penceresine denk getirilebilirse Draw deneyin. Sonuçtan sonra gelir, hasar, yerleştirme ve ateşleme durur. Campaign ödülü verilmez. Main Menu doğru döner. | Bekliyor |
| 06B-10 | Yükleme ve aktif maç sırasında önce konuğu, sonraki maçta hostu kapatın. Kalan uç Multiplayer ekranında bağlantı mesajı görür. Yeni lobi açıp yeni maçta terrain, HP, altın, occupancy, binalar, mermiler ve sonuç başlangıcını kontrol edin. | Bekliyor |

06-B otomatik doğrulamasında tek-host Steam ve ayrı yerel FishNet istemcisi geçti. İki hesaplı Steam 1v1 kabul satırları açık kalır.

Host ve konuk loglarını aynı maç kimliğiyle saklayın. Her geçilen satıra iki gözlemci, tarih, sürüm ve kanıt ekleyin. Seviye 2 galibiyetiyle kilidi açılmış mevcut bir profil veya izole QA profili kullanın. Kalıcı Campaign kaydına test ilerlemesi yazmayın. [Görev 06-B teknik raporu](M2_Task06B_MultiplayerIntegration_Report.md)

## Görev 07 · Bütünleşik doğrulama

3 Aralık 2026 · EditMode 59/59 ve PlayMode 55/55 geçti. Tek-host gerçek Steam/FishySteamworks ve ayrı yerel FishNet istemcisi doğrulandı. Windows x64 Development çıktısı `Builds/WindowsGameplay_M2_Final/` altında hazır. Üretim akışındaki iki makineli Steam 1v1 çalıştırılmadı ve E1–E3/06B kabul satırları bekliyor.

Host/guest ayrı adımlarını, log gereksinimlerini, build kimliğini ve Shield Tower için izole QA koşulunu kullanın. [Görev 07 final raporu](M2_Task07_IntegratedAcceptance_Report.md)

## M3.3.1–M3.3.2 · Classic Pirate ve Air Tender

5 Aralık 2026 · İki fiziksel bilgisayarlı Steam denemesi **bekliyor**. Her iki bilgisayarda aynı protokol 4 sürümünü kullanın. Önceki protokol 3 istemcileri bu oynanış oturumuna katılamaz.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M33-01 | Yeni maçta host ve konuk kendi gemisinin kıçında kilitli başlar. İki uçta filika soketleri ve kapalı mandallar aynı görünür. Yerel mağaza kendiliğinden açılmaz. | Bekliyor |
| M33-02 | Her iki oyuncu ayrı ayrı kalkar, sağa/sola döner, dikey uçar, yeniden yanaşır ve satın almadan ayrılır. Konuk ve host aynı yön, kanca ve mandal durumlarını görür. Mağaza yalnızca ilgili oyuncuda açılır. | Bekliyor |
| M33-03 | Dört yük satın alınır ve düğüme bırakılır. Rakip ekranda taşıma görünür, özel düğümler görünmez. Geminin yıkımı ve yeni maçtan sonra eski yanaşma durumu kalmaz. | Bekliyor |

## M3.4 · Terrain görseli ve destek

7 Aralık 2026 · İki bilgisayarlı Steam kabulü **bekliyor**. Her iki uçta aynı M3.4 kaynak sürümü kullanılmalı. Level_01’in yuvarlatılmış maskesi yeni başlangıç checksum’ı taşır.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34-01 | Host ve konuk ayrı ayrı tek krater, üst üste kesikler ve terrain ayrılması oluştursun. İki ekranda aynı boşluk, kalan parçalarda aynı hasar bandı ve yeni kesitte çimen bulunmaması doğrulansın. | Bekliyor |
| M34-02 | Eğimde bina kurun, desteğini kesin ve bağlantılı zemine tekrar düşürün. İki uçta görsel taban düşerken kaybolmalı. Ayrık parça üzerine inişte mevcut yıkım kuralı görünmeli. Yeni maçta kesit izi ve eski parçalar kalmamalı. | Bekliyor |

## M3.4-B · Bina oturma pozu

İki bilgisayarlı Steam kabulü **bekliyor**. Güncel M3.4-QA-R3 kabulü için iki uçta aynı **protokol 6** Development Build’i kullanın.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34B-01 | Host ve konuk düz ve eğimli yüzeye yapı kurar. Önizleme ile son konum ve açı eşleşir. Rakipte bina, ilgili terrain kesimi uygulandıktan sonra aynı pozda görünür. Eğimli Cannon ve Shield ile namlu, mermi ve yay hizası kontrol edilir. | Bekliyor |
| M34B-02 | Eğimli binaya kısmi ve tam destek kaybı yaşatın. Kontrol edilen düşüşü, bağlı terrain’e oturmayı ve oturma ortasında yeni kesikten sonraki yeni pozu iki uçta karşılaştırın. Ayrık parçaya düşüşte tek yıkım, yeni maçta temiz poz ve terrain durumu görülür. | Bekliyor |

## M3.4-C · Dinamik Gold Deposit

İki bilgisayarlı Steam kabulü **bekliyor**. Her iki bilgisayarda aynı **protokol 6** sürümünü kullanın.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34C-01 | Host ve konuk ayrı ayrı cevher desteğini kessin. Düşüş ve kayma sırasında eski düğüm ile parıltı kaybolur. İki uçta yeni poz aynı terrain sırasından sonra görünür ve hâkimiyete göre yerleştirme açılır. | Bekliyor |
| M34C-02 | Yer değiştiren cevheri sahiplenin, kampı düşürün ve ardından satın veya yıkın. Kaynak kampın son bağlantısından bir kez açılır. Yeni maçta üç başlangıç kimliği, pozları ve kullanılabilirlik sıfırlanır. | Bekliyor |

## M3.4-D · Artwork terrain

İki bilgisayarlı Steam kabulü **protokol 6** ile bekliyor. İki uçta aynı Level_01 artwork tanımı ve Collision Mask kullanılmalı.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34D-01 | Host ve konuk sırayla aynı terrain’e iki örtüşen kesik uygulasın. Her iki uçta collider, gövde ve kesik içindeki bitki pikselleri aynı konumda güncellenir. E1 sıra ve checksum eşleşir. | Bekliyor |
| M34D-02 | Kesikle destek kaybı oluşturun. İki uç aynı bina ve cevher sonucunu görür. Yeni maç başlangıcında orijinal fiziksel ve görsel maskeler geri gelir. | Bekliyor |

## M3.4-QA-R1 · Dört gameplay düzeltmesi

İki fiziksel bilgisayarda iki ayrı Steam hesabı ve aynı protokol 6 build’i ile çalıştırın. Host ve Guest rollerini değiştirip tekrar edin. Sorun halinde her iki uçtan Player.log, takım, MatchId, kaynak kimliği ve terrain olay sırasını kaydedin.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34QA1-01 | İki tarafta da balonun yakınındaki boş kara düğümünden kule kurun. Gerçek fiziksel çakışma ve dolu kara düğümü iki uçta da engellenir. | Bekliyor |
| M34QA1-02 | Cannon ve Shield’a bir miktar uzaktan yaklaşın ve yanaşın. İki uçta filika yumuşak hareket eder. Kule yalnızca yanaşma tamamlandığında kullanılır. Ayrılma çalışır. | Bekliyor |
| M34QA1-03 | Yapı taşırken, düğüm yakaladığınızda ve kuleyle etkileşirken yerel komutları karşılaştırın. Komutlar sırasıyla yükün üstünde, filikanın üstünde ve kulenin altında kalır. | Bekliyor |
| M34QA1-04 | Cevheri iki ardışık kesikle taşıyın. Host ve Guest’te eski düğüm kalkar, kaynak hareket ederken ve contested alandayken inşa engellenir. Kaynak geçerli alana oturduğunda aynı kaynak kimliğinden tek kamp kurulur. Replay başlangıç durumunu geri yükler. | Bekliyor |

## M3.4-QA-R2 · Gerçek Level_01 kabulü

İki bilgisayarda aynı protokol 6 Development Build’i ve iki ayrı Steam hesabı kullanın. R2, M34QA1-02’de tarif edilen kuleye yumuşak yanaşmanın yerini alır. Güncel maden kabulü için `M34QA3-04` adımını kullanın. Testi diğer rol ve takımla tekrarlayın.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34QA2-01 | Host ve Guest uygun kara düğümünün üstüne balon, altındaki düğüme kara binası kurar. Kara–kara ve balon–balon rezervasyonları aynı kategoride kurulum engelini korur. | Bekliyor |
| M34QA2-02 | Her operatör kendi taşıdığı yapının düğüm yakalarken büyümesini ve düğümü bırakırken küçülmesini gözler. Kurulu kuleye giriş doğrudan gerçekleşir. Gemi geçişi ve contextual UI ankrajları korunur. | Bekliyor |
| M34QA2-04 | Cevher, Mining Camp ve terrain sırası için güncel R3 senaryosunu uygulayın. | Bekliyor · `M34QA3-04` |

## M3.4-QA-R3 · Arazi yıkımı sonrası destek

İki fiziksel bilgisayarda aynı protokol 6 Development Build’i (`Builds/WindowsGameplay_M3_4_QA_R3_Closure/`) ve ayrı Steam hesaplarıyla doğrulayın. Roller değiştirildiğinde aynı sonucu bekleyin. Her iki uçtan build kimliği, Player.log, maç kimliği, terrain olay sırası, revizyon ve ilgili bina veya kaynak kimliğini kaydedin. Yerel FishNet ve tek-host Steam sonuçları [R3 teknik raporunda](M3_4_QA_R3_Terrain_Surface_Support_Placement.md) tutulur.

| Kayıt | Kabul işlemi ve beklenen sonuç | Durum |
|---|---|---|
| M34QA3-05 | Lv1, Lv2 ve Lv3 atışlarıyla bina desteğini kesin. Aynı bağlı parçada geçerli temasta iki uç aynı iniş pozunu görmeli. Boşlukta dünya sınırı, bağımsız parçada temas kaynaklı yıkım görülmeli. | Bekliyor |
| M34QA3-06 | Yeterli genişlikteki yeni krater tabanına ayrı ayrı Cannon ve Shield kurun. İki uçta eski düğüm kalkmalı ve bina aynı terrain sırası uygulandıktan sonra aynı pozda görünmeli. Dar krater davranışı [REV-002](M3_4_Required_Revisions.md) kapsamında açık. | Bekliyor |
| M34QA3-04 | Ayrı Lv1, Lv2 ve Lv3 atışlarında cevheri düşürün. Tek kesik sonrası geçerli desteğe oturan cevherden kamp kurun. Kaynak kimliği, bağlı parça, kamp pozu ve üretim eşleşmeli. Hareketli, çekişmeli, sahiplenilmiş veya çakışan konumda inşa engellenmeli. Direğin görünümü [REV-001](M3_4_Required_Revisions.md) kapsamında açık. | Bekliyor |
