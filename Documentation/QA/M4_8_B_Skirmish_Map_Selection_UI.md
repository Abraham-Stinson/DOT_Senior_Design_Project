# M4.8-B — Skirmish Map Selection ve Random Map

M4.8-A Battle Type Selection manuel kabulü tamamlandı. Local PvP ve Battle vs AI, mevcut Main Menu → Skirmish rotasından yenilenen Map Selection görünümünü açıyor. Görünüm tropikal Main Menu arka planını, Pirata One başlıklarını, Nunito metinlerini, ortak Primary Menu Button ve Esc Back keycap’ini kullanıyor. Skirmish görünümünde gri wireframe yerine aynı merkezî önizleme, yan oklar, ad, sayaç ve Continue sıralaması var.

## Görsel yerleşim

| Öğe | 1920 × 1080 referansı |
| --- | --- |
| SELECT MAP | Merkez (960, 220), 640 × 132. Pirata One 96, `#19384C`. |
| Önizleme | Merkez (960, 552), 960 × 540. Dış çerçeve 976 × 556, ortak lacivert dilimli sprite. Görüntü oranı 16:9. |
| Carousel okları | Merkezler (400, 552) ve (1520, 552). Mevcut `ObjectiveTargetArrow` geometrisi, `#19384C`. |
| Harita adı | Merkez (960, 866), 600 × 58. Pirata One 44, `#19384C`. |
| Sayaç | Merkez (960, 910), 200 × 42. Nunito Bold 24, `#19384C`. |
| Continue | Merkez (960, 986), 360 × 64. Nunito ExtraBold 28, ortak lacivert, altın odak ve koyu altın basılma durumları. Varsayılan ve tek onaylanabilir seçim. |
| Random Map | Önizleme kutusunda `#1E4056` yüzey ve Pirata One 220 soru işareti, `#FFF4DE`. Çerçeve ve düğme yerinde kalıyor. |

Competitive_01 için temiz başlangıç karesi gerçek maç sahnesinden **1920 × 1080 Game View** olarak alındı. Çekim sırasında Unity test oturumunda HUD kanvasları, dünya sağlık çubukları, yerleştirme ve territory göstergeleri kapatıldı. Statik kare üç adayı, iki HQ gemisini, altın yataklarını, denizi ve mevcut arka planı içeriyor. Oynanış kamerasının sahne ayarları değiştirilmedi. Sprite tek ve mipmap’siz olarak içe aktarıldı. [Competitive_01 thumbnail asseti](../../Assets/UI/Art/Skirmish/Competitive_01_Thumbnail.png)

## Harita kaynağı ve seçim

Önceki Skirmish rotası yalnızca bir sahne adı tutuyordu ve oklar seçenek değiştirmiyordu. `05_MapSelection.prefab` içindeki `SkirmishMapSelection` bileşeni, sahne kimliği, görünen ad, sprite, seçilebilirlik ve iki çevrimdışı mod için izinleri içeren küçük bir liste kullanır. Kayıt ayrıca geçerli bir numaralı Competitive sahnesi olmalı ve Unity tarafından yüklenebilmelidir. Aynı sahnenin tekrar girilmesi havuzda ek ağırlık oluşturmaz. Gelecekte yeni bir harita için bu listeye ve Unity’nin sahne listesine gerçek kayıt eklemek yeterli.

Varsayılan **Competitive 01 — 1 / 2**, sonraki **Random Map — 2 / 2**. Random Map gerçek kayıtlardan sonra gelen bir carousel seçeneği. Bir gerçek harita bulunduğu için iki ok da görünür. A/← ve D/→ döngüsel olarak seçenek değiştirir. Bir yöne ait iki tuşa birlikte basmak tek adıma karşılık gelir. Gerçek harita yoksa sayaç 0 / 0, oklar gizli ve Continue pasif.

Space/Enter ile Continue onayı, Random Map için uygun gerçek kayıtlar arasında bir kez eşit olasılıklı seçim yapar. Çözümlenen sahne adı mevcut `BattleLaunchContext` akışına aktarılır. Kart ve hazırlık ekranlarında aynı sahne tutulur. Bu ekranlardan Escape ile dönüldüğünde carousel konumu saklanır. Map Selection’dan Escape, gelinen Local PvP veya Battle vs AI düğmesinin odağını geri verir. Eski Multiplayer host harita içeriği ortak prefabda kendi rotasında etkinleşir ve Level_01 seçimini kullanır.

