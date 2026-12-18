# M4.7-C/D — First Voyage tutorial entegrasyonu

Normal Campaign_01 akışı Versus → Dialogue → Objective → tutorial → serbest savaş → mevcut maç sonucu şeklinde ilerler. Objective kapanıp kontrol açıldığında ilk deneme T01’de başlar. `MainMenu.unity`, M4.7-B tutorial ve tekrar seçimi prefablarını, ayrıca `CampaignTutorialPresentation.json` içeriğini bağlar. `CampaignTutorialRun` gerçek oynanış durumunu değerlendirir. `CampaignTutorialSession` açık adımı, İngilizce metni, keycap’leri ve hedefleri mevcut prefablarla sunar. M4.7-B görsel tasarımı ve bina maliyetleri kullanılır. [Görsel tasarım](M4_7_B_Tutorial_UI_Design.md) · [Teknik tasarım](../Design/M4_7_A_Campaign_Tutorial_Design.md)

## Başarı kanıtları

| Aşama | Gerçek tamamlanma koşulu |
| --- | --- |
| T01 | Yerel pilotun motoruna uygulanan ve sabit adımda gerçekleşen komut kaynaklı mesafe toplamı 1,5 dünya birimine ulaşır. Başlangıç konumu ve HQ docking hareketi ölçülmez. |
| T02 | T01’den sonra yerel pilot kendi HQ’suna bağlanmış, hareket geçişini bitirmiş ve dükkânı açmış olmalı. |
| T03 | Territory Balloon’un gerçek satın almasıyla doğru kart taşınır. Daha önce tamamlanan geçerli genişleme yeniden satın alma gerektirmez. |
| T04.1 | Geçerli konuma kurulan oyuncu balonu tamamlanır ve kapsama yeni alan ekler. |
| T04.2 | Cevher hâlâ erişilemezse sonraki Territory Balloon gerçek satın alma ve taşıma yoluyla alınır. |
| T04.3 | Altın yatağı oyuncunun tartışmasız territory alanında, güncel terrain üzerinde, boş ve gerçek Mining Camp yerleşimine uygun olmalı. Alternatif geçerli genişleme aynı koşulu sağlayabilir. |
| T05–T06 | Mining Camp satın alınır ve gerçek cevher bağlantısıyla inşası tamamlanır. Önceden taşınan doğru kart veya aynı cevheri gerçekten sahiplenen yapı kabul edilir. |
| T07 | Oyuncunun geçerli kampı üzerinden gerçek maden ödemesi gerçekleşir. HQ pasif geliri bu adımı ilerletmez. |
| T08–T09 | Cannon Tower satın alınır ve geçerli destekli alanda tamamlanır. Yerel oyuncunun önceden tamamlanmış uygun topu kullanılabilir. |
| T10–T11 | Yerel pilot uygun topa bağlanır. İlgili topun gerçek açısı oyuncu nişan girdisiyle başlangıç açısına göre en az 8° değişir. |
| T12 | Yerel pilotun kullandığı topta `TryFire` gerçek mermiyi oluşturup başarıyla döner. Dokunulan tuş, cooldown’daki reddedilen istek ve HQ isabeti aşama ölçüsü değildir. |
| T13–T14 | `You're ready, Captain!` bildirimi aktif simülasyonda 1,5 sn görünür. Ardından mevcut sahnede serbest savaş açılır, eğitim kaydı yazılır ve HUD kapanır. |

Yerel pilotun `ControlledDistance`, `CannonAngleChanged` ve `CannonShot` olayları bağlanır. Satın alma ve iptal, mevcut taşıma durumundan doğrulanır. Yerleştirme, inşa, satış, yıkım ve destek değişimi mevcut etkin yapı kayıtlarından yeniden değerlendirilir. Maden ödemesi, kampın başarılı `GoldEconomy.PayMine` sonucundan okunur. Maç bittiğinde ve sahneden çıkarken atanmış pilot ve maç abonelikleri kaldırılır. Durum değerlendirmesi oyuncu takımıyla ve etkin savaş sahnesiyle sınırlıdır.

## Hedefler ve toparlanma

