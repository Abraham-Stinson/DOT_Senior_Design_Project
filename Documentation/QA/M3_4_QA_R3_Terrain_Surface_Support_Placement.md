# M3.4-QA-R3 — Teknik kapanış

Unity 6000.3.26f1 · Level_01 · 8 Aralık 2026

## Level_01 manuel kabulü

| Kayıt | Kullanıcı sonucu |
|---|---|
| BUG-001 · Territory Balloon yerleşimi | Geçti |
| BUG-002 · Taşınan yapının düğüm yakalama animasyonu | Geçti |
| BUG-003 · Contextual UI | Geçti |
| BUG-004 · Dynamic Gold Deposit | **Geçici kabul** · REV-001 açık |
| BUG-005 · Bina düşüşü ve yeniden oturma | Geçti |
| BUG-006 · Hasarlı araziye bina yerleşimi | **Geçici kabul** · REV-002 açık |
| R1’de eklenen kule etkileşimi giriş animasyonunun kaldırılması | Geçti |

## R1–R3 uygulaması ve kök nedenler

R1 contextual UI’ı üç oynanış durumuna bağladı. R2 hava ve kara yerleşiminin rezervasyonlarını ayırdı, taşınan yapının düğüm yakalama interpolasyonunu onardı ve kuleye doğrudan girişi geri getirdi. R3, yıkımdan sonra terrain maskesinden okunan yüzey adaylarını ve temas doğrulamasını güncelledi. Bu kapanışın değişiklikleri dokümantasyonla sınırlı. [R1 raporu](M3_4_QA_R1_Gameplay_Bug_Fixes.md) · [R2 raporu](M3_4_QA_R2_Gameplay_Bug_Fixes.md)

Manuel QA ekranları 441–446 ve Unity Console kayıtları incelendi. Görüntülerdeki `WorldKillBoundary` olayları Terrain 1'in revizyon 4 ve 6 collider güncellemelerinden sonra geliyor. R2 kodu ve test raporu yerel QA referansı olarak saklandı.

| Hata | Gerçek Level_01 bulgusu | Düzeltme |
|---|---|---|
| BUG-005 · Düşen bina | R2, yan krater kenarı yüzünden merkezdeki tabanı kaçırıp binaları `WorldKillBoundary` ile kaldırıyordu. İlk R3 sürümü gerçek teması buldu, ancak normal yerleşim pozu dar temas üzerinde çözülemediğinde bağlı parça hâlâ dururken `SourceTerrainLost` üretiyordu. | Düşüş boyunca güncel maskenin merkez yüzeyleri taranır. Normal oturma pozu çözülemediğinde aynı bağlı parça üzerindeki taşıyıcı temas ve gövde açıklığı ayrıca doğrulanır. Geçerli temas inişe izin verir. Bağımsız parça ve boşluk terminal kurallarına tabidir. |
| BUG-006 · Yeni araziye kurulum | Aynı kesikten sonra solver merkez yüzeyini ve fizik rayı collider'ı Y = −1,075 üzerinde buldu. Terrain 1, bağlı parça 1, revizyon 2 idi. R2, ayak izi genişliğinde herhangi bir piksel bulunan satırları tek doluluk dizisine indirgiyordu. Yüksek yan duvar dolu kaldığı sürece merkezdeki açık taban için ayrı düğüm adayı oluşmuyordu. | Her grid sütunundaki hava–katı geçişleri bağımsız adaydır. Aday, tüm ayak izi ve bağlı parça üzerinden doğrulanır. Arazi değiştiğinde düğüm yenilemesi sıradaki güncellemeye alınır. Önizleme yakalaması ve inşa onayı önceki revizyondaki pozu kullanmaz. |
| BUG-004 · Dinamik cevher | Yerleşen cevherin geçerli teması vardı. Tam kamp ayak izi ve gövde açıklığı zorunluluğu dar kraterde geçerli maden düğümünü engelliyordu. | Kampın desteği cevherin güncel temasından alınır. Gövde açıklığı için gerekli en küçük yükselme, en çok 0,60 birimlik geçici görsel destekle uygulanır. Aynı poz önizlemede, yakalamada ve inşada kullanılır. Hâkimiyet, sahiplik ve bina çakışması denetlenir. |

