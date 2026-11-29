# M2.3-E3 · Yetkili bina yıkımı ve yaşam döngüsü

Bu belge önceki WindowsGameplay_M23E3 build’ine aittir. Bu build’de normal açılış bir bina oluşturuyordu; iki bina testi ek komut satırı parametresiyle çalıştırılmıştı. Güncel varsayılan yerleşim, tuş eşlemesi ve bağımsız oyuncu doğrulaması [E3.1 raporundadır](../M2_3_E3_1/Rapor.md).


## Ortak giriş ve nedenler

Campaign, Battle vs AI, Local PvP ve Online PvP aynı BuildingActor.TryDestroy(reason) girişini kullanır. BuildingSupport eski zemin, sütun, bileşen devamlılığı ve iniş sınamalarını çalıştırır. Ret sonucunu enum olarak aktarması dışında iniş koşulları aynıdır.

| Neden | Tetikleyici |
|---|---|
| DifferentTerrain | En yüksek iniş yüzeyi bağımsız bir araziye aittir. |
| DifferentTerrainComponent | Kaynak arazide temas edilen dolu piksel geçerli kaynak bileşeninin dışındadır. |
| DifferentSurfaceLayer | Kaynak bileşeninde izin verilen yüzey sütunuyla eşleşme bulunamaz. |
| SourceTerrainLost | Kaynak bileşeni artık izlenemiyordur veya güvenli iniş sırasında geçerli çapa güncellenemez. |
| WorldKillBoundary | Bina yüzey bulmadan tanımlı alt sınıra ulaşır. |
| DevelopmentTest | Yetkili geliştirme denetimi seçilen binayı doğrudan kaldırır. |

Etkin kayıt anahtarı savaş sahnesi örneği ve pozitif bina ID’sidir. Ağ mesajında ayrıca BattleLaunchContext.MatchId bulunur. Aynı sahnedeki canlı veya terminal bina kimliğinin tekrar kaydı reddedilir. Sonuç BuildingActor.Destruction üzerinde salt okunur bir BuildingDestruction değeri olarak tutulur. Gelecekteki tüketici, actor.Destroyed olayına abone olarak bina kimliğini, nedeni, yetkili son konumu ve rotasyonu, E1 sırasını, kaynak arazi ID’sini ve topoloji revizyonunu alabilir. Offline oturum kimliği yüklü sahne örneğinden gelir; offline çalışma Steam gerektirmez.

## Temizlik, ağ sırası ve kapanış

Yetkili taraf canlı kaydı, bina durumunu, neden değerini ve online ise server rolünü, aktif maçı, E1 hazırlığını ve doğrulanmış konuk sahne üyeliğini denetler. Son pozu ve nedeni bir BuildingSnapshot içinde konuğa Channel.Reliable ile kuyruğa alır. Ardından ortak terminal işlem çalışır. Konuk önce maç, bina, seri ve E1 sırasını kontrol eder. İlgili arazi henüz uygulanmadıysa terminal kaydı bekler. Daha sonra gelen hareket paketleri bekleyen terminal kaydının üzerine yazamaz.

Terminal işlem son pozu sabitler, düşme hızını sıfırlar, TerrainChanged aboneliğini kaldırır, simülasyonu ve çocuk Collider2D bileşenlerini kapatır. Etkin kaydı ve ilgili FishNet dinleyicisini kaldırır, GameObject’i devre dışı bırakır ve yerel abonelere tek bir değişmez bildirim gönderir. Böylece gelecekteki ses veya görsel efekt tüketicisi, efektini bina hiyerarşisinin dışında oluşturabilir. E3 hasar, can, ses veya efekt üretmez.

E2 geliştirme binası sahneye ait normal bir GameObject’tir. FishNet NetworkObject olarak spawn edilmez. Bu nedenle bu binada ağdan kaldırma, yetkili terminal mesajının işlenmesiyle tamamlanır. İnaktif örnek sahne boşaltılana kadar son kaydı tutar. Sunucu mesajı objeyi kapatmadan kuyruğa alır; konukta bir NetworkObject’in erken kaldırılmasına bağımlılık yoktur. Gelecekte ayrıca NetworkObject olarak spawn edilen binalar kendi observer/despawn entegrasyonunu gerektirir. Steam lobi uyumluluk değeri 2’dir; veri biçiminin değişmesi nedeniyle E2 ve E3 aynı lobiye giremez.

Olağan maç kapanışında ve sahne boşaltmada OnDestroy yalnız kayıtları ve abonelikleri temizler. Yıkım sebebi üretmez. Bağlantı koptuğu için son mesajın teslim edilemediği durumda mevcut maç kapatma akışı sahneyi iki uçtan temizler. Yeni maç temiz kimlik ve seri alanıyla başlar.

## Dosyalar

