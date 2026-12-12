# M4.3-C — Campaign Level Objective & Challenges

## Giriş akışı

MainMenu → Campaign → First Voyage → harita geçişi → Campaign_01 → letterbox ve Versus → Story Dialogue → letterbox kapanışı → **Level Objective & Challenges** → onay → aktif maç.

Space ve Enter diyalogda aynı işlemi yapar. Yazılan satırı tamamlar, tam satırdan sonraki satıra geçer veya son satırda kapanışı başlatır. İki tuş birlikte tek işlem üretir. Shift önceliklidir ve Objective’e yönlendirir. Objective ancak iki onay tuşu bırakılıp yeni Space veya Enter basıldığında kapanır. Kapanışta tuşun bırakılması beklenir ve maç girdisi eski onayı almaz. Campaign_01, Territory Balloon, Mining Camp ve Cannon Tower ile kart seçim ekranını atlayarak açılır.

## Objective sunumu

[LevelObjectiveOverlay](../../Assets/UI/Components/LevelObjectiveOverlay.prefab) içindeki SpotlightDimmer ve ReferenceFrame bağımsızdır. ReferenceFrame altında EnemyTargetArrow, Content/Objective, üç eş genişlikte Victory, Speed ve Survival paneli ile ContinueHint bulunur. Paneller mevcut 24 px 9-slice Campaign LevelPanel ve earned/unearned rozetlerini kullanır. Başlık Pirata One Regular 64 px, panel başlıkları Nunito ExtraBold, açıklamalar Nunito Bold. Ana panel grubu referansta X = 434–1486 aralığında ve ortada konumlanır.

Spotlight, BattleMatch üzerinden gerçek rakip HQ’yu seçer. Aktif Classic Pirate SpriteRenderer sınırlarını gameplay kamerasıyla ekran koordinatına çevirir. UI shader, yuvarlatılmış sınırın içinde karartmayı kaldırır ve kenara doğru yumuşakça uygular. Kırmızı ok aynı üst sınırı izler. HQ materyalleri ve kamera ayarları değişmez.

| Inspector | Varsayılan |
| --- | --- |
| Dim Color / Alpha | #19384C / 0,65 |
| Spotlight Padding / Feather | 18 / 30 referans px |
| Arrow Movement Amplitude / Period | 12 referans px / 0,9 sn |
| Objective Open / Close Duration | 0,30 / 0,25 sn |

## Mücadele ve ilerleme

- **Victory:** Rakip HQ yok edilir ve oyuncu kazanır.
- **Speed:** Zafer, aktif maç süresi en fazla 300 saniyeyken gerçekleşir.
- **Survival:** Zafer anında kendi HQ’sunda en az %50 sağlık kalır. Maksimum sağlık geçersizse yıldız verilmez.

300 saniye ve %50 eşikleri First Voyage bölüm verisinden okunur ve geçici dengedir. Maç sonucu normal zafer verisiyle birlikte oynanış başlangıç zamanı, aktif süre ve oyuncu HQ sağlık ölçümlerini taşır. Speed sayacı yalnız izin verilen fizik adımlarını toplar. Yükleme, Versus, Dialogue, Objective ve pause süreleri sayılmaz. Başarısız sonuçta yıldız verilmez.

Oturumluk Campaign kaydı üç kimliği ayrı bitler olarak birleştirir. Tekrar kazanımlar aynı biti korur ve genel bölüm ilerlemesi ilk uygun zaferle yalnız bir kez artar. Campaign haritası ile tekrar açılan Objective aynı yıldız verisini kullanır. İlk girişte yıldızlar kazanılmamış görünür. Sonuç ekranının mevcut yıldızları o maçta kazanılan koşulları gösterir.

Gameplay başlangıç kilidi Objective tamamen kapanana kadar etkin kalır. HUD, kontrol, hasar, ekonomi ve aktif süre bekler. Aktif gameplay Challenge HUD, kalıcı ilerleme saklama ve Enemy AI sonrası denge kabulü açık geliştirme maddeleridir. İlk sürüm sonrası karakter ve diyalog revizyonları yol haritasında duruyor.

## Doğrulama

- Unity 6000.3.26f1 EditMode **6/6**. 300,00 ve 300,01 sn, %50 ve altı, geçersiz maksimum sağlık, beraberlik, mağlubiyet ve tekrar kazanım doğrulandı.
- Gerçek MainMenu akışında beş odaklı PlayMode senaryosunun **5/5’i geçti**. Enter ve Space ile bölüm girişi, birlikte onay, Shift’in iki yönü, Objective sırasında başlangıç kilidi, her iki devam tuşu ve maç başlangıcı kapsandı. İlk koşuda Objective yazı alanı genişletildi ve hedef okunun CanvasRenderer bağlantısı eklendi. Son görsel ve oynanış koşusu **1/1** geçti.
- Gerçek rakip HQ yok edilerek maç sonucu alındı. Üç yıldız oturum verisine yazıldı ve Campaign ekranında ilerleme **1 / 10** oldu. Maç süresi pause sırasında değişmedi. Objective sırasında sağlık, altın ve sayaç başlangıç durumunda kaldı.
- 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View’da spotlight merkezi, ok hizası, panel güvenli alanı ve yazı taşması kontrol edildi. Son koşularda beklenmeyen Campaign exception, C# derleme hatası veya shader hatası görülmedi.
- [Level Objective görüntüsü](../Art/M4_3_C_Level_Objective/01_Level_Objective_1920x1080.png) · [Güncel diyalog göstergeleri](../Art/M4_3_C_Level_Objective/02_Story_Dialogue_Updated_Controls.png) · [Diyalogdan aktif maça geçiş videosu](../Art/M4_3_C_Level_Objective/03_Campaign_Introduction.mp4)

## Manuel kabul

1. First Voyage’u açın. Diyalogda Space ve Enter’ı ayrı ayrı ve birlikte deneyin. İlk basış metni bitirmeli, sonraki basış satırı ilerletmeli.
2. Normal tamamlamadan sonra ve ayrı bir denemede Shift ile Objective’e ulaşın. Barlar kapandıktan sonra sağ HQ normal parlaklıkta, ok üzerinde ve üç panel alt ortada görünmeli.
3. Son diyalog onayını basılı tutun. Objective kendi kendine kapanmamalı. Shift’i Objective’de deneyin. Yeni Space veya Enter ile kapatın ve HUD geldikten sonra hareket ile geliri kontrol edin.
4. Uygun bir zaferden sonra Campaign haritasına dönün. Bölüm sayısı zaferi bir kez saymalı. Tekrar oynandığında kazanılan yıldızlar korunmalı.
