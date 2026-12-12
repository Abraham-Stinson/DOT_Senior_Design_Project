# M4.3-A-R1 — Campaign_01 sinematik giriş

## Görsel düzen

[BattleIntroduction](../../Assets/UI/Components/BattleIntroduction.prefab) mevcut Navigation Canvas’a yüklenir. Altında `BackgroundDimmer`, `CinematicLetterbox` ve `VersusScreen` bulunur. `TopBar` ve `BottomBar` ayrı RectTransform’lardır. `DialogueContainer`, `BottomBar` içindedir. Bağımsız `PlayerGroup` ve `EnemyGroup` mevcut Classic Pirate Sprite’larını eşit 440 × 325,25 px ölçüde ve merkeze dönük gösterir. Pirata One VS ve Nunito ekip isimleri mevcut assetleri kullanır.

1920 × 1080 kadrajda üst ve alt bar 1920 × 170 px, aradaki görünür alan 1920 × 740 px. Bar rengi opak `#102735`, arka plan karartması `#19384C` ve varsayılan alpha 0,60. Bar yüksekliği ekran yüksekliğine orantılıdır. Son yerleşimde gemi merkezleri (480, 520) ve (1440, 520), VS merkezi (960, 540), isimlerin merkezi Y = 740 px konumundadır.

| Inspector | Varsayılan |
| --- | --- |
| Letterbox Height / Color | 170 px / `#102735` |
| Letterbox Open / Close Duration | 0,40 / 0,35 sn |
| Background Dim Alpha | 0,60 |
| Versus Entrance / Text Fade | 0,45 / 0,20 sn |
| Versus Hold Duration | 2,00 sn |

Barlar dış kenarlardan eş zamanlı ve Ease In Out hareket eder. Açılma tamamlanınca gemiler yanlardan gelir. VS, filo hareketinin son bölümünde görünür. İki saniyelik bekleme, giriş tamamlandığında başlar. Diyalog satırları boyunca barlar açık kalır ve son satırdan sonra ters yönde kapanır. Tüm animasyonlar ölçeklenmemiş zamanı kullanır.

## Gerçek Campaign akışı

MainMenu → Campaign → First Voyage → harita giriş geçişi → Campaign_01 sahnesi → Versus → mevcut diyalog satırları → aktif maç. Campaign_01 kart seçimi ekranını atlar. Territory Balloon, Mining Camp ve Cannon Tower, mevcut kart kullanılabilirliği ve `BattleLaunchContext` doğrulamasıyla iki takıma donatılır. Mevcut kart seçimi altyapısı yerinde duruyor.

`BattleLaunchService` sahnenin hazır olmasını maçın aktif olmasından ayırır. Başlangıç kapısı, bulunduğu süre boyunca mevcut simulation, control ve hasar/yetki kontrollerine yansır. `BattleSessionBootstrap` yerel kontrolü kapalı kurar, `BattleFieldHud` kurulumu kapı açılana kadar bekler, sağlık ve hedef göstergeleri giriş sırasında gizlenir. Sahne, sahiplik ve başlangıç ekonomisi bu bekleme sırasında hazırlanır. Kamera viewport ve ortografik boyutu değişmez.

Geçici diyalog, mevcut katalog satırlarını, konuşmacı sırasını ve Enter/Space ilerletmesini kullanır. Son satır kapanışı başlatır. Prefab veya kart doğrulaması başarısızsa harita giriş durumu toparlanır. Saha oluşmazsa yüklenen maç kapatılıp menüye dönülür.

## Dosyalar ve doğrulama

- `MainMenu.unity` prefab bağlantısını içerir. `BattleIntroduction.prefab`, `CinematicLetterbox.cs` ve `CampaignIntroduction.cs` görsel akışı, `ScreenRouter.cs` bölüm girişini ve diyaloğu yürütür.
- `BattleLaunchService.cs`, `BattleSessionBootstrap.cs`, `BattleFieldHud.cs` ve `CombatTarget.cs` başlangıç kapısını ve sunum zamanlamasını uygular.
- Unity 6000.3.26f1’de yedi odaklı PlayMode senaryosunun **7/7’si geçti**. Enter ve Space ile normal giriş, başarısız harita girişi sonrası tekrar deneme, üç başlangıç kartı, mevcut diyalog, iki saniyelik Versus beklemesi, kilit sırasında değişmeyen altın, konum ve hasar, kapanış sonrası HUD, hareket ve gelir ile yerel PvP akışı doğrulandı. İlk koşuda bar konumu için sıfıra tam eşitlik bekleyen assertion güncellendi. Ölçüm farkı 0,000001 px’den küçüktü ve ilgili senaryo yeniden çalıştırıldığında geçti.
- 1920 × 1080, 1280 × 720 ve 2560 × 1440 Game View’da barlar ekran genişliğini kapladı. Her bir barın yüksekliği sırasıyla 170, 113,33 ve 226,67 px ölçüldü. Gameplay kamera viewport’u ve boyutu giriş boyunca aynı kaldı.
- Odaklı koşularda beklenmeyen Campaign runtime exception veya C# derleme hatası görülmedi. Geçersiz harita testi beklenen bir hata kaydı üretti. Steam kapalı uyarısı yerel doğrulamayı etkilemedi. Challenge sayacı ve Objective ekranı ilerideki aşamalara ait.
- [Nihai Versus Game View](../Art/M4_3_A_R1_Cinematic_Introduction/01_Campaign_Versus.png) · [Sinematik giriş videosu](../Art/M4_3_A_R1_Cinematic_Introduction/02_Campaign_Cinematic.mp4)

## Manuel kabul

1. MainMenu → Campaign → First Voyage yolunu Enter veya Space ile açın. Harita geçişinden sonra gerçek Campaign_01 üzerinde iki barın, gemilerin ve VS’nin sırayla geldiğini kontrol edin.
2. Versus sırasında hareket ve bırakma girdilerini deneyin. HUD görünmemeli, filika yer değiştirmemeli. Yaklaşık iki saniye sonra mevcut diyalog açılmalı ve barlar konumunu korumalı.
3. Enter veya Space’i ayrı ayrı basarak iki satırı ilerletin. Son satırdan sonra barlar dışarı kaymalı. HUD geldikten sonra oyuncu hareketi ve altın üretimi başlamalı.
