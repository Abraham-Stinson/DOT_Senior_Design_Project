# M3.4-C — Dinamik Gold Deposit

Level_01’in üç kaynağı sahnede seri hale getirilmiş **1, 2, 3** kimliklerine sahip. Başlangıç dünya pozu ile ilk terrain ve bileşen kaydediliyor. Replay sahneyi yeniden yükleyerek aynı kimlikleri, başlangıç desteğini ve sahiplenilmemiş kaynakları kuruyor.

## Terrain ve hareket

Gold Deposit, Dynamic Surface Solver’ın çok noktalı yüzeyini ve kesintisiz taban desteğini kullanıyor. Terrain kesildiğinde geçerli eski poz korunuyor veya yakın, geçerli yüzeye yeniden oturma başlıyor. Tam kayıpta kaynak mevcut terminal yüksekliğe kadar kontrollü düşüyor. Kayma yönü yüzey teğetine düşen yerçekimi bileşeninden geliyor. Dar bir dudakta temasın dışına doğru kontrollü çıkış uygulanıyor. Düşüş başka bir terrain nesnesinin geçerli yüzeyinde de sona erebiliyor.

Kayma her adımda geçerli teması kontrol ediyor. Zeminden ayrılınca düşüş devralıyor. Sıkışmış ya da kayma sınırında kalan cevher bir sonraki kesime kadar yerleştirmeye kapalı kalıyor. Çimen görsel örtüşme sağlıyor. Fiziksel destek maskeden geliyor. Top mermisi yalnızca terrain desteği üzerinden cevheri etkiliyor.

| Inspector alanı | Varsayılan değer |
|---|---|
| Taban genişliği ve asgari kesintisiz destek | **0,38** birim ve **%60** |
| Azami oturma eğimi ve temas toleransı | **60°** ve **0,055** birim |
| Görsel gömülme ve oturma | **0,03** birim ve **0,20 sn** Ease Out |
| Yerçekimi ve azami düşüş hızı | **9,81 birim/sn²** ve **7,50 birim/sn** |
| Kayma hızı ve kesintisiz kayma sınırı | **1,70** birim/sn ve **1,80** birim |
| Dünya sınırı | Mevcut gameplay sınırı **Y = −6,50** |

## Mining Camp ve hâkimiyet

Yerleştirme, seçilen kaynak kimliğini son terrain kontrolünde doğruluyor. Hareket sırasında düğüm, yakalama ve parıltı kapanıyor. Yerleşmiş kaynak mevcut konumundaki hâkimiyete göre yeniden değerlendiriliyor. Düğümün **+0,30 Y** ofseti ve nabzı korunuyor. R3, kamp desteğini yerleşmiş cevherin güncel fiziksel temasından alıyor. Gövde açıklığı için gerekirse kamp asgari miktarda yükseliyor ve en çok **0,60** birimlik görsel destekle temasa bağlanıyor. Cevher yerinde kalıyor. Çekişmeli alan, sahiplenme ve yapılar arası çakışma kontrolleri uygulanıyor.

Kamp kurulunca kaynak kampın yerel bağlantısına bağlanıyor. Düşüş ve oturma boyunca gizli kaynak kampı izliyor. Üretim kampın yeniden geçerli destek almasıyla devam ediyor. Satışta veya yıkımda aynı kaynak, kampın son konumundaki bağlantıdan bir kez serbest bırakılıyor.

## Ağ ve doğrulama

**Steam protokolü 6**, bina oluşturma mesajında kaynak kimliğini ve mevcut maç yayını içinde sıralı cevher pozunu taşıyor. Host poz, sahiplik ve kullanılabilirliği belirliyor. Konuk ilgili terrain sırasını bekliyor ve görseli yetkili pozlar arasında yumuşatıyor. İki bilgisayarlı Steam kabulü açık. [QA kabul kaydı](../QA/PendingMultiplayerAcceptance.md)

Unity **6000.3.26f1** derlemesi, **3/3 EditMode** ve ayrı odaklı koşularda **7 farklı PlayMode** vakası geçti. Level_01’de iki takım için yer değiştiren cevherin sahiplenilmesi, kamp ile birlikte düşüşü, satış ve yıkımla serbest kalması, çekişmeli bölgede adayın kapanması, kraterde tekrarlanan kesikler ve Replay doğrulandı. İkinci terrain testinde cevher kayarak yeni parçaya yerleşti. Zeminsiz bırakılan batı kaynağı dünya sınırında kullanımdan kalktı. FishNet loopback testi kaynak kimliği, kamp kimliği, poz ve terrain sırasının aktarımını doğruladı. Replica testi, pozun ilgili terrain sırası gelene kadar tutulduğunu kontrol etti.

M3.4-C’nin ilk krater denemesinde kampın geniş tabanı krater duvarına giriyordu. O aşamadaki test, üst üste kesiklerle yeterli genişliği sağladı. R3 regresyonu üç Cannon seviyesinin her biri için tek kesikten sonra kurulum ve üretimi doğruluyor. [R3 teknik raporu](../QA/M3_4_QA_R3_Terrain_Surface_Support_Placement.md)

## R3 sonrası açık işler

- **REV-001 · Açık.** Geçici olarak kabul edilen kamp yerleşimi ve ekonomi çalışıyor. Dar kraterde tek direğin yerine doğal bir dinamik temel geliştirilecek ve ilk sürüm öncesi görsel kabul alınacak. [Zorunlu revizyonlar](../QA/M3_4_Required_Revisions.md)
- **Uzak Steam QA · Bekliyor.** `M34C-01` düşüş, kayma, düğüm ve parıltının taşınmasını, `M34C-02` sahiplenme, kamp düşüşü, tek seferlik serbest kalma ve Replay sıfırlamasını kapsar. [Bekleyen Steam kabulü](../QA/PendingMultiplayerAcceptance.md)

## Görseller

1920 × 1080 görüntüler gerçek Level_01 Local PvP maçlarından alındı. İkinci terrain denemesi, sahnedeki pasif test adasını PlayMode sırasında etkinleştiriyor.

- [İlk temas](M3_4_C_Gold_Deposit_Gameplay/Initial_Grounding.png) · [Kısmi destek kaybı](M3_4_C_Gold_Deposit_Gameplay/Partial_Support_Loss.png) · [Düşüş](M3_4_C_Gold_Deposit_Gameplay/Gold_Falling.png)
- [Kayma](M3_4_C_Gold_Deposit_Gameplay/Gold_Sliding.png) · [Kraterde oturma](M3_4_C_Gold_Deposit_Gameplay/Crater_Settlement.png) · [Başka terrain’e iniş](M3_4_C_Gold_Deposit_Gameplay/Different_Terrain_Landing.png)
- [Taşınan maden düğümü](M3_4_C_Gold_Deposit_Gameplay/Relocated_Gold_Placement_Node.png) · [Yeni konumda kamp](M3_4_C_Gold_Deposit_Gameplay/MiningCamp_After_Relocation.png) · [Serbest kalan cevher](M3_4_C_Gold_Deposit_Gameplay/Released_Gold_Deposit.png) · [Tam sahne](M3_4_C_Gold_Deposit_Gameplay/Full_Gameplay_1920.png)
