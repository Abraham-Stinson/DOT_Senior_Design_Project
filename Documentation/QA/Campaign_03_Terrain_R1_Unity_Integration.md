# Campaign_03 — Stormbreaker · Unity Integration R1

25 Aralık kapanışında bölüm tasarımı, gameplay referansı, Photoshop Terrain R1 üretimi ve görsel kabulü ile Unity terrain ve Campaign entegrasyonu tamamlandı. Kullanıcı manuel oynanışta haritayı, yerleşimi, Campaign akışını ve AI davranışını kabul etti. Kapanışta önceki otomatik test sonuçları korundu.

## Entegrasyon

Beş bağımsız terrain kökü, onaylı paketin sol alt koordinatlarını ve 31–35 kimliklerini kullanıyor. Görsel katmanlar 192 PPU, fizik maskeleri 64 PPU. Runtime sprite pivotu sol altta. Dört altın yatağı West Base, Lower Central Passage, Elevated Mine ve East Defensive Ridge ankrajlarında. Kamera ortografik boyutu 5,625, deniz seviyesi −3,40. Önceki Campaign sahnesinin arka planı, gemi boyutları, su render’ı ve yıkılabilir arazi bileşenleri yeniden kullanıldı.

Territory Balloon ve Tower adayları merkezi 0,75 dünya birimi standardını kullanıyor. Kulelerde REV-002’nin hücre içi aday araması aktif. Mining Camp, mevcut Gold Deposit doğrulaması üzerinden yerleşiyor. Global yerleşim toleransları veya ada geometrisi değiştirilmedi.

Campaign_02 zaferi, kazanılan challenge yıldızlarından bağımsız olarak Stormbreaker erişimini açıyor. Eski kayıt aynı anahtardan okunuyor. Fight tam Campaign_03 sahne yolunu kullanıyor. Üçüncü bölümün zaferi aynı kayıtta saklanıyor ve Campaign_04 kilitli kalıyor. Battle Preparation adımı kullanılmadan mevcut Campaign açılışı ilerliyor.

Blue yükünde Shield Tower, Campaign_02 zaferiyle kazanılan mevcut kart sahipliğine bağlı. Red, aynı dört kartı ve mevcut Hard profilini kullanıyor. AI gerçek ekonomi, yerleşim, saldırı ve savunma kurallarına tabi. Speed eşiği 420 saniye, Survival eşiği %75 Blue HQ canı. Bu eşikler ve geçici diyalog Preview Catalog üzerinden düzenlenebilir. İlk ve tekrar Stormbreaker zaferlerinde normal Victory ekranı kullanılıyor.

## Doğrulama

- **EditMode 44/44.** Terrain import ölçüleri, üçlü Campaign kaydı ve editör rollback’i geçti. İlk rollback Campaign_03’ü temizleyip Shield Tower’ı korudu. İkinci rollback Campaign_02 zaferiyle birlikte Shield Tower’ı kaldırdı. Kaynak paketteki yirmi terrain PNG ve maske, Unity’deki dosyalarla birebir eşleşti.
- **Odaklı PlayMode 7/7.** Stormbreaker eski kayıtla gerçek Fight ve tam sahne yolundan açıldı. Campaign_01 Space/Enter, açılış kilidi ve üç bina türünün suya düşme kontrolleri de geçti.
- **Stormbreaker tekrar koşusu 2/2.** Fight regresyonuna ek olarak gerçek altınla kurulan Batı Üssü topunun zemini kontrollü arazi kesimiyle kaldırıldı. Top düştü ve mevcut su kuralıyla kaldırıldı. Yüzen adanın maskesi bu kesimde değişmedi.
- **Önceki bölüm AI regresyonu 2/2.** Son AI değişikliğiyle iki gerçek sahne açıldı. Campaign_01 Easy profili, 1,45 saniyelik karar aralığı ve üç kartı korudu. Campaign_02 Normal profili, 0,90 saniyelik karar aralığı ve Red Shield Tower kartını korudu.
- **Gerçek Campaign menüsü.** Tek zafer yıldızı içeren eski Campaign_02 kaydıyla Level 03 paneli, Fight, Blue Fleet–Red Fleet, Dialogue ve Objectives doğrulandı. Maç saati, ekonomi ve AI açılış sırasında bekledi. Campaign_04 kilitli kaldı.
- **Canlı oyuncu kontrolleri.** AI’ın bekletildiği izole rota koşusunda Blue, gerçek altınla Batı Üssü ve Alt Geçit’te maden ve top, Üst Rafta top ve kalkan kurdu. West Base üzerindeki top için maden kurulduktan sonra REV-002’nin X ≈ −6,13 adayı kullanıldı.
- **Yüzen altın yatağı.** Ayrı rota koşusunda Blue, Üst Taarruz Rafı üzerinden gerçek altınla balonlar kurdu. Son balon (1,50, 1,50) konumundan Elevated Mine yatağını kapsadı. HQ’dan satın alınan 15 G Mining Camp, yatak 3’e yerleştirildi. Madenin ilk gerçek altın ödemesi gözlendi.
- **Kontrollü maç sonuçları.** Red HQ hasarıyla elde edilen zafer, kart animasyonu olmadan normal Victory ekranını açtı. Üçüncü bölümün tamamlanması yeni Unity sürecinde geri yüklendi. Son PlayMode koşusunda Blue HQ hasarıyla Defeat ekranı açıldı, kart ödülü gösterilmedi ve izole kayıt değişmedi (1/1).
- **Red AI, son ayarla.** Red gerçek ekonomiyle doğu madenini kurdu ve gelir elde etti. İlk Cannon Tower’ı ileri genişlemeden önce East Defensive Ridge üzerinde (X ≈ 6,14) kurdu. Shield Tower için geçerli yerleşim adayı seçildi (yaklaşma noktası ≈ 3,72, 0,53), ancak taşıma sırasında pilot arazi çevresinde geçerli rota bulamadı. Ardından HQ’ya ve topa iniş için de rota bulunamadı. Bu koşuda kalkan kurulumu, kalkan etkinleştirme, top ateşleme ve yükseltme doğrulanmadı. Bulgular pilot geçiş açıklığıyla ilgili. Onaylı ada geometrisine, yerleşim toleranslarına ve fizik kurallarına dokunulmadı.

**Açık QA · Red AI rota planlama.** Kullanıcının manuel oynanış testinde otomatik koşudaki rota hatası tekrar gözlemlenmedi. Kalkan teslimi ile HQ ve topa yeniden erişim, sonraki genel QA aşamasında tekrar değerlendirilecek.

## Game View

- [Bölüm başlangıcı](../Art/Campaign_03_R1/01_Stormbreaker_Gameplay_Start.png)
- [Level 03 bilgi paneli](../Art/Campaign_03_R1/02_Level_03_Panel.png)
- [VS, diyalog ve hedefler](../Art/Campaign_03_R1/03_Stormbreaker_Introduction.mp4)
- [Alt ve üst rotalar, yüzen maden, Red madeni ve ilk top](../Art/Campaign_03_R1/04_Stormbreaker_Routes_And_AI.mp4)
