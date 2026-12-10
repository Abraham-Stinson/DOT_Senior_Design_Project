# M3.5-C — Campaign_01 arazi ve altın yatağı entegrasyonu

10 Aralık 2026 · Campaign_01 nihai manuel kabulü geçti. [Kapanış kaydı](../QA/M3_5_C_Campaign_01_Final_Acceptance.md)

Unity 6000.3.26f1 · 9 Aralık 2026

## Sahne ve import

| Ada | Terrain ID | Sol alt dünya orijini (X, Y, Z) | Dünya ölçüsü | Artwork / fizik maskesi |
|---|---:|---|---|---|
| Island_01 · Başlangıç | 11 | (−6.625, −5.1875, 0) | 3.75 × 4.25 | 720 × 816 / 240 × 272 |
| Island_02 · Kademeli ana ada | 12 | (−1.953125, −5.1875, 0) | 8.50 × 6.00 | 1632 × 1152 / 544 × 384 |
| Island_03 · Yüzen ada | 13 | (1.515625, 0.78125, 0) | 2.125 × 1.1875 | 408 × 228 / 136 × 76 |

Üç adanın Body, BackVegetation, FrontVegetation ve CollisionMask PNG’leri ile üç R1 cevher PNG’si kaynakla SHA-256 düzeyinde eşleşiyor. Artwork 192 px/birim, fizik maskeleri 64 PPU. Birim ölçekli kökler sol alt orijini kullanıyor. Her adanın kendi runtime maskesi, collider’ı ve topology’si var. Ortak terrain materyali Back −1, Body 0, Front +24 sırasını kullanıyor.

Island_03, mockup’a göre 0,625 birim aşağı ve 0,328125 birim sağa alındı. Üst düzlük mevcut X = 3 kara yerleştirme sütununa denk geliyor. Gemi kökleri (±8.2, −3.4), su çizgisi Y = −3.4 ve kamera 20 × 11.25 birim, ortografik 5.625. Cevher kökleri (−3.60417, −2.515625) ve (0.40104, −0.828125). Campaign menüsü `Campaign_01`’i açıyor. Skirmish ve online menüleri `Level_01`’i kullanıyor. İki pilotu aynı anda denemek için Editor’da `Campaign_01` doğrudan açılabilir.

## Gold Deposit R1

Ortak `GoldDeposits.prefab`, 400 PPU R1 sprite’ını (0, 0.13, 0) ofseti ve (0.5, 0.395833) normalize pivotuyla kullanıyor. Opak görsel ölçü 0.6075 × 0.3375 birim. Fiziksel kaynak temas noktası ve 0.38 birimlik destek tabanı korunuyor.

| Efekt | Varsayılan Inspector ayarları |
|---|---|
| Glow | **2,60 sn** döngü, **%38–64** opaklık, **0,97–1,10×** ölçek, sıralama **7**. |
| Sparkle | **2,25 sn** aralıkta **0,68 sn** görünür, en çok **%88** opaklık ve **0,78×** ölçek, sıralama **9**. Tek yıldız iki yanda sırayla görünür. |

Efektler cevher görselinin ve mevcut konum interpolasyonunun altında çalışıyor. Hâkimiyet değişimi efektleri kapatmıyor. Kamp sahipliği cevherle birlikte efektleri gizliyor. Satış veya yıkım sonrası tekrar açılıyor.

## Değişiklikler ve doğrulama

- **Sahne ve assetler** · `Campaign_01.unity`, üç `TerrainArtworkDefinition`, ortak terrain materyali ve `GoldDeposits.prefab`.
- **Kod** · `GoldDepositEffects.cs`, `GoldDeposit.cs`, `WorldFeedback.cs` ve Campaign sahne seçimi için `ScreenRouter.cs`, `BattleLaunchContext.cs`, `BattleSessionBootstrap.cs`. Campaign_01 mevcut sahne listelerine eklendi.
- **Odaklı Unity PlayMode** · **12/12 geçti.** MainMenu’dan Campaign açılışı, iki takımın gemiden ayrılışı, balon zinciri, Mining Camp üretimi, yüzen adada Cannon ve sağ terasta Shield doğrulandı. Gerçek Lv3 atışı Island_01’den 2.242 hücre kaldırdı. Diğer iki maskenin özeti ve revizyonu korundu. Cevher aynı adada yeniden oturdu ve kapsama genişletilince kamp kurulabildi. Ayrı kontrollü kesiklerde aynı adada iniş, hasarlı yüzeye yeni kurulum ve başka adaya düşen yapının yıkımı doğrulandı. İki takımlı senaryo ekran görüntüsü yardımcı kodu çıkarıldıktan sonra tekrar **1/1** geçti. [Test XML’i](../../.utmp/M35C_AcceptancePlayMode.xml) · [İki takım kontrolü](../../.utmp/M35C_Route.xml)

İlk oynanış koşusunda sahneye yazılan üç artwork referansı boş kaldığı için geçici maske devreye girdi. `TerrainArtworkDefinition` bağlantıları düzeltilince testler 240 × 272, 544 × 384 ve 136 × 76 gerçek maskeleri doğruladı. Batı cevheri atıştan sonra başlangıç hâkimiyeti dışına düştü. (−3, −2) hava düğümündeki ek balonla kurulum açıldı. REV-001 ve REV-002, [mevcut backlog’da](../QA/M3_4_Required_Revisions.md) açık.

### 1920 × 1080 Unity savaş kamerası

- [Genel kadraj](M3_5_C_Campaign_01_Gameplay/01_Campaign_Overview_1920x1080.png) · [Yüzen adaya erişim](M3_5_C_Campaign_01_Gameplay/03_Reachable_Islands_1920x1080.png)
- [Maden düğümü](M3_5_C_Campaign_01_Gameplay/02_Gold_Node_1920x1080.png) · [Glow ve Sparkle](M3_5_C_Campaign_01_Gameplay/06_Glow_And_Sparkle_1920x1080.png)
- [Cannon krateri](M3_5_C_Campaign_01_Gameplay/04_After_Cannon_Impact_1920x1080.png) · [Yer değiştiren cevherin düğümü](M3_5_C_Campaign_01_Gameplay/05_Relocated_Gold_Node_1920x1080.png)

## Manuel kabul

1. MainMenu → Campaign → ilk görevden 1920 × 1080 Game View açın. Üç ada, gemilerin açıklığı, filikaların istasyondaki başlangıcı ve yüzen adanın yüksekliğini kontrol edin.
2. Batıda (−7, −2) ve (−5, −1) civarında balonlarla ilk cevhere ulaşın ve Mining Camp kurun. Halo ve yıldız kamp kurulunca kapanmalı, satış veya yıkımda geri gelmeli. Düğüm işaretinin cevher ile parıltıdan ayırt edilebildiğini kontrol edin.
3. Yeterli genişlikteki teraslarda Cannon ve Shield, yüzen adada X = 3 sütununda kara yapısı deneyin. Shield kartı kilitliyse **Tools → Gameplay → Unlock All Implemented Cards** ile Editor erişimini açın. Campaign_01’i Editor’da doğrudan açarak Red’in doğu yaklaşımını deneyin.
4. Gerçek atışla bir adayı kesin. Yıkımın yalnızca vurulan adaya uygulanmasını, serbest cevherin hareketini ve destek kaybeden yapının inişini gözleyin.