## Dosyalar

- `Assets/UI/Screens/05_MapSelection.prefab`, Skirmish görünümü ve orijinal online görünümün ayrı etkinleştirilmesi.
- `Assets/UI/Runtime/SkirmishMapSelection.cs`, harita kayıtları, carousel, görünüm ve Random Map sonucu.
- `Assets/UI/Runtime/ScreenRouter.cs`, mod, odak ve Continue aktarımı. `Assets/Gameplay/Scripts/Core/BattleLaunchContext.cs`, yüklenebilir gelecekteki Competitive sahneleri için çevrimdışı doğrulama.
- `Assets/UI/Art/Skirmish/Competitive_01_Thumbnail.png` ve Unity meta dosyaları. `NavigationTests.cs` ve eski Level_01 testlerini kendi test haritasına bağlayan `OfflineMatchIntegrationTests.cs` değişikliği.
- M4.8-A kabul kaydı ve [geliştirme yol haritası](../Development_Roadmap.md).

## Odaklı doğrulama

Unity 6000.3.26f1’de **3/3 odaklı Map Selection PlayMode senaryosu** geçti. Temiz thumbnail çekimi ayrı bir Unity çalıştırmasıyla doğrulandı.

| Kontrol | Sonuç |
| --- | --- |
| Main Menu → Skirmish → Map Selection | Klavye ile iki tür açıldı. Competitive 01 ve Random Map, ad ve sayaçla birlikte değişti. İki eş yön tuşu tek geçiş yaptı. Continue, hazırlık dönüşü ve her battle type için Escape odağı doğrulandı. Main Menu’den Campaign’e dönüş kontrolü geçti. |
| Gerçek Local PvP ve Battle vs AI maçları | Her iki rotada Random Map, Competitive_01 olarak yüklendi. Mod, kart ve oyuncu yapılandırması korundu. P1 WASD ve P2 yön tuşları ayrı çalıştı. |
| Geçici harita havuzu | Test kopyasındaki Competitive_02/03 kayıtlarıyla moda özgü seçim ve gerçek haritaların ardından Random Map doğrulandı. Geçersiz, kapalı, Campaign ve legacy test kayıtları elendi. Çözüm ikinci onayda yeniden hesaplanmadı. Boş havuz Continue’ı engelledi. Online Map görünümü eski Level_01 rotasıyla açıldı. |

**1280 × 720**, **1920 × 1080** ve **2560 × 1440** yerleşimleri kontrol edildi. İlk kontrolde 32 px sayaç kutusu Nunito satır yüksekliğinin altında kaldı. Kutunun yüksekliği 42 px yapıldı ve yalnızca görünüm doğrulaması tekrarlandı. Başarılı koşularda beklenmeyen runtime exception görülmedi. Unity başlangıcında lisans erişim belirteci ve kapalı Steam uyarıları görüldü. Canlı iki bilgisayarlı Steam testi, tam regresyon ve Windows build gerçekleştirilmedi. Geçici haritalar oyuncu projesine eklenmedi.

[Competitive 01 Game View](../Art/M4_8_B_Skirmish_UI/01_Map_Selection_1920x1080.png) · [Random Map Game View](../Art/M4_8_B_Skirmish_UI/02_Random_Map_Selection_1920x1080.png)

## Manuel kabul

**Tamamlandı.** Kullanıcı manuel kabul testinde herhangi bir sorunla karşılaşmadığını bildirdi. Local PvP ve Battle vs AI rotaları Map Selection sonrasında mevcut Battle Preparation ekranını açıyor. M4.8-C, M4.12 Building Card Design kabulü sonrasına alındı. [Geliştirme yol haritası](../Development_Roadmap.md)

1. Main Menu → Skirmish → Local PvP. Competitive 01 ve 1 / 2 ile temiz harita önizlemesini kontrol edin.
2. A/D ve sol/sağ oklarla Random Map’e geçin. Soru işareti ve 2 / 2 görünür. Space ve Enter’ı birlikte kullanarak Continue’ı onaylayın.
3. Yerel hazırlıktan Escape ile geri gelin. Random Map seçimi korunmalı. Bir kez daha Escape ile Local PvP odağına dönün.
4. Battle vs AI rotasında Random Map’i onaylayın. AI hazırlığı ve maç yüklemesi Competitive_01’i kullanmalı. Rakip karar davranışı M4.13 kapsamındadır.
