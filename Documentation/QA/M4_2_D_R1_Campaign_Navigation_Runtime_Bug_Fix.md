# M4.2-D-R1 — Campaign çalışma zamanı doğrulaması

Önceki oturum, düzeltmeyi ve gerçek MainMenu sahnesini kullanan üç ziyaretlik regresyon testini yazdıktan sonra kesildi. Normal PlayMode başlangıcını kullanan düzeltme öncesi koşu tamamlanmıştı. Bu koşuda 1.354 `IndexOutOfRangeException` kaydedildi.

## Doğrulanan hata zinciri

Eski `CampaignMapGeometry.WorldSize` getter’ı, `JsonUtility` ile okunan `world_size_px` dizisini `Point` metoduna iletiyordu. Bu metot doğrudan 0 ve 1 indislerini okuyordu. İlk hata `CampaignMapScreen.Present` içinde oluştu. Hareket nesnesi ekran kurulumu tamamlanmadan atanmış olduğu için `LateUpdate` gemi konumunu her karede tekrar hesapladı ve hata birikti. Diskteki metadata 5760 × 2160 değerlerini içeriyor ve sahne prefabındaki referans bu dosyaya gidiyor.

Önceki yeşil odaklı koşular Test Runner ve Direct3D 11 kullanıyordu. Hata, Test Runner olmadan açılan normal Editor PlayMode koşusunda Direct3D 12 ile yeniden üretildi. Bu fark, grafik API’sinin deserialization hatasına neden olduğunu kanıtlamıyor.

Düzeltme sonrası oturumda aynı TextAsset’in eski DTO’ya ayrı bir `JsonUtility` çağrısıyla okunması iki değer döndürdü. İlk kurulum sırasında eski kodun neden eksik dizi aldığı izole edilemedi. Doğrulanan hata, doğrulanmamış dizinin kullanılması ve yarım ekran kurulumunun hareket döngüsüne sızmasıdır.

## Uygulama

`CampaignMapGeometry.cs` metadata’yı projedeki Newtonsoft.Json ile okuyor. Dünya, kamera, bölüm dizileri ve spline birlikte hazırlanıyor. `CampaignMapScreen.cs` gemi hareketini ancak ekran kurulumu tamamlandığında başlatıyor. Başlatma başarısız olursa panel kapalı kalıyor ve her karede sorgu tekrarlanmıyor. `NavigationTests.cs` içindeki yeni regresyon testi gerçek MainMenu sahnesini klavyeyle üç kez ziyaret ediyor ve çözünürlük, bölüm sayısı, başlangıç mesafesi, hareket ve Escape dönüşünü kontrol ediyor.

Bu oturumdaki değişiklik raporla sınırlı. Kesintiden kalan çalışma zamanı yaması ve regresyon testi korundu. R1 için yeni sahne veya artwork değişikliği bulunmadı.

## Normal PlayMode

Gerçek MainMenu sahnesi ve mevcut prefab referansları, ayrı iki Editor açılışında Test Runner olmadan doğrulandı. Her iki açılışta klavyeyle Campaign’e girildi, 5760 × 2160 dünya ölçüsü okundu, gemi 105 px başlangıç noktasından yaklaşık 967 px’e ilerledi ve kamera merkezi yaklaşık (1112, 1253) oldu. Her koşuda **Campaign kaynaklı exception sayısı 0**. Editor başlangıcındaki Unity Search indeksleme exception’ı ve D3D12 texture yükleme mesajı iki koşuda da görüldü. Bunlar düzeltme öncesi koşuda da mevcuttu.

EditMode **5/5**. Her iki rota sınırı, dönüş ve farklı kare sürelerinde hız kontrolü geçti. Gerçek MainMenu sahnesindeki odaklı PlayMode **5/5**. WASD ve yön tuşları, ileri ve geri seyahat, kamera, fare, Escape, kilitli bölümün reddi, üç ardışık ziyaret ve Enter/Space ile Campaign_01 hazırlık, diyalog ve gameplay akışı geçti. Ek Game View sınır koşusu **1/1**. Gemi klavyeyle iki uca ulaştı, kamera X sınırları 4800 ve 960 px doğrulandı, First Voyage paneli dönüşte yeniden açıldı.

M4.2-D yeniden manuel kabule hazır. İlk kurulumdaki deserialization tetikleyicisi doğrulanmadı.

## Manuel kabul

MainMenu sahnesinde PlayMode açın ve Campaign’e girin. D veya sağ okla ilerleyip kilitli bir bölümde Enter’a basın. A veya sol okla First Voyage’a dönüp panelin tekrar açıldığını kontrol edin. Enter ve Space’i ayrı girişlerde deneyin. Escape ile dönüp ekranı üç kez açın, ardından PlayMode’u yeniden başlatın. Console’da Campaign kaynaklı exception sayısı sıfır olmalıdır.
