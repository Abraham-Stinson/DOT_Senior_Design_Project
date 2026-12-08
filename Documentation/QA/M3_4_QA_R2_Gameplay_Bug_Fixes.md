# M3.4-QA-R2 — Level_01 oynanış düzeltmeleri

Unity 6000.3.26f1 · 8 Aralık 2026

Manuel QA ekranları 438–440, R1 kaynak değişiklikleri ve gerçek Level_01 Inspector ayarları karşılaştırıldı. Level_01 entegrasyon testleri MainMenu, gerçek mağaza, terrain ve yapı prefablarıyla çalıştı. Konum ve atış yönü test hazırlığında gerektiğinde sabitlendi. Satın alma, hareketle düğüm yakalama, inşa ve mermi ateşleme gerçek oyun girdisinden geçti.

## BUG-001 · Balon ve kara düğümleri

R1 sürümünde iki balon, Level_01 mağazasından alınıp normal düğümlerinden kuruldu. İkinci balon `(-5, -1)` konumundayken, altındaki x = −5 düz kara düğümü Cannon alındıktan sonra listede yoktu. R1 testi yalnızca iki kutunun ayrık olduğu yapay bir pozda overlap metodunu çağırmıştı. Gerçek kara düğümü balonun savaş için kullanılan hitbox’ıyla kesişebiliyordu ve düğüm üretiminde eleniyordu.

Hava ve kara rezervasyonları aynı kategori içindeki ayak izleriyle karşılaştırılıyor. Kara düğümünün arazi desteği, contested kontrolü ve gemi gövdesi kontrolü uygulanıyor. Önizleme, yakalama ve onay aynı düğüm koleksiyonunu kullanıyor. Son onayda koleksiyon yeniden hesaplanıyor. Cannon tarafından kullanılan hasar kutuları bu düzeltmeden etkilenmiyor.

## BUG-002 · Building placement node capture animasyonu

`BuildingPlacementController.AnimateCarry` kara pozu bulduğunda konumu, açıyı ve ölçeği hemen nihai değerlere yazıyor, ardından metottan dönüyordu. R1 öncesi regresyon ölçümünde gerçek hareket girdisiyle düğüm yakalandı ve ilk kontrol edilen karede ölçek doğrudan **1,0** çıktı. Serbest taşıma ve düğümü bırakma, bu erken dönüşe uğramadığı için yumuşak çalışıyordu. R1, bina taşıma önizlemesi yerine kule etkileşimine giriş animasyonunu test etmişti.

Taşıma önizlemesi her karede güncel hedef konumuna, açıya ve ölçeğe aynı interpolasyonla yaklaşır. İp önizlemenin o karedeki yük kancasına bağlanır. Bina kurma işlemi son doğrulanmış fiziksel pozdan gerçekleşir. Kuleye giriş R1 öncesindeki doğrudan DockPoint davranışına döndü. Gemi istasyonunun yumuşak yanaşma ve kalkışı, iptal ve kabul edilen üç contextual UI ankrajı korunur.

Cannon, Shield ve Mining Camp için ara konum ve ölçek ölçüldü. Cannon’da farklı düğüme hızlı geçiş, bırakma ve tekrar yakalama test edildi. Eğimli Cannon önizlemesi son pozuna ulaştıktan sonra gerçek bina pozuyla eşleşti.

## BUG-004 · Dinamik cevher ve maden kampı

Level_01’de Lv2 Cannon mermisi merkez cevheri taşıyan araziyi kesti. Cevher `(0,00; −0,92)` konumuna yaklaşık −15,9° açıyla oturdu. Terrain 1, bağlı parça 1 ve revizyon 2 geçerliydi. Fiziksel aramada yeterli destek bulan 749 aday vardı. Bu adayların tamamında kamp gövdesi krater duvarıyla çakıştı. Bu dar kraterde kırmızı X doğru sonuçtur.

