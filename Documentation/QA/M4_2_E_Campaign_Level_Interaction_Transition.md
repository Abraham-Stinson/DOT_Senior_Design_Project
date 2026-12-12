# M4.2-E — Campaign bölüm etkileşimi, geçiş ve ilerleme

## İlerleme ve bölüm verisi

Campaign ekranı tamamlanan benzersiz bölüm sayısını, metadata’daki bölüm sayısına bölüyor. On bölümlük güncel haritada başlangıç değeri **0 / 10**. Verinin kaynağı `CampaignPreviewProgress` içindeki oturumluk ilk uygun zafer kayıtları. Tekrar kazanılan bölüm bir kez sayılıyor. Rozet değerleri panel ve tamamlanmış node çiziminde kullanılıyor. Önceki rozet üretimi bu oturumluk zafer verisinden iki rozet çıkarıyordu ve aynı şekilde çalışıyor. Kalıcı profil veya bağımsız rozet kayıt altyapısı mevcut değil. İlk bölümün hazırlık, diyalog ve savaş akışı hazır. Diğer dokuz bölümün gameplay akışı henüz yok.

## Etkileşim ve geçiş

- Yaklaşma, geminin spline yay mesafesiyle bölüm metadata’sından hesaplanıyor. En yakın uygun bölüm seçiliyor. First Voyage için giriş aralığı 0–108 px. 108 px geçildiğinde Fight kapanıyor. Halo ve panel, görsel histerezis için 148 px tutma sınırına kadar kalabiliyor. Kilitli node’lar geminin seyahatine izin veriyor.
- Mevcut Available, Selected, Locked ve Completed diskleri ile rozet çizimi kullanılıyor. Animasyon sadece halo Image bileşeninin alpha ve yerel ölçeğini değiştiriyor. Eski halo yaklaşık 0,16 sn içinde sönüyor.
- Panel, onaylı yeri ile ekran altı arasında tek bir yumuşatılmış görünürlük değeriyle hareket ediyor. Aynı değer CanvasGroup alpha’sını belirliyor. Hedef tersine dönerse animasyon mevcut konum ve alpha’dan devam ediyor. Fight erişimi görsel animasyondan bağımsız.
- Enter veya Space onayında manuel rota hızı duruyor. Seçilen bölüm kilitleniyor ve gemi yay mesafesi üzerinden node’a yumuşak biçimde ilerliyor. Gemi gerçek hareket yönüne dönüyor. Kamera mevcut takip ve sınır kurallarını kullanıyor. Panel kapanıyor. Kontrol, tekrar onay ve Escape geçiş bitene kadar kilitli.
- Merkeze ulaştıktan sonra tam Canvas’ı kaplayan krem fade açılıyor. Fade tamamlanınca mevcut Mission → Dialogue → Campaign_01 akışına geçiliyor ve katman kapanıyor. Giriş akışı artık erişilebilir değilse Console’a nedeni yazılıyor, fade temizleniyor ve giriş tekrar mümkün oluyor. Campaign kapanınca bekleyen giriş kalmıyor.

## Inspector

| Parametre | Varsayılan |
| --- | --- |
| Node Glow Pulse Period | 1,2 sn |
| Node Glow Min / Max Alpha | 0,35 / 0,85 |
| Node Glow Min / Max Scale | 1,00 / 1,15 |
| Panel Show / Hide Duration | 0,25 / 0,20 sn |
| Level Entry Move Duration | 0,50 sn |
| Level Transition Duration | 0,35 sn |

Görsel süreler ölçeklenmemiş UI zamanı kullanıyor. Yaklaşma histerezisi onaylı metadata aralıklarından okunuyor.

## Dosyalar

- `CampaignMapGeometry.cs`, `CampaignMapScreen.cs`, `CampaignRouteMotion.cs` ve `ScreenRouter.cs`
- `CampaignLevelNode.cs`, `CampaignLevelPanel.cs`, `CampaignPreviewProgress.cs` ve `03_CampaignMap.prefab`
- `CampaignMatchRewardTests.cs`, `NavigationTests.cs` ve `OfflineMatchIntegrationTests.cs`

## Doğrulama

- Unity 6000.3.26f1 odaklı EditMode **6/6**. Yay mesafesi, rota sınırları ve ilk uygun zafer kaydı kontrol edildi.
- Gerçek MainMenu sahnesindeki 11 PlayMode senaryosunun **11’i geçti**. İlk koşuda bir eski genişlik beklentisi 10 bölümlük ölçeğe uymadığı için başarısız oldu. Beklenti güncellendikten sonra ilgili senaryo **1/1** geçti. Akışlar arasında 0, 1, 5 ve 10 dolulukları, rozet ve tekrar zafer ayrımı, panel ve halo, Enter ve Space, merkez hizası, giriş kilidi, fade, geçişten çıkış ve Campaign_01 açılışı vardı.
- R1’in gerçek sahne tabanlı üç ziyaret regresyonu geçti. Ayrı doğu sınırı koşusunda Level 09 merkezi, başlığa ayrılan alanın altında kaldı. Görsel kayıt sırasında başlık ekran konumunu korudu.
- Campaign kaynaklı beklenmeyen runtime exception, C# derleme hatası veya C# uyarısı görülmedi. Başarısız giriş testi, sahne bağlantısını geçici olarak geçersiz kılıp tam bir beklenen Console hata kaydı, fade temizliği ve başarılı tekrar deneme doğruladı. Steam kapalı uyarıları yerel koşuları etkilemedi.
- Gerçek Unity Game View’dan üç adet 1920 × 1080 görüntü ve 5,4 saniyelik video alındı. Video seyahat, yaklaşma, halo, panel, onay, spline üzerinde merkezlenme, krem geçiş ve First Voyage hazırlığını gösteriyor. [Game View görüntüleri](../Art/M4_2_E_Campaign_Gameplay/) · [Video](../Art/M4_2_E_Campaign_Gameplay/04_Campaign_Level_Entry.mp4)

## Manuel kabul

1. MainMenu’den Campaign’i açın. Açılış onayını basılı tutarken hazırlık ekranı açılmamalı. Başlangıçta 0 / 10, ritmik halo ve yumuşak açılan First Voyage paneli görünmeli.
2. D veya sağ okla açık bölümden uzaklaşın. Önce Fight kapanmalı, ardından panel aşağı inip halo sönmeli. Kilitli node yakınında Enter veya Space seyahati kesmemeli.
3. Geri dönüp First Voyage yakınında Enter’a basın. Ayrı bir denemeyi Space ile yapın. Gemi spline üzerinden merkeze giderken hareket, tekrar onay ve Escape etkisiz olmalı. Krem geçişten sonra mevcut hazırlık ekranı görünmeli.
4. Normal seyahatte Escape ile menüye dönüp Campaign’i yeniden açın. Önceki giriş animasyonu devam etmemeli. Doğu uçta Level 09 işareti başlığın altında kalmalı.