İlk balon için `(−7, −2)`, ikinci balon için `(−5, −1)` tercih edilir. Batıdaki `DepositId=1`, sahne kökü `(−3,60417, −2,515625)`, güncel `GoldDeposit.Position` ve mevcut yerleşim doğrulamasıyla ele alınır. Top için `X≈−6` kara sütunu tercih edilir. Dünya oku yalnızca gerçek görünür geçerli marker, cevher, yerel HQ veya top üzerinde gösterilir. Kart vurgusu dükkân açıkken ilgili koltuk ve gerçek kart Transform’una bağlanır. Kapsama yetmiyorsa mevcut marker’lar içinden cevhere doğrudan erişim sağlayan, bu mümkün değilse yaklaşan aday tercih edilir. Başarı dünya koordinatına veya balon sayısına bağlı değildir.

Yanlış kart veya iptal aşamayı tamamlamaz. Yanlış balon konumu cevheri açmadıysa sonraki genişleme gösterilir. İnşa, maden, top veya kapsama kaybedilirse gerekli önceki koşul yeniden değerlendirilir. Artık geçerli olmayan marker, kart veya dünya vurgusu kaldırılır. Önceden elde edilen başarılı ödeme ve atış kanıtı yalnızca ilgili oyuncu yapısıyla birlikte değerlendirilir. Hiç cevher kalmadığında mevcut Pause → Restart ekranı kullanılır. Terrain, footprint, clearance, occupancy, fiyatlar ve gelir kuralları korunur. İki balon, Mining Camp ve Cannon Tower toplam 100 G. Tutorial süresince biriken altının serbest savaş ve Speed dengesi üzerindeki etkisi M4.14’da ele alınacak.

## Oturum, zaman ve sonuç

- `CampaignPreviewProgress` tutorial tamamlanmasını bölüm zaferi ve yıldızlardan ayrı tutar. İlk Objective yalnızca mevcut Continue görünümünü kullanır. Tamamlanmış eğitim sonrasında Skip Tutorial seçili açılır. W/S, A/D veya yön tuşları odağı değiştirir. Yeni Space/Enter basışı onaylar. Play Tutorial T01’den başlar. Skip Tutorial doğrudan serbest savaşa geçer. Shift yalnızca mevcut diyalog işlevini kullanır.
- Pause ve Resume mevcut simülasyon ve girdi kapısını kullanır. Adım ve T13 süresi bekler, hedef ve panel gizlenir. Restart ve Replay eski denemeyi temizler. World Map ve Main Menu dönüşleri bitmiş eğitim kaydını, gerçek zaferleri ve yıldızları oturumda saklar. Kalıcı kayıt M4.15 kapsamındadır.
- `BattleMatch.ActiveGameplaySeconds` genel süreyi korur. Speed, aynı sabit-adım sayacında serbest savaş açıldığında alınan başlangıç referansından ölçülür. Skip Tutorial referansı ilk oynanış anında alır. `LiveChallengeTracker`, evaluator, kesin `CampaignMatchMetrics` ve `BattleResultOverlay` aynı Speed değerini kullanır. Pause sabit adımları durdurur. 300,00 sn dahil, 300,01 sn hariç. Survival eşiği %50.
- Ölçüm başlamadan gelen gerçek maç sonucunda `SpeedSeconds` null kalır. Battle Result Speed satırı **Not started** gösterir ve Speed yıldızı verilmez. Victory ve Survival mevcut yetkili değerlendirmede kalır. T13 tamamlanmadan biten savaş tutorial kaydı yazmaz. Maç sonucu tutorial görünümünü temizler.
- `BattleMatch.EnemyAiAllowed` yalnızca serbest savaş başladıysa, simülasyon duraklatılmamışsa ve maç bitmediyse açılır. Bu izin M4.13 tüketicisi için hazır. Gerçek Enemy AI davranışı henüz açık geliştirme maddesidir.

## Dosyalar ve sınırlar

Yeni `CampaignTutorialRun.cs` ve `CampaignTutorialSession.cs`, mevcut HUD ve hedef prefablarıyla çalışır. Giriş bağlantıları `ScreenRouter.cs`, `MainMenu.unity`, `BattleLaunchService.cs` ve `BattleSessionBootstrap.cs` dosyalarındadır. Başarı kaynakları `ZeppelinMotor.cs`, `ZeppelinTowerController.cs`, `BuildingPlacementController.cs`, `TerritorySystem.cs`, `GoldEconomy.cs` ve `MiningCamp.cs` üzerindedir. Saat, ilerleme ve sonuç `BattleMatch.cs`, `CampaignChallenges.cs`, `CampaignPreviewProgress.cs`, `LiveChallengeTracker.cs` ile `BattleResultOverlay.cs` dosyalarında bağlandı. Geliştirici önizlemesi gerçek tutorial yürütücüsüne ve ödül yoluna yazmaz. Runtime tutorial açıkken ikinci bir görsel önizleme açılmaz.