R1’in olumlu testi ikinci ve düz bir tanılama platformu kullanıyordu. Gerçek kraterin kenarı ikinci mermiyle kesildiğinde cevher aynı pozda kaldı ve revizyon 3’e geçti. Tanılama 408 destekli ve gövdesi sığan poz buldu. Buna rağmen cevherin dar oturma düzlemine bağlı kamp araması geçerli düğüm üretemedi.

Güncel terrain, bağlı parça ve revizyon doğrulanır. Hâkimiyet ve Gold düğümü cevherin gerçek ankrajından okunur. Merkez poz başarısızsa aynı bağlı parçada, cevheri kamp tabanının altında tutan yakın konum ve açılar sınanır. Kampın 35° eğim sınırı, %65 kesintisiz destek eşiği, gövde açıklığı ve rezervasyon koşulları uygulanır. Son testte iki gerçek mermi kullanıldı. Dar krater reddedildi, genişleyen kraterde contested hâkimiyet kurulum komutunu engelledi ve contested kapsam kaldırılınca aynı cevherden kamp kurulup üretim başladı.

**Tools → Gameplay → Enable Gameplay Debug Tools** açıkken reddedilen maden kurulumlarında `[Placement QA]` satırı kaynak kimliğini, fazını, konumu, açıyı, terrain ve bağlı parça kimliklerini, revizyonu, hâkimiyeti ve ret sebebini yazar.

## Uygulama ve doğrulama

- Yerleşim · `BuildingPlacementController.cs`, `BuildingFootprint.cs`, `BuildingGroundPose.cs`, `GoldDeposit.cs`, `TerrainDepositContact.cs`.
- Kule etkileşimi · `ZeppelinTowerController.cs`. R1 kule geçişi ve pause kilidi kaldırıldı. R1 contextual UI bağlantıları korundu.
- Regresyon · `OfflineMatchIntegrationTests.cs`, `LocalGameplayTests.cs`, `NavigationTests.cs`.
- Level_01’in authored terrain’i, MainMenu akışı, ilgili prefab ayarları ve ağ otoritesi incelendi. Scene veya prefab değişikliği yapılmadı.

### R1’den gelen 14 başarısız test

| Grup | Sayı | Kök neden ve test düzeltmesi |
|---|---|---|
| Navigation | 5 | Testler yeni maçtaki filikaların hemen uçuşa açık olduğunu varsayıyordu. Başlangıçta iki filikanın yuvada olduğu doğrulanıyor. Ardından gerçek ayrılma girdisiyle moda uygun sayıda operatörün uçuşa geçmesi bekleniyor. |
| LocalGameplay | 4 | Düşme testi Settling fazını beklemiyordu. Dock testi her renderer’ın etkin olmasını bekliyordu. Shield önizlemesi üç placeholder parçaya sabitlenmişti. Maden testi kamp kökü ile cevherin X konumunu eşit kabul ediyordu. Bunlar sırasıyla gerçek oturma sonu, önceki renderer durumları, prefabın taşıma sprite’ları ve kaynak kimliğiyle sınanıyor. |
| OfflineMatchIntegration | 5 | Balon, satış, Classic Pirate, Campaign ve Battle vs AI kontrolleri geçerli kara hâkimiyeti için eski test konumlarına güveniyordu. Üretimdeki satın alma ve balonla hâkimiyet genişletme adımları eklendi. Balonun etkileşimden çıkarılmasına odaklanan sahne, bunun için geçerli kara hâkimiyetiyle hazırlanıyor. |

Önceden başarısız olan 14 test de ilk R2 tam koşusunda geçti. İlk R2 koşusundaki tek başarısız test, eğimli önizlemeyi node yakalandıktan sonraki ilk karede nihai açı ve ölçekle karşılaştırıyordu. Test artık geçiş tamamlanınca nihai pozu kıyaslıyor. Güncellenen bu kontrol ve üç yapı türünün ara kare testi ayrı koşuda 2/2 geçti.

### Sonuçlar

