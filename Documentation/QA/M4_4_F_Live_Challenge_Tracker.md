# M4.4-F — Campaign Live Challenge Tracker

First Voyage’da oyun başladığında sağ üstte **CHALLENGES** paneli açılıyor. Panel soldaki Gold Indicator ile aynı HUD kökünde ve aynı ekran boşluklarında duruyor. 1920 × 1080 referansta ölçüsü **240 × 144 px**, sağ boşluğu **22 px**, üst boşluğu **20 px**. Başlık ile altındaki Victory, Speed ve Survival satırları çalışma zamanında oluşturuluyor. Her satır mevcut Campaign yıldızını ve mücadele adını taşıyor. Speed ve Survival ayrıca sağa hizalı canlı değer gösteriyor.

| Öğe | Görünüm |
| --- | --- |
| Panel | `UI_Button_Normal`, 24 px 9-slice, `#1E4056` |
| Başlık | Pirata One Regular SDF, 26 px, `#FFF4DE` |
| Mücadele adı ve değer | Nunito ExtraBold ve Nunito Bold SDF, 19 px, uygunken `#FFF4DE` |
| Uygun olmayan satır | Soluk gri `#70838D` ve kazanılmamış yıldız |
| Yıldız | Mevcut `Campaign_Badge_Unearned` ve altın `Campaign_Badge_Earned`, 24 × 24 px |

`ScreenRouter`, First Voyage’un mevcut `CampaignChallengeRules` verisini maç bağlamına geçiriyor. `BattlePresentation` paneli yalnız mücadele tanımı taşıyan Campaign maçında kuruyor. `BattleFieldHud` mevcut maç sonucu geldiğinde son durumu panele aktarır ve diğer HUD bileşenleriyle birlikte gizler. Replay aynı bölüm tanımını ve yeni maç verisini kullanır.

- **Victory** maç devam ederken kazanılmamış görünür. Kesinleşen maç sonucu mevcut `CampaignChallengeRules.Evaluate` üzerinden yıldız verir. Bu değerlendirme Speed ve Survival yıldızlarını da belirler.
- **Speed** bölüm süre sınırından `BattleMatch.ActiveGameplaySeconds` değerini çıkarır. Görüntü bir üst saniyeye yuvarlanır ve 00:00’da kalır. 300,00 saniye hâlâ uygundur. Gerçek süre sınırı aştığında satır grileşir. Süre, fizik adımlarını sayan mevcut maç verisinden gelir.
- **Survival** `BattleMatch` üzerinden oyuncu HQ sağlığını ve maksimumunu kullanır. Yuvarlanan yüzde sunum içindir. Satır, gerçek oran minimumun altına düşerse grileşir ve sağlık toparlanınca tekrar uygun görünür. Maksimum sağlık geçersizse `—` gösterilir.

Panel Versus, Dialogue ve Objective boyunca kurulmaz. Pause sırasında ortak HUD ile birlikte gizlenir ve gerçek aktif maç süresi durur. Sonuç ekranı mevcut akışı kullanır. Yıldızlar her yeni denemede kazanılmamış görünür, oturumluk başarı kayıtları mevcut sonuç sistemiyle korunur. Dinamik TMP metni yalnız görünür saniye veya yüzde değiştiğinde yazılır.

Değiştirilen dosyalar `LiveChallengeTracker.cs` ve `.meta`, `BattlePresentation.cs`, `BattleFieldHud.cs`, `BattleLaunchContext.cs`, `CampaignChallenges.cs`, `ScreenRouter.cs`, `GameplayPresentationTheme.cs` ve `HarborPresentation.asset`. Sahne ve prefab düzenlemesi gerekmedi. Çalışma ağacında `M4_3_Final_Acceptance.md` bulunamadığı için M4.3 referansı olarak mevcut yol haritası ve M4.3-C teknik raporu kullanıldı.

## Odaklı doğrulama

- **Unity 6000.3.26f1 EditMode 6/6.** Mevcut `CampaignMatchRewardTests` paketi, süre ve sağlık sınırlarını, geçersiz maksimumu, başarısız sonucu ve tekrarlı kazanımları doğruladı.
- **PlayMode 2/2.** Gerçek Main Menu → Campaign → First Voyage akışında panelin doğru zamanda açıldığı, gerçek maç saatinin ilerlediği, Pause ile durduğu ve devam ettiği doğrulandı. HQ hasarı yüzdeyi güncelledi. Sağlık tam %50’ye döndüğünde Survival tekrar uygun göründü. Geçersiz maksimum sağlık güvenli gösterildi.
- Speed’in **300,00** saniyede uygun ve **300,01** saniyede uygunsuz olduğu doğrulandı. İki gerçek maç sonucu farklı yıldızlar verdi. Replay sayaç ve yıldızları sıfırladı, oturumluk kazanımları korudu. Sınır senaryosunda beş dakika beklemek yerine geçici test oturumunun mevcut maç saati ilgili değere taşındı.
- Competitive_01 yerel PvP’de ortak HUD görünürken Tracker açılmadı. 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View boyutlarında panel konumu, Gold Indicator boşlukları ve metin taşması kontrol edildi. Maç içi kare, test oturumunda saat ilerletildikten sonra gerçek HQ hasarıyla birlikte kaydedildi.
- Console’da beklenmeyen çalışma zamanı hatası veya exception görülmedi. Unity Editor lisans erişim belirteci bildirimi ve Steam kapalı uyarısı test sonucunu etkilemedi.

[Başlangıç Game View](../Art/M4_4_F_Live_Challenge_Tracker/01_Challenge_Tracker_Initial.png) · [Maç içi Game View](../Art/M4_4_F_Live_Challenge_Tracker/02_Challenge_Tracker_During_Gameplay.png)

## Manuel kabul

1. Main Menu → Campaign → First Voyage’a girin. Objective onayına kadar panel görünmemeli. Maç başlarken sağ üstte `05:00` ve `100%` görünmeli. Üç yıldız da kazanılmamış olmalı.
2. Escape ile duraklatın ve geri dönün. Panel HUD ile birlikte gizlenip geri gelmeli. Sayaç durduğu yerden devam etmeli.
3. Kendi HQ geminiz hasar aldığında Survival yüzdesini kontrol edin. %50’nin altındaki durum soluk görünmeli. Speed süresi bittiğinde `00:00` gösterilmeli.
4. Maç sonucunda kazanılan yıldızları kontrol edin. Retry ile yeni maçta canlı sayaç ve sağlık sıfırlanmalı. Önceki maçın yıldızları yeni denemede altın görünmemeli. Competitive_01 yerel PvP’de panel görünmemeli.