BUG-005 ile BUG-006’nın ortak nedeni, yan krater kenarının merkez yüzey adayını örtmesiydi. Collider ve yüzey sorgusu aynı revizyondaki tabanı gördü. BUG-004’te geçerli cevher temasına uygulanan kamp koşulu ayrı bir neden olarak doğrulandı.

Kesik sırası fiziksel maske, yeni bağlı parça etiketleri, görsel maske, collider ve `TerrainChanged` bildirimi olarak doğrulandı. Yerleştirme ve düşüş geometrisi maskeden okunur. Düşen bina için collision layer veya raycast filtresi değişikliği gerekmedi. Düğümün fiziksel pozunda terrain revizyonu tutulur ve eski poz yakalanamaz.

R2, genişletilmiş kraterde cevheri ve daha düzenli zemin kesiklerinde bina düşüşünü sınamıştı. Tek asimetrik gerçek mermi, yan duvarı korurken merkezde yeni bir taban açtığı için her iki yolu da ayrı ayrı açığa çıkardı.

## Uygulama ve teşhis

- `TerrainLandingUtility.cs` güncel maskenin açık yüzeylerini sütun ve bağlı parça bazında okur.
- `BuildingGroundPose.cs` kara yapılarının pozunu ve cevhere bağlı kampın gövde açıklığını çözer.
- `BuildingSupport.cs` gerçek temas, oturma, bağımsız parça ve dünya sınırı sonuçlarını ayırır.
- `BuildingPlacementController.cs` açık yüzeylerden düğüm üretir ve revizyon değişimlerinde yeniden hesaplar. R2 hava/kara rezervasyonu, taşıma animasyonu ve contextual UI davranışı korunur.
- `OfflineMatchIntegrationTests.cs` gerçek Level_01 üzerinden atış, iniş, kurulum ve silinme nedenlerini ölçer. Sahne, prefab veya terrain artwork değişmedi.

**Tools → Gameplay → Enable Gameplay Debug Tools** açıkken `[Ground support QA]` yalnızca destek kaybı, iniş veya terminal sonucu kaydeder. `[Placement QA]` reddedilen açık kurulum komutunda sorgu, aday, terrain, fragment, revizyon ve nedeni yazar. Normal üretim akışında sürekli sorgu kaydı yoktur.

## Doğrulama

| Senaryo | Kanıt |
|---|---|
| A · Hasarsız kurulum | Gerçek mağazadan Cannon, Shield ve Mining Camp kurulumu |
| B · Mermi sonrası bağlı araziye iniş | Cannon, Shield ve genişliği yeniden sağlanan Mining Camp için son poz, terrain, bağlı parça ve silinme kaydı |
| C ve D · Boşluk ve bağımsız parça | Gerçek Level_01 maskesinde kesikler, üretim üzerinden yerleştirilmiş Cannon, terminal neden ve konum |
| E ve F · Kratere yeni kurulum | Tek gerçek mermi, collider/maskeden aynı taban, aynı grid sütununa Cannon ve Shield |
| G, H, I ve J · Cevher, revizyon, gerçek ret | Lv1, Lv2 ve Lv3 ile ayrı tek atış kraterlerinde cevherden inşa ve 5 altın ödemesi. Tekrarlı kesik, hareket, çekişmeli hâkimiyet, dolu kaynak ve bina çakışması kontrolleri. |
| K · Yerel ağ | FishNet ayrı istemci, terrain günlüğü ve fiziksel revizyon sırasını bekleyen snapshot regresyonları |

