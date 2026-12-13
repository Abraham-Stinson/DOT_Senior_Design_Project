# M4.5-A — Pause Menu Visual Design

Bu rapor M4.5-A görsel önizlemesini kaydeder. Güncel Campaign Pause akışı M4.5-B/C raporunda yer alır. [Oyuncu entegrasyonu](M4_5_BC_Pause_Menu_Integration_Confirmation.md)

Campaign maçında Escape, `BattleFieldHud` üzerindeki eski Resume/Leave panelini açıyor. Çevrimdışı maçın simülasyonu duruyor ve Gold Indicator ile Live Challenge Tracker dahil ortak HUD gizleniyor. Escape veya mevcut Resume eylemi maçı devam ettiriyor. Mevcut Settings ekranı ayrı menü akışında çalışıyor. `14_Pause` kaynak prefabı Main Menu’nün ayrı wireframe ekranına ait. Gerçek maçtaki Pause paneli sahne içinde tanımlı.

## Prefab ve yerleşim

Yeni [PauseMenu.prefab](../../Assets/UI/Components/PauseMenu.prefab) hiyerarşisi `PauseMenu → BackgroundDimmer` ve `PauseMenu → MenuContent → Title / ButtonGroup`. Grupta sırayla Resume, Restart, Settings, Return to Campaign ve Main Menu var. Her satır mevcut `PrimaryMenuButton` prefabının bir örneği. `MenuKitStyle` normal, seçili, basılı ve pasif görünümü sağlıyor. Önizleme açıldığında Resume tek seçili buton.

| Öğe | 1920 × 1080 referans |
| --- | --- |
| Karartma | Tam ekran `#19384C`, alfa `166/255` (yaklaşık %65). Inspector’da `BackgroundDimmer` Image rengi üzerinden ayarlanabilir. |
| PAUSED | Pirata One Regular SDF, 96 px, `#FFF4DE`, ortalı |
| Butonlar | 360 × 64 px, 14 px dikey aralık, 24 px 9-slice |
| Buton metni | Nunito ExtraBold SDF, 28 px |
| Başlık ve grup | Yerleşim alanları arasında 40 px, birleşik blok ekran ortasında |
| Görsel durumlar | Normal `#1E4056`, seçili `#F4CA70`, basılı `#C99B42`, pasif `#70838D`. Seçili ve basılı metin `#19384C`. Normal metin `#FFF4DE`. Seçili yüzey ortak 1,05× ölçeği kullanır. Butonların yerleşim alanları eşittir. |

## Entegrasyon durumu

`PauseMenuVisualPreview.cs`, yalnız Unity Editor’da duraklatılmış aktif Campaign maçında **Tools → UI → Preview Campaign Pause Menu** komutuyla prefabı aynı Canvas üzerinde açar. Eski panelin görüntüsü önizleme boyunca gizlenir. Escape gerçek maçı devam ettirir ve önizlemeyi kaldırır. Menü komutu ikinci kez seçilirse mevcut Resume odağıyla eski Pause görünümüne dönülür. Arka plandaki sahne canlı oyun kamerasından gelir ve mevcut Pause HUD görünürlüğü uygulanır.

Normal oyuncu akışında mevcut Resume, Leave ve Escape davranışları kullanılıyor. Önizlemedeki beş satır görsel durum örnekleridir. Klavye navigasyonu ve işlev bağları M4.5-B’de, Restart ve dönüş onayları M4.5-C’de ele alınacak. Settings bağlantısı sonraki entegrasyon işidir.

Değişiklikler `PauseMenu.prefab`, `PauseMenuVisualPreview.cs`, bu ikisinin `.meta` dosyaları, Editor assembly referansları ve yol haritasında. Campaign sahnesi, kamera, gameplay ve HUD scriptleri ile mevcut Main Menu prefabı aynı kaldı.

## Odaklı doğrulama

Unity 6000.3.26f1 **PlayMode 1/1 başarılı**. Test normal Main Menu → First Voyage → Versus → Story Dialogue → Objective akışından gerçek Campaign_01 maçına girdi. Dört buton durumu, Resume odağı, satır sırası, fontlar, 9-slice, kamera ayarları ve üç çözünürlükte metin ve Canvas sınırları kontrol edildi. Escape ile önizleme kaldırıldı. Bir sonraki Pause açılışında mevcut Resume, Enter ile maçı devam ettirdi. Ortak HUD görünürlüğü ve gerçek maç saatinin durup devam etmesi doğrulandı.

Beklenmeyen çalışma zamanı hatası veya C# derleme hatası görülmedi. Steam kapalı uyarısı ve Editor lisans erişim belirteci bildirimi test sonucunu etkilemedi. [1920 × 1080 Unity Game View](../Art/M4_5_A_Pause_Menu/01_Pause_Menu_1920x1080.png)

## Manuel görsel kabul

1. Main Menu sahnesinden Play Mode başlatıp Campaign → First Voyage’a girin. Diyaloğu ve Objective ekranını tamamlayın.
2. Aktif oyunda Escape ile maçı duraklatın. Unity’nin **Tools → UI → Preview Campaign Pause Menu** komutunu seçin. Game View’da `PAUSED`, varsayılan altın Resume ve kalan dört lacivert seçeneği kontrol edin.
3. 1920 × 1080, 1280 × 720 ve 2560 × 1440 boyutlarında kenar boşluklarını, arka plan karartmasını ve Return to Campaign satırını kontrol edin. Game View’a odaklanıp Escape ile devam edin. Önizleme kaybolmalı ve HUD geri gelmeli.