| İşlem | Yol |
|---|---|
| Yeni | Assets/Gameplay/Scripts/Buildings/BuildingDestruction.cs · nedenler ve değişmez olay verisi |
| Yeni | Assets/Gameplay/Scripts/Buildings/DevelopmentBuildingInput.cs · yalnız Editor ve Development girdisi |
| Değişti | Assets/Gameplay/Scripts/Buildings/BuildingActor.cs · kimlikler, yetki, terminal ileti, ortak temizlik ve olay |
| Değişti | Assets/Gameplay/Scripts/Buildings/BuildingSupport.cs · doğrulanmış iniş kararını ortak girişe aktarma, abonelik temizliği |
| Değişti | Assets/Gameplay/Scripts/Buildings/BuildingFallTester.cs · mevcut prefab ile test girdisini ve isteğe bağlı ikinci örneği kurma |
| Değişti | Assets/Networking/Configuration/SteamNetworkSettings.asset ve Assets/Networking/Runtime/SteamNetworkSettings.cs · lobi protokol değeri |
| Değişti | Assets/UI/Tests/PlayMode/BuildingFallTests.cs ve Assets/UI/Tests/PlayMode/NavigationTests.cs · yıkım nedenleri, temizlik ve FishNet mesajının tüm alanları |
| Değişti | Assets/Networking/Tests/EditMode/NetworkFoundationTests.cs · kullanılan Steam ayar dosyasında protokol 2 kabulü ve protokol 1 reddi |
| Belgeler | Documentation/QA/PendingMultiplayerAcceptance.md ve Documentation/M2_3_E3 altındaki rapor ve sonuçlar |

Yeni Unity scriptlerinin meta dosyaları eklendi. E2 bina prefabı, Level_01 yerleşimi ve mevcut paketler kullanıldı.

## Offline manuel kabul

1. EXE klasöründe PowerShell açın. İki bağımsız bina ve korunacak bir log için `& '.\Untitled Pirate Game.exe' -e3-two-buildings -logFile "$PWD\E3-offline.log"` çalıştırın. Parametre verilmezse E2’deki tek bina açılır.
2. Campaign → Level 1 → hazırlık → diyalog üzerinden Level_01’e girin. Orta noktadaki kare ID 1’dir. 0,85 dünya birimi sağındaki kare ID 2’dir. **Sol Shift + F9** ile yalnız sağdakini kaldırın. Tuşu yeniden bırakıp basın. Logda ID 2 için tek [Building E3] ve reason=DevelopmentTest olmalı.
3. **Sol Shift + sol tık** ile ID 1’in ayağının altını kesin. Kratere güvenli inişte E3 bildirimi oluşmamalı. Daha derin ikinci kesimin ardından bina düşerken **sol Shift + F8** ile ID 1’i kaldırın. Kendi son pozuyla tek olay üretmeli. İki tuş da arazi maskesini değiştirmeden çalışır.
4. Maçtan ayrılın. Battle vs AI ve Local PvP ile tekrarlayın. Bir turda hiçbir binayı yok etmeden çıkın. Kapanış sırasında fazladan E3 satırı olmamalı; sonraki maçta bina tekrar başlangıç pozunda görünmeli.
5. Doğal nedenleri kontrol etmek için tek başına Editor Level_01’de E2’nin kontrollü [oyuk, arazi ayrılması ve bağımsız ada işlemlerini](../M2_3_E2/Rapor.md) kullanın. Oyukta DifferentSurfaceLayer, kopmuş bileşende DifferentTerrainComponent, bağımsız adada DifferentTerrain beklenir. Alt sınır için ayağın altından aşağıya geçiş açın; WorldKillBoundary satırını kontrol edin. Hierarchy’de terminal örnek pasif, alt Collider2D’ler ve BuildingSupport kapalı olmalıdır.

## Ertelenen iki bilgisayarlı kabul

1. Aynı E3 klasörünü iki makineye kopyalayın. Farklı arkadaş Steam hesaplarıyla giriş yapın. Her iki süreç için -e3-two-buildings kullanın. Bir önceki komuttaki log adlarını E3-host.log ve E3-guest.log olarak ayırın.
2. MainMenu → Multiplayer üzerinden host lobby kursun, konuk davet veya ID ile katılsın. Her iki oyuncu Ready olsun. Host Start Match yapsın. İki uçta aynı iki binayı ve Terrain E1 Ready satırını kontrol edin.
3. Konuk her iki yıkım kısayolunu denesin. İki bina da kalmalı. Konuk ardından Shift + sol tık ile normal arazi yıkımı istesin. E1 kesim kaydı ve sonraki bina hareketi iki uçta görünmeli.
4. Host ID 2’yi dururken F9 kısayoluyla kaldırsın, tekrar denesin. Her iki uçta ID 1 kalmalı ve ID 2 için yalnız bir E3 kaydı olmalı. İki logda maç, neden, poz, kaynak ID, revizyon ve arazi sırasını karşılaştırın.
5. Her iki oyuncu ID 1’in altını peş peşe kessin. Düşüş sırasında host F8 kısayolunu kullansın. Konukta ilgili E1 kesimi uygulanmadan bina kaldırılmamalı. Birkaç saniye daha gözleyin. Gecikmiş poz binayı geri getirmemeli. Video ve iki logu saklayın.
6. Yeni maçta doğal alt sınır yıkımını deneyin. Sonraki maçta bina hâlâ canlıyken konuğu kapatın. Kalan uç güvenle menüye dönmeli. Rolleri değiştirip host kapanışını ve yeniden maç başlatmayı deneyin. Eski terminal kaydı yeni binaya uygulanmamalı.
7. Sonuçları [kalıcı kabul kaydına](../QA/PendingMultiplayerAcceptance.md) iki log, build kimliği ve gözlemle işleyin. İkinci bilgisayarın bulunmaması nedeniyle bu satırlar açıktır.

