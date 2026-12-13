# M4.4-D — Gameplay Health Bar Redesign

`CombatTarget` üzerindeki mevcut `CombatHealthBar`, arka plan, altı segment ve sağlık metnini dünya koordinatlarında göstermeye devam ediyor. Stil `GameplayPresentationTheme.cs` ile `HarborPresentation.asset` üzerinden ayarlanıyor. Mevcut Nunito ExtraBold SDF fontu kullanıldı. Sahne ve prefab değişikliği gerekmedi.

| Öğe | Değer |
| --- | --- |
| Arka plan ve segment araları | `#19384C` |
| Dolu segment | `#79D66B` |
| Boş segment | `#405563` |
| Sağlık metni | Nunito ExtraBold SDF, `#FFF4DE`, en fazla 1,65 TMP font boyutu |
| Yükseltme işareti | Mevcut altın `^` / `^^`, `#F8CF86` |
| Dış köşe yarıçapı | 0,02 yerel Unity birimi, paylaşılan 9-slice maske |

Arka plan tek bir 16 × 16 çalışma zamanı maskesi kullanıyor. Segmentler mevcut beyaz piksel geometrisinden üretiliyor. Arka plan ve segment sprite’ları göstergeler arasında paylaşılıyor. `mevcut/maksimum` biçimi ve metnin bar merkezinden 0,17 birim yukarıdaki anchor’ı korunuyor. Alt iç boşluk Nunito karakterlerini çubuktan ayırıyor. Uzun değerlerde font, mevcut bar genişliğine sığacak şekilde küçülüyor.

| Obje | Genişlik × yükseklik | Yerel offset |
| --- | --- | --- |
| Mavi ve kırmızı HQ | 1,80 × 0,12 | `(0, 0.65)` |
| Cannon Tower ve Shield Tower | 0,80 × 0,09 | `(0, 1.25)` |
| Mining Camp | 0,80 × 0,09 | `(0, 0.50)` |

Her göstergenin altı segmenti aynı ölçü, aralık ve `Clamp01(HealthNormalized × segment sayısı − segment indeksi)` hesabını kullanıyor. Kısmi segment, bu değerle boş ve dolu renk arasında geçiş yapıyor. Bölüm girişi, odak, inşaat, hasar sonrası geçici görünürlük ve imha mevcut kuralları izliyor. Territory Balloon için prefabın mevcut sağlık göstergesi ayarı kapalı. Takım ayrımı mevcut gemi ve bina görsellerinde kalıyor. Mevcut sağlık, yükseltme ve ağ verisi aynı `CombatHealth` bağlantısından okunuyor.

## Odaklı doğrulama

- **Unity 6000.3.26f1 PlayMode, 3/3 başarılı.** Main Menu üzerinden açılan First Voyage’da iki HQ, Cannon Tower ve Mining Camp göstergeleri kontrol edildi. Tam ve kısmi segmentler ile hasar metinleri gerçek sağlık olaylarıyla güncellendi. Cannon Tower Lv1–Lv3 geçişinde maksimum sağlık, kalan sağlık ve seviye işaretleri doğrulandı. İmha edilen kulenin sağlık göstergesi kaldırıldı.
- **Competitive_01 yerel PvP** iki takımın HQ sağlık ve hasar değerlerini doğruladı. Mevcut yerel PvP Shield Tower testi iki takımda Lv2 ve Lv3 yükseltmelerini ve gösterge ölçülerini doğruladı. Canlı Steam oturumu kullanılmadı.
- Campaign girişinde Versus, Dialogue ve Objective boyunca göstergeler gizliydi. Aktif maçta 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View boyutlarında metin sınırları ile sağlık çubuğu ve kule komutlarının ayrımı kontrol edildi. Gold Indicator ve contextual prompt görselleri aynı assetleri kullandı.
- Console’da beklenmeyen çalışma zamanı hatası ya da exception görülmedi. Steam kapalı uyarısı ve Editor lisans erişim belirteci bildirimi test sonucunu etkilemedi. Görsel kontroller geçici Unity test kopyasında çalıştırıldı.

[Tam sağlık, 1920 × 1080](../Art/M4_4_D_Health_Bar/01_Full_Health_Indicators.png) · [Hasar sonrası, 1920 × 1080](../Art/M4_4_D_Health_Bar/02_Damaged_Health_Indicators.png)

## Manuel kabul

1. Main Menu → Campaign → First Voyage üzerinden girin. Versus, Dialogue ve Objective boyunca sağlık göstergeleri gizli olmalı. Oyun başladığında kendi HQ geminizin yanındaki göstergeyi kontrol edin.
2. Bir Cannon Tower veya Mining Camp kurun. İnşaatta ve objeye odaklandığınızda göstergenin eski konumunda açıldığını, komutların okunaklı kaldığını kontrol edin.
3. Bir hedefe hasar verin. Metnin ve segmentlerin azaldığını gözlemleyin. Kuleyi yükseltip yeni maksimum sağlığı ve seviye işaretini kontrol edin. Bina imha edildiğinde göstergenin kaybolduğunu doğrulayın.
4. Competitive_01 yerel PvP’de iki oyuncuyla kendi gemilerinize yaklaşın. İki HQ göstergesinin aynı stile ve kendi sağlık değerlerine sahip olduğunu kontrol edin.
