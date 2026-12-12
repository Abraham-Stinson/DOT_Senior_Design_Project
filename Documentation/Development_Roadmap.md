# Geliştirme yol haritası

12 Aralık 2026 · Kullanıcı onaylı Campaign_01 önceliği.

| Sıra | Aşama | Durum ve kapsam |
|---|---|---|
| 1 | Campaign_01 Final Acceptance | **Tamamlandı.** Harita altyapısı görsel ve teknik kabulü geçti. [Kabul kaydı](QA/M3_5_C_Campaign_01_Final_Acceptance.md) |
| 2 | Main Menu UI Design | **Tamamlandı.** [M4.1 entegrasyon kaydı](QA/M4_1_B_MainMenu_UI_Integration.md) |
| 3 | Competitive_01 | Harita üretimi ve Unity entegrasyonu tamamlandı. [Entegrasyon kaydı](QA/M3_5_F2_Competitive_01_Integration.md) |
| 4 | Campaign Level Selection Menu | **Tamamlandı.** Kullanıcı nihai manuel kabulü verdi. [M4.2 kabul kaydı](QA/M4_2_F_Campaign_Final_Acceptance.md) |
| 5 | M4.3-A / R1 — Versus Introduction UI ve Cinematic Letterbox | Görsel tasarım, yeniden kullanılabilir prefab ve Campaign_01 entegrasyonu manuel kabulü geçti. |
| 6 | M4.3-B — Story Dialogue UI | Campaign_01 letterbox diyaloğu ve klavye etkileşimleri manuel kabulü geçti. |
| 7 | M4.3-C — Level Objective & Challenges UI | Bölüm hedefi, maç öncesi onay ve mücadele takibi. Manuel kabul bekliyor. |
| 8 | M4.3-D — Battle Introduction Integration & Animations | Giriş ekranlarının sahne entegrasyonu ve animasyonları. |
| 9 | M4.3-E — Card Selection Bypass & Gameplay Start Control | Campaign_01’de mevcut üç kartın otomatik donatılması, kart seçiminin atlanması ve aktif oynanışın başlatılması. |
| 10 | M4.3-F — Final Acceptance | Campaign_01 bölüm deneyiminin kabulü. |
| 11 | Skirmish UI Design | Campaign_01 deneyimi sonrasında. |
| 12 | Multiplayer UI ve kalan UI tasarımları | Campaign_01 deneyimi sonrasında. |
| 13 | Campaign_01 Tutorial | Mevcut haritanın eğitim bölümüne dönüştürülmesi. |
| 14 | Enemy AI | Rakip yapay zekâ geliştirmesi. |
| 15 | İlk oynanabilir sürüm | Nihai QA ve Windows build. |

Hedeflenen Campaign_01 akışı **Campaign World Map → Level Entry Transition → Campaign_01 Gameplay Scene → Versus Introduction → Story Dialogue → Level Objective & Challenges → Active Gameplay**.

İlk oynanabilir sürüm sonrası karakter konsept tasarımı, karakter artwork üretimi ve Versus ile Dialogue ekranlarının güncellenmesi zorunludur. Diyalog revizyonunda oyuncu solda, düşman sağda ve iki karakter de görünür kalır. Aktif konuşma paneli konuşmacının tarafına geçer. [İlk sürüm sonrası zorunlu revizyonlar](QA/Post_Release_Required_Revisions.md)

Campaign_02–10 gameplay haritaları ertelendi. Kalıcı Campaign ilerleme kaydı ve ilerlemeye göre bölüm açma açık. Mevcut menü ilerlemesi oturumluk zafer kayıtlarından okunuyor. Campaign_01 Speed ve Survival eşikleri, Enemy AI ve bölüm dengesi tamamlandığında yeniden değerlendirilecek. Aktif gameplay Challenge HUD ayrı bir açık geliştirme maddesidir. Çevre animasyonları, hareketli bulutlar, dinamik dalgalar ve parallax ilk oynanabilir sürümün kapsamı dışında.

REV-001 ve REV-002 ertelendi ve ilk sürüm teslimi öncesinde zorunlu kalem olarak açık kaldı. Gerçek iki bilgisayarlı Steam kabulü bekliyor. [Zorunlu revizyonlar](QA/M3_4_Required_Revisions.md) · [Bekleyen Steam kabulü](QA/PendingMultiplayerAcceptance.md)