## Son doğrulama · 29 Kasım 2026

| Kontrol | Sonuç | Kanıt |
|---|---|---|
| EditMode | 45 geçti, 0 başarısız, 0 atlandı | [EditMode.xml](TestResults/EditMode.xml) |
| PlayMode | 28 geçti, 0 başarısız, 0 atlandı | [PlayMode.xml](TestResults/PlayMode.xml) |
| Windows x64 Development | Başarılı. Windows_Gameplay profili, MainMenu (0) ve Level_01 (1), App ID 480. 0 hata ve 3 uyarı | [Build kaydı](TestResults/Windows.json) · [Oyun klasörü](../../Builds/WindowsGameplay_M23E3/) |

Ek offline Game View testinde gerçek MainMenu → Campaign → diyalog → Level_01 akışı iki bina seçeneğiyle açıldı. Unity Input System üzerinden sol Shift + F9, tekrar F9 ve sol Shift + F8 gönderildi. Önce ID 2, sonra ID 1 kendi son pozunda sadece bir kez kaldırıldı ve menüye dönüldü. Bu tek makinelik ek koşu 28 testlik PlayMode paketinden ayrı kaydedildi. [İki bina giriş testi](TestResults/TwoBuildingInput.xml)

Teslim klasöründeki 319 dosya profil çıktısıyla SHA-256 üzerinden eşleşti. Bağımsız oyuncu penceresi oluştu, Steam API açıldı ve normal pencere kapatmasında temiz kapandı. Süreç çıkış kodu 0.

Gerçek SteamNetworkSettings.asset üzerinde lobi protokolü 2 kabul edildi, 1 reddedildi. Tek Steam hesabıyla açılan gerçek FishNet host bağlantısında güvenilir terminal mesajının maç ve bina kimlikleri, seri, arazi sırası, kaynak arazi ve revizyon, neden, terminal durum, konum ve rotasyon alanları gönderilip karşılaştırıldı. Hostun aynı mesajı tekrar işlemediği ve kapanışta yıkım bildirimi üretmediği kontrol edildi. Bu testte ikinci Steam istemcisi yoktu.

PlayMode testleri zeminde ve düşerken yıkımı, birden fazla istekte tek bildirimi, gerçek Collider2D kapanışını, TerrainChanged dinleyicisinin kaldırılmasını, iki kimliğin bağımsızlığını, eski Falling mesajlarını ve bağımlı arazi sırasına kadar terminal sunumun beklemesini kapsadı. Üç offline mod, önceki E1/E2 testleri ve Steam lobi/sahne geçişleri tam regresyona dahildi.

Release Windows oyuncu scriptleri DEVELOPMENT_BUILD tanımı olmadan ayrıca derlendi. Release gameplay assembly’sinde DevelopmentBuildingInput türü ve ikinci bina seçeneği bulunmadı. Teslim edilen Development assembly’sinde ikisi de doğrulandı. Bu kontrolün kapsamı Release script derlemesidir.

Son Development build’deki üç derleyici uyarısının tümü kurulu FishNet 4.7.4R paketindedir. Tugboat CommonSocket.cs:172 için CS0162 (erişilemeyen kod), ObserverManager.LevelOfDetail.cs:30 ve NetworkObject.LevelOfDetail.cs:43 için CS0414 (atanan özel alan kullanılmıyor) bildirildi. Ağ paketinde değişiklik yapılmadı.

## Bilinen sınırlar

Güvenilir kanal aktif bağlantıda sıralı teslim sağlar; maçtan kopmuş bir oyuncuya son bildirimi teslim etme garantisi vermez. İki bina senaryosu iki süreçte aynı geliştirme parametresini gerektirir. Geç katılım, kalıcı yıkım geçmişi ve üretim NetworkObject prefabları E3 kapsamı dışındadır. E2 offline 12/12 sonucu geliştiricinin manuel kabulüdür.
