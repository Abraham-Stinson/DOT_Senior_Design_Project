# Final QA-01 — Menü, UI ve Campaign ilerlemesi

Unity 6000.3.26f1 · `88509c2`

Menü, klavye navigasyonu, Settings, kayıt, Campaign anlatısı ve ilerlemesi incelendi. Sonuç senaryolarında kontrollü HQ hasarı veya izole ilerleme kaydı kullanıldı. Ayrı Unity ürün adı ve test kayıtları kullanılarak gerçek kullanıcı kayıtları korundu.

## Bu koşudaki doğrulamalar

| Koşu | Toplam | PASS | FAIL |
| --- | ---: | ---: | ---: |
| Unity EditMode | 16 | 13 | 3 |
| Unity PlayMode | 17 | 13 | 4 |
| Kaynak doğrulaması | 3 | 2 | 1 |
| Unity Game View akışları | 4 | 3 | 1 |
| **Toplam** | **40** | **31** | **9** |

Kaynak doğrulamasında 32 repliğin konuşmacısı ve sırası onaylı metinle birebir eşleşti. Campaign_04–10 için gameplay sahnesi tanımlı olmadığı doğrulandı. Credits rol metni QA01-01 olarak kaydedildi. Game View koşuları ilk açılış, yeni Unity sürecinde geri yükleme/Replay, menü dolaşımı ve kontrollü Campaign_02/03 anlatı akışıdır. Teyit amaçlı tekrarlar ayrı test olarak sayılmadı. Ön koşulardaki izole proje kopyasına özgü font GUID sapmaları sayımlara dahil edilmedi. **BLOCKED** senaryo yok.

| Test grubu | Durum | Bu koşudaki kanıt |
| --- | --- | --- |
| Main Menu, Skirmish ve klavye navigasyonu | PASS | Menü rotaları, odak dönüşü, devre dışı Multiplayer/Coming Soon, Steam erişilemiyorken Campaign ve Skirmish, çift onay koruması. QA01-T03 eski test beklentisi. |
| Settings | PASS | EditMode 8/8. Display/Graphics/Audio, temiz Apply durumu, Apply/Reset, Display onayı ve geri alma, kayıt okuma ve geçersiz değerler, Campaign/Skirmish geçişlerinde ayarların korunması. Editor oturumu ayarları tasarım gereği Player dosyasına yazmaz. |
| Credits | FAIL | İsimler ve klavye erişimi incelendi. Yusuf Anık rolü onaylı metinden farklı. |
| Quit | PASS | Varsayılan Cancel odağı, arka plan menü kilidi, Cancel/ESC ile dönüş ve QUIT ile Play Mode kapanışı doğrulandı. Gerçek Windows süreç çıkışı açık. |
| Campaign_01 ilerlemesi ve sonuçlar | PASS | Başlangıç erişimi, starter deste, iki yıldızlı sonuç, tek yıldızlı tekrarın en iyi sonucu düşürmemesi, ilerleme göstergesi, sonuç odağı, Replay ve Main Menu dönüşü. Üç yıldız saklama ve geri alma EditMode’da doğrulandı. |
| Campaign_02 ve Campaign_03 ilerlemesi | PASS | Eski bölüm kaydıyla Stormbreaker erişimi, Shield Tower deste kontrolü, ilk kazanım ve tekrar zaferde ödülün tekrarlanmaması, Campaign_03 yenilgisinde kayıt/ödül olmaması, zafer kaydı ve ödülsüz final. Campaign_04–10 sahne erişimi kapalı. |
| Rollback Editor | PASS | 3/3. Son bölüm sırasıyla geri alındı. Önceki yıldızlar ve geçerli Shield Tower hakkı korundu, ilgili ödül gerektiğinde geri alındı. Bozuk onay/yedek durumu kaydı değiştirmedi. |
| Narrative V1.0 | FAIL | 32 satırın kaynak karşılaştırması, kontrollü Campaign_02/03 giriş ve zafer/yenilgi sırası, AI ve aktif süre kapısı, iki çözünürlükte diyalog metinleri doğrulandı. Stormbreaker finalinin ilk onay girdisi için QA01-02 açık. Campaign_01 tutorial/skip için odaklı PlayMode sonuçları ve önceki Game View koşusu birlikte değerlendirildi. |
| Opening Cinematic V2.1 ve kayıt | PASS | Yeni profilde otomatik açılış ve beş onaylı anlatım, normal tamamlama, sonraki doğrudan giriş, iki ayrı Unity sürecinde izlenme ve tek yıldızlı ilerleme kaydı, Tab ile tek Replay düğmesi, erken ESC bırakma, basılı tutarak atlama ve harita/bölüm durumunun korunması. |
| Odaklı görsel UI | PASS | Main Menu, Credits, Quit ve Skirmish harita menüsü iki çözünürlükte örneklendi. Settings Display 720p’de, açılış anlatımı 1080p’de ve Campaign_02/03 diyalogları iki çözünürlükte kontrol edildi. Main Menu başlığında TextMeshPro taşma uyarısı verdi. 1080p Game View görüntüsünde başlık bütün ve okunur olduğu için görsel kırpılma bulgusu açılmadı. |
| Güncel Windows Player yeniden başlatma, çözünürlük ve çıkış | NOT RUN | Final Windows build QA’sına bırakıldı. |
| Tam görsel matris, ekonomi ve giriş kombinasyonları | NOT RUN | Her ekranın her durumu iki çözünürlükte tekrar taranmadı. Pause Settings, diyalog sırasında ekonomi sayaçlarının ayrı ölçümü, tüm Retry kombinasyonları ve Skirmish maç sonrasında anlatı yokluğu bu koşuda ayrıca yürütülmedi. |

