# M3.4-QA-R1 — Gameplay hata düzeltmeleri

Unity 6000.3.26f1 · Level_01 · 8 Aralık 2026

## Kök neden ve çözüm

| Hata | Kök neden | Uygulanan çözüm |
|---|---|---|
| BUG-001 · Balon ve kara yerleşimi | Aynı yerleşim rezervasyonu havadaki balonla kara yapısının tabanını karşılaştırıyordu. Böylece fiziksel kutular arasında mesafe varken kara düğümü elenebiliyordu. | Balonun mevcut hava rezervasyonu ve kara yapılarının kendi aralarındaki rezervasyon kontrolü korunur. Kara yapısı ile balon arasında iki yapının fiziksel kutuları, yerleşim rotasyonuyla karşılaştırılır. |
| BUG-002 · Air Tender yanaşması | M3.3-R1’in yumuşak geçişi gemi istasyonuna bağlıydı. Kule yolu işgal kaydından hemen sonra Rigidbody konumunu doğrudan DockPoint’e yazıp filikayı gizliyordu. | Cannon ve Shield girişleri aynı sabit zaman adımlı hareket döngüsünü ve Ease In Out eğrisini kullanır. Kule girişinin varsayılan süresi 0,24 saniyedir ve Inspector’dan ayarlanabilir. Kule rezerve edilir, geçişte hareket ve etkileşim girdileri tüketilir ve filika DockPoint’e ulaştığında kule kullanıma açılır. Tam DockPoint’te başlandığında hareket mesafesi sıfırdır. |
| BUG-003 · Contextual UI | Komut yerleşimi ilk olarak nesnenin yanını deniyordu. Taşıma ve düğüm yakalama aynı birleşik kutuyu ankraj olarak kullanıyordu. | Etkileşim komutları bina altında, serbest taşıma komutu yük üstünde, yakalanan düğümün komutları filika üstünde yer alır. Konum savaş kamerasından Canvas’a aktarılır. Halat, filika ve ikinci oyuncunun paneliyle çakışma yatay kaydırmayla önlenir. Üst sınırda iki satır sığmadığında BUILD ve CANCEL yan yana dizilir. Komut için yeterli dikey alan kalmazsa panel gizlenir. |
| BUG-004 · Taşınmış cevher | Yerleşim sorgusu cevherin doğrulanmış arazi, parça ve revizyon kaydını kullanmadan yüzey arıyordu. Hâkimiyet ikinci kez kamp gövdesinin merkezinde sınanıyordu. | Kaynağın güncel pozuna ve bağlı fiziksel yüzeyine dayalı sınırlı sorgu kullanılır. Kampın mevcut eğim, taban desteği ve açıklık koşulları uygulanır. Hâkimiyet cevher ankrajından okunur. Poz veya destek kaydı değişen düğüm kullanılamaz. Hareketli ve contested kaynaklar inşaya kapalı kalır. |

## Değişen dosyalar

- Yerleşim ve temas · `BuildingPlacementController.cs`, `BuildingFootprint.cs`, `CombatTarget.cs`, `BuildingGroundPose.cs`, `DynamicSurfaceSolver.cs`, `GoldDeposit.cs`.
- Geçiş ve sunum · `ZeppelinTowerController.cs`, `BattleSessionBootstrap.cs`, `BattlePresentation.cs`.
- Regresyon · `OfflineMatchIntegrationTests.cs`. Doğrulama MainMenu üzerinden açılan Level_01 Local PvP maçında yapılır.
- İncelenen bağlantılar · `Level_01.unity`, `MainMenu.unity`, Territory Balloon, Cannon Tower, Shield Tower, Gold Deposit ve NetworkZeppelin prefabları. Sahne, prefab, build profili ve sanat dosyalarında değişiklik yapılmadı.

## Otomatik doğrulama

| Kontrol | Kapsam | Sonuç |
|---|---|---|
| Balon rezervasyonu | Yalnızca rezervasyonu kesen kara pozu, gerçek kutu çakışması, kara–kara ve hava–hava rezervasyonları | Geçti |
| Giriş ve contextual UI | Blue Cannon, Red Shield, ara konum, hareket kilidi, ayrılma ve komutların üç dikey konumu. Viewport girdileri 1920×1080, 1280×720, 1024×768 ve 2560×1080 | Geçti |
| Yer değiştiren cevher | İkinci terrain nesnesine düşme, kaynak ankrajında hâkimiyet, contested engeli ve kampın aynı cevheri sahiplenmesi | Geçti |
| Mevcut terrain ve support | Tekrarlanan kesik, kısmi destek, düşme ve iniş, terrain maskesi ve Replay | Geçti |
| EditMode | Tüm proje testleri, ortak sahne listesi | 65 geçti, 0 başarısız |
| PlayMode | Tüm proje testleri, ortak sahne listesi | 87 geçti, 14 başarısız, 1 atlandı |
| Son odaklı PlayMode | Dört hata, gemi geçişi, terrain, support ve yerel FishNet | 46 geçti, 0 başarısız |
| Steam tek-host takip koşusu | Gerçek Steam ile lobi kurma, yerel probe ve iki açma/kapatma döngüsü | 1 geçti, 0 başarısız |
| Windows x64 Development | Windows_Gameplay profili, MainMenu ve Level_01 | Başarılı, 0 hata ve 0 uyarı |

Eklenen testler

- `BalloonReservationDoesNotBlockClearGroundBuildingHitbox`
- `TowerEntryEasesAndContextFollowsCarryBuildAndInteraction`
- `RelocatedOreOnNewTerrainUsesResourceTerritoryForCamp`

