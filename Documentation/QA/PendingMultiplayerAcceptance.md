# Bekleyen çok oyunculu kabul testleri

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
