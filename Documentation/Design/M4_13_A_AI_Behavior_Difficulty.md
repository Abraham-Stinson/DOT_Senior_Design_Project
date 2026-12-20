# M4.13-A — Enemy AI davranışları, nişan ve zorluk profilleri

## Stratejik hedefler ve bütçe

Hedef kimliği, takım, kullanılabilir kart veya kule, maliyet, erişim, legal placement ve canlı gameplay izni önkoşuldur. Kalan adaylar **hedef ihtiyacı × profil ağırlığı + beklenen fayda − hareket/maliyet/tehdit yükü − tekrar hatası** ile sıralanır. Puan bileşenleri 0–1 aralığında karşılaştırılır. İlk prototipte aktif görevi değiştirmek için yeni adayın yaklaşık %15 üstün olması önerilir. Yetki, kargo, hedef veya destek kaybı bu eşiği beklemez. Sayılar M4.14 öncesi taslaktır.

| Hedef | Önceliği artıran koşul | Harcama ve iptal kuralı |
| --- | --- | --- |
| Altın üretimini artır | Çalışan maden az veya yok ve erişilebilir bir yatak var | Mevcut inşa ve ilk ödeme gecikmesini hesaba kat. Dolu, çöken veya erişilemeyen yatağı ele. |
| Territory genişlet ve yeni yatağa ulaş | Yeni bir yasal kapsam cevher, zemin veya uygun atış hattı açıyor | En çok iki düğüm ilerisi tahmin edilir. Önceki balon tamamlanıp kapsam oluşmadan sonraki satın alım yapılmaz. |
| Cannon Tower kur | İşlevsel top yok veya mevcut topların ateş hattı yetersiz | Gerçek katalog bedeli ve yasal support aranır. Satın alma öncesi ateş hattının ucuz ön taraması yapılır. |
| Rakip yapıya saldır | Yakın tehdit topu, çalışan maden, yönlü kalkan veya kritik balon erişilebilir | Hedef tipine göre ekonomi, hasar veya kapsam etkisini puanla. Hazır olmayan kule için başka eylem ya da hazır kule seç. |
| Rakip HQ'yu yok et | Geçerli atış hattı, az kalan sağlık veya yüksek doğrudan hasar olasılığı | Dost destek riski yüksekse başka atış hattı veya hedef seç. |
| Kendi HQ'sunu koru ve Shield Tower kur | Gözlenen mermi hattı, düşman ateş yönü veya hassas HQ sağlığı | Shield yalnız gerçek destede varsa kullanılır. Diğer seçenekler top, yerleşim ve konum önceliğidir. Aktif savunmayı gereksiz tekrar açma. |
| Mevcut binaları yükselt | Yapı çalışıyor, desteği kararlı ve seviye kazancı yeni binadan değerli | Gerçek upgrade bedeli ve tamamlanma zorunlu. Rezerv ilk topu ve acil savunmayı engellememeli. |
| Hasarlı veya erişilemeyen hedefe uyum | Topology revizyonu, değişen cevher, düşen yapı, işgal veya odak kaybı | Önce aynı kargoyla alternatif. Geçerli aday kalmadığında mevcut Cancel. Satış için kendi territory zincirine ve savunmaya etkisini değerlendir. |

Bütçe, yürütülen eylemin maliyeti ve sonraki zorunlu eylem için bir planlama payıdır. İlk top eksikse 45 G rezerv öncelik verir. 100 G başlangıç, iki balon (40), bir kamp (15) ve bir top (45) toplamını karşılayabilir. Geçerli yerleşim ayrıca doğrulanır. Gerçek bakiye her işlemden önce yeniden okunur. Ayrılmış bütçe altını değiştirmez. Altın yalnız mevcut satın alma, üretim, iptal, satış ve upgrade yollarından değişir.

Kargo öncesinde en az bir yasal ve erişilebilir aday aranır. Sonuç gözlenmeden ikinci onay gönderilmez. İptal edilen kart/bölge/revizyon üçlüsü için ilk testte 5 aktif saniye geri çekilme uygulanır, art arda hata süreyi artırır. Dünya revizyonu değişirse daha erken sorgulanabilir. Altın yetersizliğinde `GoldChanged` veya karar aralığı beklenir. Her görevde tek kargo ve tek geçerli harcama bulunur.