Tek bileşenli Terrain 1’de revizyon 11’e kadar kesik uygulanan Lv1–Lv3 Mining Camp vakalarında bina kaynak parçada kaldı. Bağımsız parça testi `DifferentTerrainComponent`, boşluk testi `WorldKillBoundary` üretti. Dar kraterde cevherden maden kurma testi düzeltmeden önce 0/3, odaklı tekrarında 3/3 geçti. [Önce](../../.utmp/M34QAR3_MineBefore.xml) · [Sonra](../../.utmp/M34QAR3_MineFinal.xml)

| Paket | Sonuç |
|---|---|
| Tam EditMode | **65/65 geçti.** 0 başarısız, 0 atlanan. [XML](../../.utmp/M34QAR3_Closure_EditMode.xml) |
| Tam PlayMode | **117/117 geçti.** 0 başarısız, 0 atlanan. [XML](../../.utmp/M34QAR3_Closure_PlayMode.xml) |
| Yerel FishNet host/client | **Geçti.** Ayrı istemcide gameplay mesajları, terrain sırası ve görsel maske checksum’ı doğrulandı. |
| Tek-host Steam | **Geçti.** Lobi kurma ve yeniden oluşturma, host istemcisinin kimlik doğrulaması, yerel mesaj ve online sahne başlangıcı doğrulandı. |
| Windows x64 Development | **Başarılı.** `Windows_Gameplay` profili, `StandaloneWindows64`, Development. BuildReport **0 hata, 144 uyarı**. [Windows çalıştırılabilir dosyası](../../Builds/WindowsGameplay_M3_4_QA_R3_Closure/Untitled%20Pirate%20Game.exe) · [Build günlüğü](../../.utmp/M34QAR3_Closure_Build.log) |

Temiz Unity 6000.3.26f1 Editor ve Player derlemelerinde **0 C# hatası** kaydedildi. Her iki günlükteki 141 benzersiz C# uyarısının tamamı mevcut `com.firstgeargames.fishnet` paketinde. BuildReport, uyarı olaylarını toplam **144** olarak saydı. Çıktıda x64 PE başlığı, `steam_api64.dll`, MainMenu ve Level_01 doğrulandı. İlk build denemesi izole yardımcı sınıf adındaki uyuşmazlık nedeniyle başlamadı. Ad eşleştirildikten sonra tekrar denendi ve çıktı üretildi. [Editor günlüğü](../../.utmp/M34QAR3_Closure_EditMode.log)

Protokol 6 ve ağ mesajları korunur. Host mevcut terrain maskesiyle karar verir. İstemci mevcut revizyon sırasını uygular. Gerçek iki bilgisayarlı Steam kabulü bekliyor.

## Açık işler ve kapanış ayrımı

- **R3 teknik kapanışı tamamlandı.** Son koşularda başarısız veya atlanan test yok. R1–R3 kodu, testleri ve belgeleri Git commit’ine hazır. Çalışma ağacındaki izlenmeyen Campaign sahneleri ayrı çalışmaya ait. Commit ve push için kullanıcı onayı bekleniyor.
- **M3.4-B** · REV-002 ve uzak Steam’de `M34B-01/02` poz, eğimli nişan, destek kaybı ve iniş kabulü. [M3.4-B raporu](../Art/M3_4_B_Building_Grounding.md)
- **M3.4-C** · REV-001 ve uzak Steam’de `M34C-01/02` kaynak hareketi, kamp sahipliği, serbest kalma ve Replay kabulü. [M3.4-C raporu](../Art/M3_4_C_Dynamic_Gold_Deposit.md)
- **M3.4 milestone açık.** REV-001 ve REV-002 ilk sürümden önce zorunlu. İki bilgisayarlı Steam kabulü bekliyor. [Zorunlu revizyonlar](M3_4_Required_Revisions.md) · [Uzak Steam adımları](PendingMultiplayerAcceptance.md)
