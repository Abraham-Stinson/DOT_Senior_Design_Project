# M3.4-R1 — Terrain için Photoshop teknik şartları

## Kaynak ve teslim biçimi

Native, katmanlı ve düzenlenebilir Photoshop PSD teslimi. Toprak, tortul kaya, yüzey ışığı, arka çimen, ön çimen, sarmaşık ve kök, kesit dokusu ve teknik kılavuzlar ayrı gruplarda. Kılavuzları, referansları ve bütün ada silüetini yüzey texture’larına gömmeyin. Shader bütün haritalarda aynı kaplamayı dünya koordinatında örnekler.

| Teslim | Boyut ve ölçek | İçerik |
|---|---|---|
| `Terrain_SoilRock.png` | 1024 × 1024, 2,56 × 2,56 Unity birimi | Her iki eksende kesintisiz, sıcak toprak ve farklı büyüklüklerde yuvarlatılmış kaya kümeleri. Renk geçişi ve gölgeler yerel dokuya ait olmalı. Haritaya göre dikey tonlama Unity’de uygulanır. |
| `Terrain_GrassStrip.png` | 1024 × 256, yatayda 2,56 birim, dikeyde normalize doku | Yatayda kesintisiz RGB. V=0 açık, sık üst çimen. V=1 daha koyu ve seyrek sarkan uç. İki render katmanı aynı şeridi örnekler. Yeşil silüet ve katman kapsamı Unity maskesinden gelir. |
| `GrassTuft_01…04.png` | 128 × 128 RGBA, 400 PPU, normalize pivot (0,50, 0,25) | Sonraki sanat onayı için kısa, orta ve sarkan çimen parçaları. Zemine oturan kök çizgisi 32 px yukarıda. Arka kütle ve ön uçlar ayrı PSD grupları. |
| `Vine_Short`, `Vine_Long`, `Root_Short` | 400 PPU, kısa 256 × 256, uzun 512 × 512 RGBA | Pivota ek olarak iki gerçek kök ucu ayrı metadata alanları. Tek köklü görselde ikinci uç N/A. Konturlu açık/koyu yüzeyleri ayrı tutun. Geçici Unity çizgileri için mevcut endpoint koordinatlarını kullanın. |
| `Terrain_Cut.png` | 1024 × 1024, 2,56 × 2,56 birim | Her iki eksende kesintisiz koyu toprak ve açıkta kalmış kaya RGB yüzeyi. Sabit krater, opaklık maskesi veya tepede sağlam çimen çizilmez. |
| Harita başına `*_Coverage.png` | 800 × 352, 64 px/birim, sol alt yerel (0, 0) | Ayrı teknik alfa maskesi. Alfa ≥128 katı, alfa <128 boş. Aynı yerel harita kökü collider ve render için kullanılır. |

Toprak ve kesit tile’larını **Texture / Default**, sRGB, Bilinear, Repeat XY, mipmap açık olarak içe aktarın. Çimen şeridinde Repeat U, Clamp V ve diğer tile ayarları geçerlidir. Tile’ların **400 px/birim** ölçeği Unity’de `Tile World Size = 2.56` ile belirlenir. Opsiyonel çimen parçaları Sprite / Single / Full Rect, 400 PPU, sRGB, Bilinear, Clamp ve Alpha Is Transparency ile içe alınır. Authored coverage için Read/Write açık, Point, Clamp, mipmap kapalı, NPOT None, sıkıştırma kapalı. 64 px/birim simülasyon çözünürlüğüdür.

## Katman ve efekt sözleşmesi

- Level_01 maske kökü dünya `(-6.25, -4.2, 0)`. Toprak ve arka çimen aynı SpriteRenderer içinde order **0**. Test sarmaşıkları ve temas gölgesi **1**, eğim takozu **2**, ön çimen **24**. Ön çimen programatik olarak kök ve yüzey bandıyla sınırlı. Top, düğüm ve yapı üstleri için üst üste binme kontrolü gerçek oyun ölçeğinde yapılır.
- Runtime yüzey texture’ı lineer RGBA32. R özgün çimen köküne göre işaretli düşey derinlik, G gerçekten silinen hücreye yakınlık, B özgün kökün güncel geçerliliği, A güncel katılık. Yükseklik tonlaması shader UV’sinden gelir. Photoshop çıktısı runtime veri kanallarını üretmez.
- Terrain görünümünde varsayılan çimen kalınlığı **0,26**, üst uç yüksekliği **0,085**, sarkma **0,12** ve ön katman kapsamı **0,82**. Hasar bandı **0,28** birim. Taban ahşabı rengi, temas gölgesi opaklığı, kaya desen ölçeği ve Gold Deposit görsel gömme derinliği aynı Inspector’da. Gömme sadece mevcut cevher görsel çocuğuna uygulanır.
- Ön çimen zaten toprak üstünde görünür. Kaya yuvası ve bina tabanlarında alt %5–10 görsel örtüşme başlangıç hedefidir. Köksüz çimen, kopan dekor ve kazılmış toprak görseli render edilmez. Sarmaşık uçlarını terrain yerel katı maskesine yerleştirin ve kesik sonrasında görünmezliği sınayın.
- Teslim metadata’sında çözünürlük, renk uzayı, tekrar eksenleri, birim ölçeği, katman sırası, pivotlar, kök uçları ve görünür alfa sınırları kaydedilir. Uygulanmayan alanlar `N/A`.
