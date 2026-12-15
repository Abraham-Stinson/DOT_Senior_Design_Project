# M4.6-A — Victory & Defeat Visual Design

Mevcut `BattleMatch` HQ imhasından sonra maç sonucunu kesinleştirir ve simülasyonu durdurur. `ScreenRouter` mevcut Victory, Defeat ve Draw sunum akışını yönetir. Campaign challenge evaluator ve oturumluk ilerleme kayıtları kesin maç sonucunu kullanır. M4.3 kapanış raporu çalışma ağacında bulunmadığından M4.3-C Challenge teknik raporu ve yol haritası esas alındı.

## Ortak görsel prefab

[BattleResultOverlay.prefab](../../Assets/UI/Components/BattleResultOverlay.prefab) altında `BackgroundDimmer` ve `ResultContent` bulunur. `ResultContent`, `ResultTitle`, `StarGroup`, `ChallengeResultsPanel` ve `ButtonGroup` içerir. Victory, Speed ve Survival yıldızları bağımsız RectTransform’lara sahiptir. Victory ve Defeat aynı prefab ve yerleşimi kullanır. `BattleResultOverlay.cs` gösterilecek başlığı, renkleri, yıldız bitlerini, süreyi, HQ oranını ve görünür butonları sunar. Sonuç ve challenge değerlendirmesi mevcut sistemde kalır.

| Öğe | 1920 × 1080 referans |
| --- | --- |
| Karartma | Tam ekran Image, `#19384C`, yaklaşık %65. Inspector’da Image alfa değeri düzenlenebilir. |
| Başlık | Pirata One Regular SDF, 112 px. Victory `#F4CA70`, Defeat `#E87878`. |
| Campaign yıldızları | Mevcut earned/unearned sprite’ları, 100 × 100 px ve 24 px aralık. Sıra Victory, Speed, Survival. |
| Mücadele paneli | Ortak `UI_Button_Normal` 9-slice, `#1E4056`, 460 × 132 px. Nunito ExtraBold adlar ve Nunito Bold değerler en fazla 24 px. |
| Metin renkleri | Krem `#FFF4DE`, kazanılan değerlerde altın `#F4CA70`. Pasif bilgide lacivert zemin için daha açık gri `#ADC0CC`. `Completed`, `Failed`, `Earned` ve `Missed` ifadeleri durumu metinle de gösterir. |
| Menü | Replay, Return to Campaign, Main Menu. Ortak Primary Menu Button, 360 × 64 px, 14 px aralık, Nunito ExtraBold 28 px. Önizlemede Replay altın odak görünümü alır. |

Speed değeri toplam aktif süreyi `MM:SS`, Survival değeri sağlanan HQ oranını `NN% HP` biçiminde gösterir. Victory ve Survival kazanıldığında ortadaki Speed yıldızı boş kalır. Defeat üç boş yıldız gösterir ve sunulan HQ sağlık değeri görünür kalır. İleride mücadele alanları ve menü seçenekleri ayrı ayrı gizlenebilir.

## Önizleme kapsamı

`BattleResultVisualPreview.cs`, geçici bir Unity Editor görünümüdür. Tamamlanmış gerçek Campaign maçında mevcut sonuç görünümünü geçici olarak gizler ve aynı aktif kamera sahnesine ortak prefabı yerleştirir. Mevcut maç sonucu, challenge koşulları, oturum ilerlemesi ve kamera korunur. Aktif gameplay HUD’u maç sonunda mevcut yoluyla kapanır. Önizleme komutu maç sonucu veya ödül üretmez.

Victory örneği Victory ve Speed yıldızlarını, **03:42** ve **38% HP** değerlerini gösterir. Defeat örneği **06:14** ve **0% HP** gösterir. Bunlar görsel örneklerdir. First Voyage’un geçici 300 saniye ve %50 sağlık kuralları mevcut bölüm verisinde kalır. Yeni prefabın butonları görsel örneklerdir. Normal oyuncu akışında mevcut sonuç ekranının çalışan komutları kullanılmaya devam eder. Gerçek veri, klavye ve yeni menü eylemleri M4.6-C’de, açılış ve yıldız animasyonları M4.6-B’de ele alınacak.

Yeni dosyalar `BattleResultOverlay.prefab`, `BattleResultOverlay.cs`, `BattleResultVisualPreview.cs` ve `.meta` dosyalarıdır. Editor assembly referansları ve yol haritası güncellendi.

## Odaklı doğrulama

- Grafik etkin Unity PlayMode’da **2/2** senaryo geçti. Main Menu üzerinden First Voyage açıldı ve mevcut HQ hasarı akışıyla gerçek Victory ve Defeat sonuçları üretildi. Zafer sahnesi, maç sırasında yerleştirilen binaları ve top atışının oluşturduğu arazi hasarını içeriyordu.
- Her iki önizlemede 1920 × 1080 Game View görüntüsü alındı. 1280 × 720 ve 2560 × 1440 çözünürlüklerde Canvas sınırları ve TMP taşması kontrol edildi. Dört Victory yıldız kombinasyonu, üç boş Defeat yıldızı ve sıfırdan farklı Defeat sağlık değeri sınandı.
- Kamera kadrajı sabit kaldı, aktif gameplay HUD’u görünmedi. Önizlemeyi açıp kapatma işlemi ek sonuç üretmedi veya oturum kayıtlarını değiştirmedi. Mevcut sonuç ekranının Continue komutu Campaign haritasına döndü.
- Beklenmeyen runtime exception veya Battle Result hatası **0**. Çevrimdışı doğrulamada Steam başlatma uyarısı kaydedildi.

[Victory Game View](../Art/M4_6_A_Battle_Result/01_Victory_1920x1080.png) · [Defeat Game View](../Art/M4_6_A_Battle_Result/02_Defeat_1920x1080.png)

## Manuel görsel kabul

1. Unity PlayMode’da Main Menu → Campaign → First Voyage üzerinden normal maça girin ve maç sonuna ulaşın. `Tools → UI → Preview Campaign Victory` veya `Preview Campaign Defeat` komutuyla tasarımı görüntüleyin.
2. Game View’da başlığı, üç yıldızın sabit sırasını, üç mücadele değerini ve Replay odağını kontrol edin. İki komut aynı tamamlanmış sahne üzerinde tasarımlar arasında geçiş yapabilir.
3. `Tools → UI → Close Campaign Result Preview` ile mevcut sonuç ekranına dönün ve mevcut menü seçeneğiyle devam edin.