İlk koşu Windows_Gameplay profilinden miras kalan sahne listesiyle açıldı. Yalnızca MainMenu ve Level_01’i içeren bu liste, SampleScene ve NetworkTest kullanan editör testleri için yetersizdi. Test kopyasında ortak sahne listesi seçildi ve tam paketler bu ayarla tekrarlandı.

Tam PlayMode koşusunda kalan 14 başarısızlık, değişiklik öncesi `07ffe66` üzerinde aynı testler seçildiğinde aynı hata ile yeniden oluştu. Kapsam dışındaki eski testler ve gameplay davranışları değiştirilmeden bırakıldı.

| Grup | Sayı | Tekrarlanan sonuç |
|---|---|---|
| LocalGameplay | 4 | İniş henüz Settling aşamasında, filikanın bütün sprite’larının etkin olması bekleniyor, maden düğümü eski X ölçütüyle bulunamıyor, Shield önizlemesi 3 yerine 5 renderer içeriyor. |
| Navigation | 5 | Eski menü ve mağaza akışlarında beklenen etkin nesne veya öğe sayısı karşılanmıyor. |
| OfflineMatchIntegration | 5 | Önceki test kurulumları yeni eğim ve hâkimiyet koşullarında geçerli kara düğümü bulamıyor. Campaign ve Battle vs AI parametreleri ayrı testlerdir. |

`SteamHostLocalProbeAndRepeatedLeaveCreate`, tam koşuda Steam hazır olmadığı için atlandı ve Steam hazırken yapılan son tek-host koşusunda geçti. Tam koşuda gerçek Steam lobi işlemleri ve `SingleHostFishNetSceneMembershipAndOnlineBootstrap` geçti. Ayrı yerel FishNet istemcisiyle gameplay sözleşmeleri ve terrain kesiklerinin iki bağımsız görsel maskeye uygulanması da geçti.

Kayıtlar · [Son EditMode](../../.utmp/M34QAR1_Final_EditMode.xml) · [Tam PlayMode](../../.utmp/M34QAR1_Shared_PlayMode.xml) · [Önceki sürüm](../../.utmp/M34QAR1_Baseline.xml) · [Son odaklı PlayMode](../../.utmp/M34QAR1_FinalFocused.xml) · [Tek-host Steam](../../.utmp/M34QAR1_SteamHostSmoke.xml)

Windows x64 Development çıktısı `Builds/WindowsGameplay_M3_4_QA_R1/Untitled Pirate Game.exe`. Unity BuildReport sonucu `Succeeded`, hedef `StandaloneWindows64`, Development bayrağı etkin. [Build günlüğü](../../.utmp/M34QAR1_Build.log)

## Networking

Protokol 6 ile mevcut mesaj sözleşmeleri korunur. Kuleye yanaşma pozu host tarafından hesaplanır ve mevcut FishNet NetworkTransform üzerinden sunulur. Filikanın gizlenmesi mevcut pilot durumuyla aktarılır. Cevherin güncel destek kaydı ve terrain olay sırası, mevcut snapshot ve terrain günlüğü yolunu kullanır.

İki bilgisayarlı Steam testi ve nihai manuel kabul bekliyor. Önceki M3.4-B ve M3.4-C kabul kayıtları açık kalır. Tam otomatik paket yeşil olmadığı için M3.4-QA-R1 teknik kapanışı bekliyor. [Bekleyen multiplayer kabulü](PendingMultiplayerAcceptance.md)

## Unity Editor’da manuel kabul

1. `Assets/Scenes/MainMenu.unity` sahnesini açın. Play’e basıp **Skirmish → Local PvP → Level_01** üzerinden iki oyuncuyu hazır edin. Cannon ve Mining Camp kartlarını iki takımda da seçin. Shield erişimi bulunan bir test profiliyle Shield senaryosunu tekrarlayın.
2. Balonu bir kara düğümünün yakınına yerleştirin. Yapının gövdesiyle balonun fiziksel kutusu kesişmeyen kara düğümüne kule kurun. Aynı dolu kara düğümüne yeniden kurmayı deneyin. İlk inşa gerçekleşmeli, ikinci hareket inşa başlatmamalı.
3. Bir Cannon veya Shield Tower tamamlandığında filikayı DockPoint’ten biraz uzakta durdurun. Blue için **Space**, Red için **Enter** kullanın. Hareket veya tekrar etkileşim girdisi verirken filikanın kesintisiz biçimde kuleye oturmasını gözleyin. **X / Backspace** ile ayrılın. Gemi ile mağaza giriş ve çıkışını da bir kez tekrarlayın.
4. Satın aldıktan sonra düğümden uzakta **CANCEL** komutunun yükün üstünde olduğunu kontrol edin. Geçerli düğümü yakalayınca **BUILD / CANCEL** filikanın üstüne geçmeli. Kurulu kuleyle etkileşirken komutlar kulenin altında görünmeli. Game View’ı 1920×1080, 1280×720 ve 4:3 olarak değiştirin. İki oyuncuyla yakın bölgelerde eşzamanlı komutları ve önceki komutların temizlenmesini kontrol edin.
5. Bir altın yatağının altına Cannon ile ateş edin. Cevher düşerken eski konumda düğüm veya parıltı kalmamalı. Yeterli taban alanı bulunan ve yalnızca takımınıza ait bir yüzeye oturduğunda yeni düğümden kamp kurun. İkinci kesikten sonra kontrolü tekrarlayın. Karşı takım alanı örtüştüğünde inşanın engellendiğini doğrulayın.
6. Cevheri sahiplenen kampı satın veya yıkın. Aynı kaynak güncel konumdan tekrar kullanılabilir olmalı. Sonuç ekranından **Replay** ile yeni maça geçip kaynakların ve arazinin başlangıç durumuna döndüğünü kontrol edin.