```mermaid
flowchart TD
    A["Aktif maç ve geçerli pilot"] --> B["Aday hedeflere önkoşul uygula"]
    B --> C{"Geçerli hedef var mı?"}
    C -- "Hayır" --> D["Olay veya karar aralığı bekle"]
    C -- "Evet" --> E["Fayda, risk, maliyet ve profil puanı"]
    E --> F["Tek görev ve bütçe ayır"]
    F --> G{"Yetkili eylem sonucu"}
    G -- "Başarı" --> B
    G -- "Geçici ret" --> I["Bir güncel alternatif sorgula"]
    G -- "Kalıcı ret" --> J["Cancel ve hedefi beklet"]
    I --> G
    J --> D
    D --> A
```

## Cannon Tower tahmini

| Kaynak | Mevcut fizik ve sınırlar |
| --- | --- |
| `CannonTower` | Aim girdisi [-1,1] ve mevcut ramp ile 2B `normalizedAim` vektörünü değiştirir. Vektör büyüklüğü en fazla 1. `launchVelocity`, bu vektör ile seviye maksimum hızının çarpımıdır. Ateşleme alt sınırı 1 birim/sn. Açı vektörden türetilir. İncelenen top yolunda ayrı sabit derece aralığı yok. Prefab ilk açısı 38°, Red yönü aynalanır. |
| `CannonTowerUpgradeData` | Lv1/2/3 maksimum hız **5,5 / 8,5 / 12,5**, hasar **5 / 7 / 10**, terrain patlama yarıçapı **0,30 / 0,45 / 0,60**, cooldown **12 / 13 / 14 sn**, Lv2/3 upgrade maliyeti **60 / 90 G**. |
| `CannonProjectile` ve `CannonBallistics` | Mermi prefabı 8 sn ömür, temel çarpışma yarıçapı 0,09, Rigidbody2D gravity scale 1. Physics2D gravity (0, −9,81), fixed timestep 0,02 sn. Hız yerçekimiyle güncellenir ve yeni konuma süpürme uygulanır. Dünya dışı sınırlar X < −12, X > 12 veya Y < −6,5. |
| Çarpma ve kalkan | Aynı uzaklıkta kalkan, hedef, arazi sıralaması. Düşman kalkanı mermi seviyesini düşürür ve gerçek atışı kısa süre bekletir. Seviye, yarıçap ve hasarı değiştirir. Doğrudan hit düşman sağlığına hasar verir. Terrain hit maskeyi keser ve dost bina desteğini dolaylı etkileyebilir. |

[Top denetleyicisi](../../Assets/Gameplay/Scripts/Buildings/CannonTower.cs) · [Seviye verisi](../../Assets/Gameplay/Data/Upgrades/CannonTowerUpgradeData.asset) · [Mermi prefabı](../../Assets/Gameplay/Prefabs/Projectiles/CannonProjectile.prefab) · [Balistik](../../Assets/Gameplay/Scripts/Buildings/CannonBallistics.cs) · [Darbe davranışı](../../Assets/Gameplay/Scripts/Buildings/CannonProjectile.cs)