Territory Balloon prefabı mevcut `allowInteraction: 0` ayarıyla oyuncu satışını desteklemiyor. Balon kaybı imha yolundan, satılabilen Mining Camp kaybı mevcut Hold to Sell yolundan ele alınır. REV-001, REV-002, kart tasarımı, arazi davranışı ve denge açık kapsam olarak kalır. Canlı iki bilgisayarlı Steam testi yapılmadı.

## Odaklı doğrulama

- **EditMode 9/9.** 300,00 ve 300,01 sn sınırları, tutorial dahil genel süreyle ayrı Speed ölçümü, başlamamış Speed’e yıldız verilmemesi ve oturumluk yıldız birleşimi doğrulandı.
- **PlayMode 3/3.** İki odaklı tutorial senaryosu ve mevcut Cinematic/Dialogue/Objective regresyonu geçti. Normal First Voyage girişinden iki balonlu rota, gerçek maden ödemesi, gerçek nişan ve mermi üretimi, T13 ve kesintisiz serbest savaş doğrulandı. Test düğüm yakınlarına kontrollü konumlandırma kullandı. T01 gerçek klavye hareketiyle ilerledi. Satın alma, kurma, docking ve atış mevcut oyun işlemlerinden geçti. İlk zaferin Speed satırı kesin sonuca karşılaştırıldı.
- Yanlış kart ve iptal, erişim açmayan ikinci balon, gerçek balon imhası, gerçek maden satışı, Pause/Resume, erken Victory ve Defeat, dünya haritası ve Main Menu dönüşü kontrol edildi. Replay’de Skip Tutorial, Restart sonrasında Play Tutorial doğrulandı. Competitive_01’de Campaign tutorial görünmedi. Bu koşularda beklenmeyen çalışma zamanı hatası **0**. Çevrimdışı Steam başlatma uyarısı görüldü.
- Testler `CampaignMatchRewardTests.cs` ve `OfflineMatchIntegrationTests.TutorialRuntime.cs` içinde kayıtlıdır. Mevcut Battle Result ve Campaign açılış kontrollerinin beklentileri yeni Speed davranışına göre güncellendi. Tam regresyon testi ve Windows build alınmadı.

[Hareket](../Art/M4_7_CD_Tutorial_Runtime/01_Runtime_Movement.png) · [Territory genişlemesi](../Art/M4_7_CD_Tutorial_Runtime/02_Runtime_Territory_Expansion.png) · [Mining Camp](../Art/M4_7_CD_Tutorial_Runtime/03_Runtime_Mining_Camp.png) · [Cannon ateşleme](../Art/M4_7_CD_Tutorial_Runtime/04_Runtime_Cannon_Firing.png) · [Tamamlanma](../Art/M4_7_CD_Tutorial_Runtime/05_Runtime_Tutorial_Complete.png) · [Tekrar seçimi](../Art/M4_7_CD_Tutorial_Runtime/06_Runtime_Tutorial_Replay_Choice.png)

## Manuel kabul

1. First Voyage’u normal Campaign yolundan açın. İlk Objective’de devam edin. T01, Objective bittikten sonra görünmeli. W/A/S/D ile gerçek hareket edin ve kendi HQ’nuza Space ile bağlanın.
2. İki balonu doğrulanmış düğümlere kurun. Gerçek yatağa Mining Camp yerleştirip ödeme bekleyin. Cannon Tower’ı kurup bağlanın, W/A/S/D ile açıyı değiştirin ve Space ile ateşleyin. T13’ten sonra aynı savaş devam etmeli ve Speed geri sayımı başlamalı.
3. Tutorial ortasında Pause/Resume, yanlış kart ve taşıma iptalini deneyin. Yeniden oynayışta varsayılan Skip Tutorial ve ayrı Play Tutorial seçimini kontrol edin. Kampanya zaferi ve tutorial tamamlanma kaydını ayrı doğrulayın.
