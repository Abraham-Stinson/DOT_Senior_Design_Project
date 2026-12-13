# M4.4-B — Gold Indicator

Gameplay sırasında oluşturulan mevcut Wallet, Main Menu’nün lacivert **UI_Button_Normal** sprite’ını beyaz tint ile kullanıyor. Ana yüzey **#1E4056** ve sprite’ın dört yanındaki **24 px 9-slice** korunuyor. Mevcut **WalletPurse** ikonu 36 × 36 px alan içinde orantılı. Takım kimliği mevcut ince renk şeridiyle gösteriliyor.

| Öğe | 1920 × 1080 referans |
| --- | --- |
| Panel | Mevcut 151 × 62 px |
| Anchor ve pivot | Sol üst (0, 1), konum (+22, −20) px |
| Local PvP ikinci gösterge | Sağ üst (1, 1), konum (−22, −20) px |
| Bakiye | Nunito ExtraBold, en fazla 28 px, #FFF4DE |
| Üretim | Nunito Bold, en fazla 16 px, #8DDFE5 |

İki metin aynı sağ kenara hizalanıyor. Otomatik font boyutu uzun değerleri mevcut alan içine sığdırıyor. Bakiye tamsayı olarak biçimleniyor. Üretim mevcut **+…/min** biçimini ve yenileme aralığını koruyor.

Değişiklikler ortak runtime bileşeni **BattlePresentation.cs**, **GameplayPresentationTheme.cs** ve **HarborPresentation.asset** ile sınırlı. Wallet için sahne ya da prefab değişikliği gerekmiyor. Bakiye ve üretim mevcut GoldEconomy sorgularını, takım seçimini ve satın alma sonrası güncellemeyi kullanıyor. Campaign başlangıç kapısı HUD’u Versus, Dialogue ve Objective boyunca gizli tutuyor. Aktif maç açıldığında mevcut sunum bağlanıyor. Skirmish ve Multiplayer’ın ortak BattlePresentation yolu aynı Wallet stilini alıyor.

## Odaklı doğrulama

- **Campaign PlayMode, 1/1 başarılı.** Main Menu → Campaign → First Voyage → Versus → Story Dialogue → Objective → Active Gameplay akışı gerçek sahnelerle doğrulandı. Wallet ilk üç giriş aşamasında gizliydi ve Objective onayı sonrası açıldı. Gerçek satın alma kesintisi bakiyeye yansıdı. Mining Camp üretime geçtiğinde gösterge **+60/min** değerinden **+120/min** değerine çıktı.
- **Yerleşim.** Game View’da 1920 × 1080, 1280 × 720 ve 2560 × 1440 ölçülerinde anchor, ölçek ve metin sınırları kontrol edildi. İlk ölçümdeki metin çakışması satır aralığı ayarlanarak giderildi. İki ölçekleme kontrolünde oturumluk on basamaklı bakiye kırpılmadan ve tam değerle görüntülendi. [1920 × 1080 Unity Game View görüntüsü](../Art/M4_4_B_Gold_Indicator/01_Gold_Indicator.png)
- **Competitive_01 yerel PvP, 1/1 başarılı.** Mevcut sahne açılışı testi iki takımın başlangıç bakiyesini ve üretimini doğruladı. Steam oturumu bu doğrulamada kullanılmadı.
- **Console.** Beklenmeyen oyun zamanı hatası veya exception görülmedi. Steam kapalı uyarısı ve Unity Editor başlangıcında lisans erişim belirteci uyarısı kaydedildi. Editor lisansı doğruladı ve test tamamlandı.

## Manuel kabul

1. Main Menu → Campaign → First Voyage üzerinden girin. Objective onayına kadar Gold Indicator görünmemeli.
2. Savaş başlayınca sol üstte kese, krem bakiye ve camgöbeği **+60/min** görünmeli.
3. Bir bina satın alın ve bakiye düşüşünü kontrol edin. Mining Camp üretime geçtiğinde üretim **+120/min** olmalı.
