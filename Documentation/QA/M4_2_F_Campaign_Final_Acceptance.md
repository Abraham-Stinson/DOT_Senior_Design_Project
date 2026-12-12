# M4.2-F — Campaign menüsü nihai kabulü

12 Aralık 2026 tarihinde kullanıcı M4.2-E manuel testini tamamladığını ve sorunla karşılaşmadığını bildirdi. **M4.2 Campaign Level Selection Menu tamamlandı.**

| Aşama | Kabul edilen teslimat |
| --- | --- |
| M4.2-A1 | Campaign World Map Blockout |
| M4.2-A2 | Campaign World Map Artwork |
| M4.2-A3 | Campaign Ship Artwork |
| M4.2-B | Campaign UI Kit Production |
| M4.2-C | Campaign UI Unity Integration |
| M4.2-D | Ship Navigation & Dynamic Camera |
| M4.2-D-R1 | Runtime Geometry Bug Fix |
| M4.2-E | Level Interaction, Transition & Progress Revision |

## Nihai menü

- 5760 × 2160 dünya haritasında 10 bölüm noktası ve bölüm kilit durumları.
- WASD ve yön tuşlarıyla spline üzerinde ileri ve geri gemi seyahati, rota uç sınırları ve dinamik kamera takibi.
- Yaklaşmada dinamik node parlaması ve animasyonlu bölüm bilgi paneli. Onayda geminin spline üzerinden merkeze alınması, krem ekran geçişi ve geçiş boyunca girdi kilidi.
- Yalnız klavyeyle etkileşim, Escape ile Main Menu’ye dönüş ve First Voyage üzerinden mevcut Campaign_01 hazırlık, diyalog ve gameplay akışı.
- İlerleme çubuğu başlangıçta **0 / 10**. Her benzersiz tamamlanan bölüm bir kez sayılır. Kaynak mevcut oturumluk zafer kayıtlarıdır. Rozet gösterimi bölüm paneli ve node’larda devam eder.

## Doğrulama

M4.2-E’nin önceki odaklı sonuçları EditMode **6/6**, PlayMode **11/11** ve Campaign kaynaklı beklenmeyen runtime exception **0**. Kullanıcı manuel kabulü **başarılı**. Bu kapanışta testler yeniden çalıştırılmadı. [M4.2-E teknik raporu](M4_2_E_Campaign_Level_Interaction_Transition.md)

M4.2-D-R1 düzeltmesi doğrulanmış metadata ve tamamlanmış ekran kurulumu olmadan navigasyonun başlamasını engelliyor. İlk okumada eski metadata dizisinin neden eksik döndüğü kesinleştirilemedi. [Runtime incelemesi](M4_2_D_R1_Campaign_Navigation_Runtime_Bug_Fix.md)

## Açık geliştirme maddeleri

- Kalıcı Campaign ilerleme kayıt sistemi, ilerlemeye göre bölüm açma ve mücadele rozeti kazanma kriterleri.
- Campaign_01 tutorial, Enemy AI ve Campaign_02–10 gameplay haritaları. Mevcut oyun akışına bağlı bölüm First Voyage.
- İlk sürüm öncesi zorunlu REV-001 Mining Camp doğal temel görünümü ve REV-002 normal ve hasarlı arazide bina yerleşim verimliliği. [Zorunlu revizyonlar](M3_4_Required_Revisions.md)
- Gerçek iki bilgisayarlı Steam multiplayer manuel kabulü. [Bekleyen QA](PendingMultiplayerAcceptance.md)

Sıradaki UI geliştirme aşaması **Skirmish UI Design**. [Geliştirme yol haritası](../Development_Roadmap.md)
