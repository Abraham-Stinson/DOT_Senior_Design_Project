# REV-004-A — Başlık fontu karşılaştırması

Dört font gerçek Unity Game View ekranlarında karşılaştırıldı. Pirata One, oyunun mevcut başlık fontu olarak duruyor. Aday fontlar ve önizleme aracı Editor klasöründe. Sonraki aşamada kullanılacak fontu kullanıcı seçecek.

## Kaynaklar ve TMP assetleri

| Aday | Kaynak ve font yüzü | TMP asseti |
| --- | --- | --- |
| A — Pirata One Regular | Projedeki orijinal TTF ve SIL Open Font License 1.1. [Google Fonts](https://github.com/google/fonts/tree/main/ofl/pirataone) | Mevcut `PirataOne-Regular SDF.asset` |
| B — Lilita One Regular | Resmî Google Fonts Regular TTF ve SIL OFL 1.1. [Google Fonts](https://github.com/google/fonts/tree/main/ofl/lilitaone) | `LilitaOne-Regular SDF.asset` |
| C — Fredoka Bold | Resmî değişken TTF’den `wght=700` ve `wdth=100` ile çıkarılmış statik Bold. Unity yüz adı **Bold**, TTF ağırlık sınıfı **700**. SIL OFL 1.1. [Google Fonts](https://github.com/google/fonts/tree/main/ofl/fredoka) | `Fredoka-Bold SDF.asset` |
| D — Patua One Regular | Resmî Google Fonts Regular TTF ve SIL OFL 1.1. [Google Fonts](https://github.com/google/fonts/tree/main/ofl/patuaone) | `PatuaOne-Regular SDF.asset` |

Üç adayın TTF dosyaları, lisansları ve statik 1024 × 1024 TMP SDF atlasları `Assets/UI/Editor/TypographyComparison` altında. Atlaslar Unity 6000.3.26f1’de hazırlandı. Yazdırılabilir ASCII karakterleri, İngilizce başlıklar, rakamlar ve temel noktalama kapsama dahil. Test başlıkları doğrudan ilgili atlasın glifleriyle çizildi. Fredoka için sentetik kalınlaştırma uygulanmadı.

## Pirata One envanteri

Ölçüler prefab ya da runtime referans birimleridir. Tablodaki bütün kullanımlar normal font stilinde ve **0** karakter aralığında. TMP yatay hizası ortalı. Dikeyde **Middle** ve **Midline** değerleri mevcut seri değerlerden okunmuştur.

| Dosya ve bileşen | Başlık veya kullanım | Boyut | Hizalama | RectTransform |
| --- | --- | ---: | --- | --- |
| `Screens/02_MainMenu.prefab`, Game Title | UNTITLED PIRATE GAME | 124 | Orta / Midline | 1480 × 170 |
| `Screens/03_CampaignMap.prefab`, CampaignHeader | CAMPAIGN | 83 | Orta / Midline | 440 × 120 |
| `Components/CampaignLevelPanel.prefab`, Level Title | FIRST VOYAGE ve bölüm adları | 53 | Orta / Midline | 306 × 75 |
| `Components/BattleIntroduction.prefab`, VersusText | VS | 150 | Orta / Middle | 280 × 200 |
| `Components/LevelObjectiveOverlay.prefab`, Objective | DESTROY THE ENEMY SHIP! | 64 | Orta / Middle | 1080 × 104 |
| `Components/TutorialHUD.prefab`, Title | TUTORIAL | 32 | Orta / Midline | 472 × 52 |
| `LiveChallengeTracker.Build`, Title ve `Resources/HarborPresentation.asset` içindeki `challengeTitleFont` | CHALLENGES | 26 | Orta / Midline | 208 × 42 |
| `Components/PauseMenu.prefab`, Title | PAUSED | 96 | Orta / Midline | 460 × 144 |
| `Components/ConfirmationDialog.prefab`, Title | Restart, Campaign ve Main Menu onay soruları | 48, otomatik 32–48 | Orta / Midline | 524 × 72 |
| `Components/BattleResultOverlay.prefab`, ResultTitle | VICTORY / DEFEAT | 112 | Orta / Midline | 620 × 164 |

Sahne, prefab, kaynak TTF GUID’si, SDF ve materyal GUID’si, ScriptableObject ve çalışma zamanı başlık oluşturma kodu tarandı. Sahne başlıkları ilgili prefabları kullanıyor. Pirata One TTF, mevcut statik SDF’nin kaynak dosyası. SDF’nin fallback listesi boş. Addressables ve fallback yapılandırmalarında bağımsız Pirata One referansı bulunmadı. Karşılaştırılan ekranlarda arka plan ve thumbnail görselleri metinden ayrı. Oyuncuya gösterilen bu başlıkların görsele gömülü bir kopyası tespit edilmedi. Eski referans ekran görüntüleri değişim envanterine dahil edilmedi.

## Ekranlar

Her pano dört ayrı 1920 × 1080 Unity karesini doğal çözünürlükte içerir. Sıra sol üstten Pirata One, Lilita One, Fredoka Bold ve Patua One. Karşılaştırma başlıkları karelerin dışındadır.

| Ekran | Game View panosu |
| --- | --- |
| Main Menu | [01 — Main Menu](../Art/REV_004_A_Typography_Comparison/01_Main_Menu_Comparison.png) |
| Campaign World Map | [02 — Campaign World Map](../Art/REV_004_A_Typography_Comparison/02_Campaign_World_Map_Comparison.png) |
| Versus Introduction | [03 — Versus](../Art/REV_004_A_Typography_Comparison/03_Versus_Comparison.png) |
| Level Objective | [04 — Level Objective](../Art/REV_004_A_Typography_Comparison/04_Level_Objective_Comparison.png) |
| Tutorial ve Live Challenge Tracker | [05 — Gameplay HUD](../Art/REV_004_A_Typography_Comparison/05_Gameplay_HUD_Comparison.png) |
| Pause Menu | [06 — Pause Menu](../Art/REV_004_A_Typography_Comparison/06_Pause_Menu_Comparison.png) |
| Victory | [07 — Victory](../Art/REV_004_A_Typography_Comparison/07_Victory_Comparison.png) |
| Defeat | [08 — Defeat](../Art/REV_004_A_Typography_Comparison/08_Defeat_Comparison.png) |

Oyuncu akışı Main Menu’den gerçek First Voyage sahnesine ilerledi. Versus, Objective ve HUD karelerinde mevcut yerleşim kullanıldı. Sonuç kareleri gerçek maç sonu sahnesi üzerinde mevcut Editor sonuç önizlemesiyle alındı. Her dört karede aynı örnek sonuç kullanıldı. Victory önizlemesi **03:42, %38 HP ve iki yıldız**, Defeat önizlemesi **06:14, %0 HP ve sıfır yıldız** gösteriyor. Önizlemenin kesin maç sonucunu veya Campaign ilerleme kaydını değiştirmediği doğrulandı.

## Görsel değerlendirme

| Aday | Avantaj | Dezavantaj |
| --- | --- | --- |
| Pirata One | Dar karakterlerle özellikle bölüm kartına rahat sığıyor. Kısa VS ve sonuç başlıklarında belirgin korsan kimliği var. | 26–32 birimlik HUD başlıklarında gotik detaylar harfleri ayırt etmeyi yavaşlatıyor. Nunito ile belirgin biçim farkı var. |
| Lilita One | Kalın, kompakt siluet cartoon sahneye uyuyor. VS ve sonuç başlıkları güçlü. Küçük HUD başlıkları okunaklı ve Nunito gövde metninden açıkça ayrılıyor. | Sık harf araları ve yoğun ağırlık uzun tümü büyük harfli başlıklarda daha baskın. Dar bölüm kartında boyut ayarı gerekiyor. |
| Fredoka Bold | Yuvarlak uçlar ve açık harf boşlukları HUD’da okunaklı. Nunito ile doğal bir uyum sağlıyor. | Üç aday arasında First Voyage kartında en fazla küçültme gerektiren font. Yuvarlak karakteri Nunito’ya yaklaştığından başlık hiyerarşisi daha yumuşak. |
| Patua One | Kalın serifler klasik bir kimlik veriyor. Büyük başlıklarda karakterli ve dengeli. First Voyage kartındaki genişliği Lilita’ya yakın. | Küçük başlıklarda serifler, Lilita ve Fredoka’ya göre daha fazla ayrıntı taşıyor. Cartoon çizgisine daha klasik bir vurgu katıyor. |

**Öneri B — Lilita One.** Büyük başlıkların ağırlığını korurken HUD’da kolay okunuyor ve Nunito açıklamalarından belirgin biçimde ayrılıyor. Daha yumuşak bir tasarım dili tercih edilirse Fredoka Bold, daha klasik bir başlık için Patua One karşılaştırmada hazır.

## Editor önizlemesi ve geri dönüş

1. Unity’de MainMenu sahnesini açıp Play Mode’a girin. **Tools → UI → Preview Typography** altında A–D fontlarından birini seçin.
2. Campaign, First Voyage, Pause ve maç sonucu ekranlarında aynı menüden adayları değiştirin. Aday seçimi, Play Mode’da sahne geçişiyle oluşturulan Pirata One başlıklarına da uygulanır.
3. **Pirata One** veya **Restore Original** ile orijinal font ve materyale dönün. Önizleme kaynaklı ölçü ayarları geri alınır. Play Mode kapanınca önizleme temizlenir.

Aracın değiştirdiği başlıklar Pirata One SDF referansına göre seçilir. Nunito, renkler, RectTransform, karakter aralığı ve hizalama kendi mevcut değerlerini kullanır. Confirmation Dialog mevcut otomatik boyutlandırmasını kullanır. Aday fontlar Editor klasöründedir ve çalışma zamanı sahne/prefab referansı eklenmedi.

## Ölçüler ve teknik doğrulama

**FIRST VOYAGE** dışında panolardaki başlıklar mevcut boyutlarıyla çizildi. İlk karşılaştırmada daha geniş adaylar 306 birimlik başlık kutusuna sığsa bile thumbnail kenarına çok yaklaştı. Önizleme, bölüm başlığında yatay güvenli alan için toplam 24 referans birimi ayırıyor. RectTransform, başlık hizası ve kart düzeni korunuyor.

| FIRST VOYAGE | Pirata One | Lilita One | Fredoka Bold | Patua One |
| --- | ---: | ---: | ---: | ---: |
| Kullanılan boyut | 53 | 43 | 40 | 43 |
| Ölçülen TMP genişliği | 238,4 | 277,5 | 279,7 | 278,3 |

Unity’de **2/2 odaklı PlayMode senaryosu** geçti. İlk senaryo sekiz ekranı ve dört fontu gerçek 1920 × 1080 Game View’da kaydetti. İkinci senaryo güncellenen bölüm kartını, yeni sahnede oluşturulan başlığa adayın kendiliğinden uygulanmasını, Confirmation Dialog’u ve geri yüklemeyi doğruladı. **1280 × 720** ve **2560 × 1440** kontrollerinde First Voyage, Objective, Tutorial ve Challenges başlıklarında taşma saptanmadı. Başlık rengi, yazı aralığı ve RectTransform ile Nunito font referansları testte karşılaştırıldı. Restore Original sonrasında başlıkların orijinal fontu, materyali ve ölçüsü eşleşti. Oyun sahnesi ve prefab dosyalarında değişiklik yok.

Başarılı koşularda beklenmeyen oyun zamanı exception’ı veya eksik glif uyarısı görülmedi. Unity lisans istemcisi erişim belirteci uyarısı verdi ve mevcut lisansla testleri tamamladı. Steam test oturumunda kapalıydı. Windows build ve tam regresyon çalıştırılmadı. Envanterdeki Confirmation Dialog için yerleşim ölçümü yapıldı. Teslim panoları istenen sekiz ekranla sınırlı.
