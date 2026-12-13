# M4.5-B/C — Pause Menu Integration & Confirmation

First Voyage’da Objective onayından sonra Escape, kabul edilen `PauseMenu.prefab` görünümünü doğrudan açıyor. Eski panel diğer modların mevcut akışında kalıyor. Campaign’de yeni ve eski paneller aynı anda gösterilmiyor. M4.5-A’ya ait geçici Tools önizlemesi normal entegrasyonla yer değiştirdi.

| Durum | Girdi ve geçiş |
| --- | --- |
| Campaign Pause | W/S veya yukarı/aşağı odağı değiştirir. Space veya Enter seçer. Escape devam eder. Her açılış Resume ile başlar. |
| Confirmation | A/D veya sol/sağ Yes ile No arasında geçer. Her açılış No ile başlar. Space veya Enter seçer. Escape ve No önceki Pause seçimine döner. |
| Settings | Mevcut Settings ekranı ve klavye navigasyonu kullanılır. Escape veya Back, Settings seçili Pause ekranına döner. |
| Sahne geçişi | Onay bir kez uygulanır. Eski maçın girdisi kapalı kalır ve eski sahne kaldırılır. |

Pause, mevcut `SetOfflinePaused` ve HUD görünürlük mekanizmasını kullanıyor. Campaign’de fizik adımlarını da durdurmak için önceki `Time.timeScale` saklanıyor ve Resume veya sahne kapanışında geri yükleniyor. UI animasyonları gerçek zamanla çalışıyor. Dock ve taşınan bina durumu korunuyor. Bekleyen satış tutuşu sıfırlanıyor ve devam sonrası yeni X basışı gerekiyor. Onay ve yön tuşları bırakılana kadar gameplay açılmıyor. Altın, aktif süre, hasar ve top mermileri mevcut maç kapılarına bağlı.

**Restart** mevcut Campaign bağlamını aynı bölümle yeniden yükler ve Versus → Dialogue → Objective akışını yeniden başlatır. Kart seçimi yine atlanır. Territory Balloon, Mining Camp ve Cannon Tower otomatik donatılır. **Return to Campaign** doğrudan World Map’e döner ve First Voyage tekrar erişilebilir kalır. **Main Menu** mevcut TitleScreen bypass ile ana menüye döner. Bu geçişler maç sonucu oluşturmaz ve oturumluk bölüm kazanımları ile yıldızlar korunur.

`ConfirmationDialog.prefab`, ortak lacivert 9-slice panel, Pirata One başlık, Nunito açıklama ve iki Primary Menu Button örneğini kullanıyor. Merkez panel 560 × 280 px. Başlık en fazla 48 px, açıklama 24 px, Yes ve No 180 × 60 px ve aralarında 20 px boşluk var. Pause içeriği gizlenirken aynı karartma katmanı kullanılıyor. Başlık ve onay işlemi seçeneğe göre değişiyor. Üç işlem ortak ilerleme kaybı uyarısını gösteriyor.

Settings ana menüyle aynı bileşeni ve veri yolunu kullanır. Master volume ve mevcut ekran modu davranışı korunur. Music/Effects ayrı kanalları mevcut ekranda kullanılamıyor. Ekran modu uygulaması Editor’da mevcut sınıra tabi. Bu görev yeni ayar veya kalıcı ayar kaydı eklemiyor.

Değişen ana dosyalar `CampaignPauseMenu.cs`, `ScreenRouter.cs`, `BattleFieldHud.cs`, `BattleLaunchService.cs`, `BattleSessionBootstrap.cs`, `ZeppelinTowerController.cs` ve prefab referansları için `MainMenu.unity`. Kabul edilen Pause prefabı aynen kullanıldı. `ConfirmationDialog.prefab` yeni. Competitive, Skirmish ve Multiplayer eski Pause yolunu kullanıyor. Canlı Steam testi yapılmadı.

## Odaklı doğrulama

- **Unity 6000.3.26f1, üç odaklı PlayMode senaryosu başarılı.** Gerçek First Voyage akışı yeni Pause görünümünü açtı. Klavye odağı, birlikte onay, No/Escape iptali, Settings sekme ve dönüş navigasyonu, Restart’ın temiz kurulum ve giriş sırası, doğrudan harita ve Main Menu dönüşleri doğrulandı. Oturumluk kayıtlar korundu. Son Campaign tekrarında Resume sırasında basılı kalan W tuşunun hareket başlatmadığı da doğrulandı.
- Gerçek top mermisinin konumu Pause boyunca sabit kaldı ve Resume sonrası ilerledi. Dock ve bina taşıma korundu. Basılı X, devam sonrasında eski satışı tamamlamadı. Yeni X tutuşu satış yaptı. Altın ve maç saati durdu, Pause sırasında verilen hasar reddedildi. Resume onayı dock edilmiş kuleyi ateşlemedi ve HQ’dan kart satın almadı.
- Competitive_01 yerel PvP eski Pause panelini kullanmaya devam etti. 1280 × 720, 1920 × 1080 ve 2560 × 1440’ta yeni menü ve onay penceresinin sınırları kontrol edildi. Beklenmeyen çalışma zamanı hatası veya C# derleme hatası görülmedi. Steam kapalı uyarısı ve Editor lisans erişim belirteci bildirimi test sonucunu etkilemedi.
- First Voyage’da tamamlanmış düşman AI akışı bulunmadığı için AI davranışı ayrıca oynanışta doğrulanmadı. Testler geçici projede çalıştırıldı. Windows build veya tam regresyon alınmadı.

[Entegre Pause Menu](../Art/M4_5_BC_Pause_Menu/01_Integrated_Pause_Menu.png) · [Confirmation Dialog](../Art/M4_5_BC_Pause_Menu/02_Confirmation_Dialog.png)

## Manuel kabul

1. First Voyage girişini tamamlayın ve Escape’e basın. Resume seçili olmalı. W/S ve yön tuşlarıyla gezinip Resume ve Escape’i ayrı deneyin. Oyuna dönüşte aynı onay satın alma veya ateşleme yapmamalı.
2. HQ’ya bağlıyken veya bina taşırken Pause açın. Resume sonrası durumu kontrol edin. Satış sırasında Pause açıp X’i bırakmadan dönün. Eski satış devam etmemeli.
3. Settings’te klavyeyle sekme değiştirin. Escape veya Back ile Settings seçili Pause ekranına dönün. Maç süresi ilerlememeli.
4. Üç onay ekranında No ve Escape ile önceki seçime dönün. Yes ile Restart’ta giriş sırasını, Return to Campaign’de doğrudan haritayı, Main Menu’de normal ana menüyü doğrulayın. Önceki yıldız ve ilerleme kayıtlarını kontrol edin.
