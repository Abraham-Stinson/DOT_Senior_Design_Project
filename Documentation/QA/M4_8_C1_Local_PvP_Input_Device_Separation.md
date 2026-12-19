# M4.8-C1 — Local PvP cihaz ayrımı

## Normal oyun ve Editor modu

Normal Local PvP'de P1 klavye veya gamepad, P2 boşta bir gamepad kullanır. Battle Preparation'da P1 klavye için Space veya gamepad için A/South ile katılır. P2 ayrı gamepad'in A/South tuşuyla katıldıktan sonra kart paneli açılır. Katılım girdisi READY sayılmaz. Kart seçimi ve READY oyuncu başına tutulur. Maç başlatma iki geçerli cihaz ve iki hazır deste gerektirir.

Unity Editor'da **Tools → Gameplay → Allow Shared Keyboard Local PvP** seçeneğini işaretleyin. P1 WASD ve mevcut aksiyonları, P2 Enter ile katılıp yön tuşları ve mevcut P2 aksiyonlarını kullanır. İşareti kaldırarak normal cihaz kurallarına dönün. Seçenek yeni Editor oturumunda varsayılan kapalıdır ve yalnızca Editor SessionState'te tutulur. Player derlemesinde setter ve menü derlenmez, ortak klavye kontrolü sabit olarak kapalıdır.
Mevcut **Tools → Gameplay → Test Competitive_01 (Local PvP)** kısayolu bu Editor seçeneği açıkken kullanılabilir.

## Teknik bağlantı

- TitleScreen bypass akışı korundu. Önceki TitleScreen herhangi bir tuştan başlangıç bildirimi alıyordu ve bir cihazı oyuncuya ayırmıyordu. Mevcut oynanış controller'ları Input Action Asset yerine doğrudan Input System cihazları okuyordu. Cihazlar mevcut Input System nesneleri üzerinden [LocalPvpDevices](../../Assets/Gameplay/Scripts/Core/LocalPvpDevices.cs) ile atanır.
- [ScreenRouter](../../Assets/UI/Runtime/ScreenRouter.cs) mevcut Battle Preparation, kart düzenleme ve READY akışını seçili cihazla besler. [BattleLaunchContext](../../Assets/Gameplay/Scripts/Core/BattleLaunchContext.cs) bu atamaların kopyasını maça taşır. [BattleLaunchService](../../Assets/Gameplay/Scripts/Core/BattleLaunchService.cs) tam cihaz çifti bulunmayan Local PvP başlatmasını engeller.
- Gamepad'de sol çubuk veya D-pad yön, A/South bağlamsal aksiyon, B/East iptal veya basılı tutarak satış, Y/North upgrade, Start pause açma/kapatma için kullanılır. [ZeppelinLocalInput](../../Assets/Gameplay/Scripts/Zeppelin/ZeppelinLocalInput.cs) ve [ZeppelinTowerController](../../Assets/Gameplay/Scripts/Buildings/ZeppelinTowerController.cs) mevcut hareket, satın alma, taşıma, yerleştirme, docking ve top aksiyonlarını aynı oyuncunun cihazından okur.
- Hazırlıkta kopan cihazın READY durumu kaldırılır ve boş koltuk yeni bir katılım bekler. Diğer oyuncunun cihazı, kartları ve hazır durumu korunur. Aktif maçta kopan cihazın girdileri nötr olur ve yabancı bir gamepad koltuğu devralamaz. Input System aynı cihaz nesnesini geri yüklerse atama yeniden kullanılabilir. İki gamepad de çıkarılsa klavyenin mevcut global Escape duraklatması kullanılabilir. Otomatik pause ve yeni cihazla aktif maçta yeniden katılma akışı açık QA konusudur.

## Doğrulama

Unity 6000.3.26f1 kullanıldı. Cihaz senaryoları Input System tarafından eklenen sanal klavye ve gamepad nesneleriyle çalıştırıldı. **EditMode 13/13**. Normal modda tek veya ikinci klavye ile P2 atamasının reddi, aynı gamepad'in iki koltuğa atanamaması, iki geçerli kombinasyon, Editor seçeneğinin kapatılması ve mevcut maç yapılandırması doğrulandı.

**Odaklı PlayMode 7/7.** Tek cihazla başlatma engeli, ayrı katılım ve READY girdileri, bağımsız deste seçimi, hazır gamepad kaybı ve yeniden katılım doğrulandı. Klavye + gamepad senaryosu gerçek docking, HQ Shop seçimi, satın alma, iptal iadesi, Cannon Tower yerleştirme, nişan ve ateşlemeyi kapsadı. İki gamepad senaryosu bağımsız hareketi, kopan koltukta nötr girdi, üçüncü gamepad'in devralmaması ve global Escape duraklatmasını doğruladı. Editor ortak klavye, Campaign WASD/yön tuşu eşdeğerliği, First Voyage T01–T14, Battle vs AI mağazası ve iki oyunculu Competitive HQ Shop regresyonları geçti. [EditMode cihaz testi](../../Assets/UI/Tests/EditMode/LocalPvpDevicesTests.cs) · [PlayMode cihaz testleri](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.LocalPvpDevices.cs)

Windows Player script derlemesinde ortak klavye getter'ı sabit false döndü. Assembly incelemesinde setter ve Editor menü türü bulunmadı. Bu kontrol yalnızca Player script derlemesi üzerinden yapıldı.

Ek sonuç ekranı doğrulamasında Local PvP ve Battle vs AI geçti. Campaign sonuç/Replay senaryosu zaman aşımına uğradı. Aynı sonuç, değişiklikleri içermeyen HEAD kopyasında da tekrarlandı. Campaign yön tuşu ve tutorial kontrolleri ayrı senaryolardır.

## Manuel kabul

1. Editor ortak klavye seçeneği kapalıyken Local PvP hazırlığını açın. Space ile P1'i atayın. Enter ve yön tuşları P2'yi açmamalı. P1 kartlarıyla çalışabilmeli.
2. Gamepad'de A/South ile P2'yi ekleyin. Bir sonraki ayrı onay READY olabilir. Bir oyuncu hazırken maç başlamamalı.
3. Hazırlıkta hazır gamepad'i çıkarın. İlgili READY kaldırılmalı ve FIGHT engellenmeli. Diğer oyuncunun destesi korunmalı. Gamepad'i geri bağlayıp tekrar katılın.
4. İki farklı gamepad ile ayrı ayrı katılın ve maçta hareket, mağaza, satın alma, taşıma, yerleştirme, docking ve top aksiyonlarını deneyin. Üçüncü cihaz iki oyuncudan birini devralmamalı.
5. Editor ortak klavye seçeneğini açıp mevcut WASD ve yön tuşu düzeniyle iki oyunculu akışı deneyin. Seçeneği kapatıp yalnızca klavyeyle P2'nin katılamadığını doğrulayın.

Fiziksel klavye + gamepad ve iki fiziksel gamepad kabulü ayrı QA maddesi olarak bekliyor.
