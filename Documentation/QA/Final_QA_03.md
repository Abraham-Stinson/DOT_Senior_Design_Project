# Final QA-03 — Kapanış düzeltmeleri ve Release kapısı

30 Aralık 2026 · Unity 6000.3.26f1 · Windows x64

**Tamamlandı.** Kullanıcı v0.1.0 Windows x64 Offline Release için manuel kabul verdi. İlk sürüm teslim edildi. Önceki doğrulama sonuçları sürüm kapanışında korundu.

## Düzeltmeler

| Kayıt | Sonuç |
| --- | --- |
| QA01-01 | Kullanıcı kararıyla kapatıldı. Credits’te Yusuf Anık için `Game Designer · Game Developer` korundu. |
| Dialogue UI | Space/Next ve Shift/Skip Cutscene alt panelde ortak sağ sütuna yerleştirildi. İki keycap, açıklama yazı boyutu ve satır ölçüsü eşitlendi. |
| QA01-02 | Önceki onayın bırakılması finale geçiş boyunca izleniyor. `TO BE CONTINUED` açıldığında yeni Enter veya Space Victory’yi açıyor. Eski onay basılı tutulursa ekran geçilmiyor. |
| QA01-T01, T02, T06 | Windows Gameplay sahne listesi, Campaign_03 zafer kaydı ve BOOM & BALLOON başlığı için beklentiler güncellendi. |
| QA01-T03, T04, T05 | Pasif Multiplayer atlanması, güncel alt panel komutları, Versus/Dialogue geçişleri ve sol/sağ Shift doğrulandı. Filo konumu karşılaştırmasında 0,002 birim tolerans kullanıldı. |
| QA02-T01, T02 | Campaign sonucunda etkin MainMenuButton ve Competitive_01 yüzen adasında geçerli 0,75 birimlik rota kullanıldı. Retry, sonuç ve `DifferentTerrain` doğrulamaları korundu. |

## Odaklı regresyon

- EditMode **3/3**, PlayMode **9/9**. Stormbreaker finali iki onay tuşuyla kontrollü zaferden sonra açıldı. Broken Passage ilk zaferindeki Shield Tower ödülü diyalogdan sonra açıldı.
- İlk PlayMode hazırlığında izole proje kopyasında eksik kalan prefab `.meta` dosyaları kaynaktan eşitlendi. Son geçerli koşu yukarıdaki sayılara esas alındı.
- Son sütun hizası değişikliğinden sonra doğrudan etkilenen üç PlayMode varyantı **3/3** geçti. Unity Game View’da 1920×1080 ve 1280×720’de iki satır, dört metin, ekran sınırları, eşit keycap boyutları ve açıklama hizası doğrulandı.

İlk Release denemesinde mevcut Steam doğrulayıcısı geliştirme App ID’si `480` nedeniyle build’i durdurdu. Windows ilk sürümü için açık çevrimdışı Release yapılandırması eklendi. Bu mod Steam API’yi başlatmaz. Steam etkin Release’lerde gerçek App ID zorunluluğu ve Development davranışı korunur. Profil ve Steam erişilemediğinde çevrimdışı menü regresyonları **2/2** geçti.

QA-01/02 geçmiş sonuçları ayrı raporlarda tutulur. Stormbreaker AI rota kaydı ve BUG-004 geçici görsel kabulü açık kalır. AI, terrain, ekonomi ve kayıt kuralları değiştirilmedi. Önceki ertelemeler korunur.

Windows x64 **0.1.0 çevrimdışı Release** üretildi. BuildReport `BuildOptions.None`, 0 hata ve 0 uyarı bildirdi. Windows Burst AOT derleyicisi .NET bağımlılığı giderildikten sonra da LLVM modül doğrulamasında durduğu için yalnızca teslim ve izole QA build süreçlerinde devre dışı bırakıldı. Projede Burst, Mono backend, stripping ve render ayarları değiştirilmedi. [Windows QA ve teslim](Final_Windows_QA.md)

İzole Windows QA Player’da Main Menu, yeniden başlatma, Campaign_01–03, Competitive_01, Settings, Credits ve gerçek Quit çıkışı doğrulandı. Dağıtım paketinin manuel kabulü kullanıcı tarafından verildi. Kapanışta dağıtım EXE’si üzerinde yeni otomatik koşu yapılmadı. Burst AOT derleyici hatası teknik borç olarak açık. [Windows Player sonuçları ve arşiv](Final_Windows_QA.md)
