# VFX-001 — Hasar tepkisi ve görsel yoğunluk

Manuel görsel kabul bekleniyor. [Campaign_01 Game View kaydı](../Art/VFX_001_First_Release/04_Campaign_01_Damage_Response.mp4) · [Kule isabeti tepe kareleri](../Art/VFX_001_First_Release/05_Tower_Impact_Peak_Before_After.png)

## Görsel davranış

Doğrudan Cannonball isabetinde şiddet, kaybedilen HP’nin maksimum HP’ye oranından geliyor. Bina hayattayken ilk kez yarım canın altına inerse en az 0,72 kullanılıyor. Bu değer mevcut yedi karelik parlamanın boyutunu, kıvılcım ve füme dumanı, kamera darbesinin genlik ve süresini birlikte belirliyor. İsabet noktasındaki parlamanın önünü açmak için bu darbelerdeki kırmızı renk tepkisi 0,058 saniye ve %15 alfa ile sınırlandı.

Canı %25 veya daha az olan tamamlanmış binadaki küçük alev ve aralıklı koyu duman binaya bağlı. Onarım bu eşiği aştığında veya bina kaldırıldığında sönüyor. Yıkımda bir kez parlama, ardından enkaz ve duman oynuyor. Yere kurulu binanın yıkımı en güçlü kamera darbesini, Territory Balloon orta seviyeyi kullanıyor. Yakın darbeler tek kamera zarfında yarışıyor. HUD ekran konumunda kalıyor.

Sarı inşa parıltısı, inşa tamamlanınca yükseltme ile ortak kullanılan 0,38 saniyelik zamanlayıcıdan geliyordu. Zamanlayıcı artık yükseltmede kullanılıyor. Sıcak toz ve kısa oturma hareketi yer inşasının son evresinde çalışıyor. Air Tender’ın açık dumanı hızla sıklaşıp dünya konumunda dağılıyor. Mermi izi daha kısa ve koyu. Mevcut çizimler ve parçacıklar kullanıldı. SFX ertelendi.

## Campaign_01 doğrulaması

Normal kamera ölçeğinde 1. ve 2. seviye mermiler, geçerli inşa ve docking sonrasında Blue Cannon Tower’ın namlusundan ateşlendi. Gerçek mermi teması ve hasar uygulamasıyla kaydedilen değerler aşağıdadır. Kamera genliği projeksiyon kayması, parlama genişliği dünya birimi cinsindendir.

| Darbe | HP önce → sonra | Gerçek kayıp oranı | Kullanılan şiddet | Parlama genişliği | Kamera genliği |
| --- | --- | --- | --- | --- | --- |
| Hafif | 15 → 10 | %33,3 | 0,333 | 0,562 | 0,00360 |
| Ağır | 10 → 3 | %46,7 | 0,720 | 0,859 | 0,00615 |
| Ölümcül | 3 → 0 | %20 | En güçlü yıkım tepkisi | Yıkım parlaması | 0,01500 |

Tepe karesi karşılaştırmasında kırmızı kule 10 HP’ye onarıldı ve karşılaştırma düzeneğinde ilk geçiş durumu sıfırlandı. İki gerçek 2. seviye atış aynı kuleye aynı noktadan 10 → 3 HP vurdu. Önceki sabit parlama 0,600 dünya birimi, güncel parlama 0,859 dünya birimi ölçüldü. İki görüntüye Game View’dan aynı yer ve ölçüde kırpım uygulandı.

%20 canda kritik yanma, onarımda temizlenme, ölümcül atışta tek yıkım ve ayrı Territory Balloon denemesinde orta sarsıntı doğrulandı. Odaklı PlayMode **3/3** geçti. Kontroller 15 → 10, 15 → 7 ve 7 → 6 ayrımını, onarım sonrası ilk geçiş sınırını, fazla hasarın gerçek HP kaybına kırpılmasını ve Campaign ile Competitive ortak arazi akışını kapsadı. Canlı çevrimiçi maç doğrulaması yapılmadı.