## Bulgular

| Kimlik | Öncelik | Tekrar üretme | Beklenen | Gözlemlenen |
| --- | --- | --- | --- | --- |
| QA01-01 | P3 | Main Menu → Credits. Yusuf Anık satırını oku. | `Game Designer · Developer` | Prefabda `Game Designer · Game Developer` yazıyor. |
| QA01-02 | P3 | Campaign_03’te kazan. Son replikten sonra `TO BE CONTINUED` yeni görünür görünmez Enter’a bas. | Final yazısı görünür olduğunda yeni onay girdisi Victory’yi açar. | Zamanlamaya bağlı olarak ilk Enter yok sayıldı. Odaklı tekrarda ikinci Enter Victory’yi açtı ve Campaign menüsüne dönüş çalıştı. Zafer kaydı final ekranından önce doğrulandı. |
| QA01-T01 | P3, test | `Windows_Gameplay` profili etkinken `AllPagesExistAndTitleSceneIsFirst` testini çalıştır. | Test etkin profilin sahne listesini esas alır. | MainMenu kontrolü geçti. Test, global listede bulunan NetworkTest’i profilin kendi sınırlı listesinde de arıyor. |
| QA01-T02 | P3, test | `CampaignRequiresWinningTheRewardLevelAndResetsBetweenPreviews` testinde 1 ve 2’yi tamamla, sonra 3’ün zaferini kaydet. | Güncel kurallarda Campaign_03 zaferi kaydedilir. | Eski test Campaign_03 zaferinin reddini bekliyor. |
| QA01-T03 | P3, test | `MainMenuUsesExplicitKeyboardGraphAndIndependentVisualScale` testinde Skirmish sonrasındaki odağı kontrol et. | İlk sürümde pasif Multiplayer atlanır, Credits odaklanır. | Klavye Credits’e geçti. Eski test Multiplayer odağını bekliyor. |
| QA01-T04 | P3, test | `CampaignCinematicKeepsMatchIdleThroughDialogue` testinde filo girişi bitene kadar bekle. | Test, güncel Versus görünümünde skip göstergesini kontrol eder. | Eski `TopBar/SkipHint` yolu null döndü. Ön koşudaki tam konum eşitliği de `-480.000092` ile `-480` arasındaki fark nedeniyle kesilmişti. |
| QA01-T05 | P3, test | `CampaignDialogueSkipClosesOnceAndResetsOnReentry` senaryosunu sol ve sağ Shift ile çalıştır. | Diyalog kapanır ve Objectives aşamasına geçilir. | Test `Closing` durumuna ulaştı. Sonraki kontrolde eski prefab yolundan alınan bileşen null olduğu için iki varyant da durdu. |
| QA01-T06 | P3, test | `MainMenuUsesImportedKitAndAuthenticFontFacesWithTurkishGlyphs` testini çalıştır. | Başlık fontu ve Türkçe glifler geçerli, test güncel oyun adını bekler. | Grenze referansı ve glif kontrolleri geçti. Test `UNTITLED PIRATE GAME` bekliyor, güncel başlık `BOOM & BALLOON`. |

P0 veya P1 bulgusu gözlenmedi. Unity Search indeksleme ve kapanıştaki `JobTempAlloc` uyarıları izole Editör’de tekrar görüldü. Menü veya kayıt işlevinde bunlarla ilişkili bir hata gözlenmedi. Bulgular QA-03 için açık bırakıldı. Kod ve assetler değiştirilmedi.

## Önceki doğrulamalar ve açık kontroller

- M4.10-C’de EditMode 8/8 ve PlayMode 7/7 geçti. Dört ayrı Windows Development Player sürecinde Settings açılış geri yüklemesi ve Reset doğrulandı. Bu sonuç önceki derlemeye ait. [Settings kapanışı](M4_10_D_Settings_Final_Acceptance.md)
- 27 Aralık menü kabulünde PlayMode 3/3 geçti, Credits ve Quit 1920×1080 ile 1280×720’de kontrol edildi. [Yol haritası](../Development_Roadmap.md#2331-aralık-onaylı-geliştirme-planı)
- V2.1 ve su hattı için önceki Game View kanıtları referans olarak korundu. [Açılış V2.1](../Art/Campaign_Opening_V2_1)
- Güncel Windows Player’da ekran modu ve çözünürlük değişiklikleri, Settings ve ilk sinematik izlenme kaydının süreç yeniden açıldığında geri yüklenmesi ve `QUIT` ile gerçek uygulama çıkışı Final Windows QA’da **NOT RUN**. Bu aşamada yeni Player build’i alınmadı.
- Canlı Steam, fiziksel giriş cihazı kabulü, gameplay fiziği, ekonomi, yapay zekâ ve performans bu koşunun kapsamı dışında.