| Kontrol | Sonuç |
|---|---|
| Düzeltme öncesi Level_01 | Balon altındaki kara düğümü yok. Yakalama ölçeği aniden 1,0. Genişleyen kraterde eski arama geçerli kamp pozu üretmiyor. |
| Düzeltme sonrası Level_01 | Balon altından satın alma, düğüm yakalama ve inşa geçti. Taşıma ara kareleri, doğrudan kule girişi, üç UI ankrajı ve cevherden altın üretimi geçti. |
| EditMode | 65/65 geçti |
| Odaklı PlayMode | 48/48 geçti |
| İlk tam PlayMode | 104 geçti, 1 başarısız, 0 atlandı |
| Son tam PlayMode | 105/105 geçti, 0 başarısız, 0 atlandı |
| Windows x64 Development | Başarılı, 0 hata, 0 uyarı |

Derleme hedefi `StandaloneWindows64`, profil `Windows_Gameplay`, Development bayrağı etkin. Çıktı `Builds/WindowsGameplay_M3_4_QA_R2/Untitled Pirate Game.exe`. Yeni C# derleme hatası veya uyarısı kaydedilmedi.

Kanıtlar · [R1 üzerinde Level_01](../../.utmp/M34QAR2_Before.xml) · [Yakalama öncesi ölçümü](../../.utmp/M34QAR2_BeforeProbe.xml) · [Krater fiziksel ölçümü](../../.utmp/M34QAR2_FixProbe.xml) · [EditMode](../../.utmp/M34QAR2_EditMode.xml) · [Odaklı PlayMode](../../.utmp/M34QAR2_Focused.xml) · [Üç yapı ve eğim](../../.utmp/M34QAR2_AnimationFinal.xml) · [Son tam PlayMode](../../.utmp/M34QAR2_PlayModeFinal.xml) · [Development Build](../../.utmp/M34QAR2_Build.log)

Protokol 6 ve mevcut mesaj sözleşmeleri korunur. İnşa ve kaynak sahipliği kararını host verir. Yakalama interpolasyonu görsel önizlemeye uygulanır. Yerel FishNet testleri ayrı istemci sözleşmelerini ve aynı terrain işleminin iki görsel maskeye uygulanmasını, tek-host Steam testleri yerel Steam oturumu ve FishNet başlangıcını doğruladı.

R2 teknik doğrulaması geçti. M3.4 aşamasının kapanışı kullanıcı kabulünü bekliyor. İki bilgisayarlı Steam ve önceki M3.4-B/C kabul maddeleri açık. [Bekleyen kabul listesi](PendingMultiplayerAcceptance.md)

## Manuel kabul

1. MainMenu üzerinden Level_01 Local PvP başlatın. Blue ile iki balon kurarak batı platosunu hâkimiyet alanına alın. İkinci balonu düz yüzeyin üstüne kurun. Altındaki boş kara düğümüne Cannon kurun. Aynı kara düğümüne ikinci kule, aynı hava düğümüne ikinci balon kurmayı deneyin. İkisi de engellenmeli.
2. Bir kara yapısını satın alın. Düğümden uzakta küçük taşıma görünümünü, yaklaşırken büyüme ve uzamayı, ayrılırken küçülme ve geri çekilmeyi gözleyin. Düğümü hızlıca bırakıp yeniden yakalayın. Yerleştirme ve iptali deneyin.
3. Kurulu bir kuleye biraz uzaktan yaklaşın. Space veya Enter ile doğrudan etkileşime girilmeli. X veya Backspace ile ayrılın. Komutların kule altında, serbest taşımada yük üstünde ve yakalamada filika üstünde olduğunu kontrol edin.
4. Cannon ile bir cevherin etrafını dar bir krater oluşturacak şekilde kesin. Cevher düşerken düğüm görünmemeli. Gövdenin sığmadığı yerde kırmızı X beklenir. Yeni bir kesikle yeterli yüzey açın. Cevher takımınıza ait geçerli zeminde oturduktan sonra kamp kurup altın üretimini gözleyin. Contested koşulunu ve Replay sıfırlamasını tekrarlayın.