1. **Kısa liste.** Canlı rakip HQ, Cannon, Mining Camp, Shield Tower, Territory Balloon ve stratejik zemin desteği. Her hedef güncel collider ve pozla örneklenir. Dost doğrudan hasarı mevcut sınıflandırıcıda filtrelenir. Dost bina temeline veya HQ yaklaşımına zarar verecek terrain kesimi cezalandırılır ya da elenir. Doğrudan hit için alan hasarı varsayılmaz.
2. **Kaba aday.** Güncel hedef konumu için birkaç uçuş süresi ve namlu yönü örnekle. Diskret integrasyonda n adımda yer değiştirme n·dt·v₀ + g·dt²·n(n+1)/2 şeklindedir. Adayı namlu pozuna göre güncelle ve mevcut hız ile erişilebilir aim vektörü sınırında tut.
3. **Doğrula.** Aynı scene, takım, gravity, mermi seviyesi ve collision radius ile `StepShielded` çalıştır. Her aday için boş, null olmayan `previewBroken` kümesi kullan. Gerçek kalkan kırılmaz. Kalkan beklemesi uçuş zamanı hesabına eklenir. Çözüm, güncel terrain revizyonu ve hedef/kalkan durumuna bağlıdır.
4. **Hazırla.** Atış niyetine bir kere tohumlu açı ve güç sapması uygula. `AdjustAim` ile mevcut ramp üzerinden yaklaş. Namlu Transform'u veya aim state doğrudan atanmaz. Sapmalı çözüm için dost destek güvenliği tekrar kontrol edilir. Hata, kusursuz çözüme geri çevrilmez.
5. **Uygula.** Geçerli dock, hedef ve cooldown ile ortak Fire iste. `TryFire` gerçek projectile üretirse otomatik undock çalışır. Başarısızsa bağlam tekrar okunur. Canlı terrain veya kalkan değişikliği gerçek atışı etkileyebilir.

Shield için aynı pilot yaklaşımı kullanılır. Geçmişte gözlenen mermi ve tehdit hattına göre kalkan yönü seçilir. `ShieldTower.TryFire` mevcut katmanları kurar. Lv1/2/3 katman sayısı 2/3/4, cooldown 33/36/38 sn. [Shield denetleyicisi](../../Assets/Gameplay/Scripts/Buildings/ShieldTower.cs) · [Shield seviye verisi](../../Assets/Gameplay/Data/Upgrades/ShieldTowerUpgradeData.asset)

## Zorluk profilleri

Battle vs AI menüsündeki **0 Easy, 1 Normal, 2 Hard**, mevcut match context'e gider. Campaign_01 ayrı bölüm profili kullanır. Aşağıdaki aralıklar prototip ve test içindir. Sayısal denge M4.13-H, M4.13-K ve M4.14'te ölçülür.

| Parametre | Easy / Campaign_01 için başlangıç | Normal | Hard |
| --- | --- | --- | --- |
| Utility karar aralığı | 1,1–1,6 sn | 0,7–1,0 sn | 0,45–0,70 sn |
| Gözlemden komuta reaksiyon | 0,9–1,4 sn | 0,50–0,85 sn | 0,30–0,55 sn |
| Açı hatası büyüklüğü / güç sapması | 3–9° / %3–9 | 2–6° / %2–6 | 1–4° / %1–4 |
| Hedef değerlendirmesi | En çok 2 aday, yakın tehdit ve HQ | En çok 3, ekonomi ve kalkan da değerlendirilir | En çok 4, stratejik destek ve zaman maliyeti de değerlendirilir |
| Ekonomi ve genişleme | İlk maden ve erişilebilir ilk top, daha az ileri kapsama | Üretim ile alan kazanımını dengeler | Güvenli fırsatları daha erken değerlendirir |
| Savunma ve upgrade | Gözlenen doğrudan tehditte savunma, oturmuş yapıda geç upgrade | Olası atış hattı ve maliyet verimi | Daha erken tehdit tepkisi ve faydalı seviyeye daha yüksek ağırlık |
| Yeniden planlama | 1,5–2,5 sn | 0,9–1,5 sn | 0,6–1,1 sn, ortak kare bütçesine bağlı |

Bütün profiller aynı hareket, legal node, kargo, ekonomi, cooldown ve projectile kurallarını kullanır. Hard isabet garantisi içermez. Güvenlik nedeniyle geçersiz komut hemen kesilebilir. Yeni saldırı kararı reaksiyon gecikmesine tabidir.

Campaign_01 ilk görevinde erişilebilir ekonomi veya takımın kendi savunma noktası önerilir. Bölüm başlangıç akışı genel planner'a yalnız hedef niyeti verir. Hareket rotası ve yerleştirme güncel haritadan gelir. Tutorial sırasında rakipte pasif gelir mevcut kurala göre birikebildiğinden, ilk saldırı temposu profil önceliğiyle sınırlandırılır. Altın silme, bonus ödeme veya farklı fiyat uygulanmaz. Battle vs AI doğrudan bağlamdaki difficulty ve rakibin gerçek dost slotlarıyla başlar.
