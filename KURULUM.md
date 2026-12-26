# Stutterless · Unity sürümü — Kurulum

Bu paket, Stutterless uygulamasının Unity'de baştan yazılmış hâlidir. Bütün arayüz ve görseller kodla üretilir.
Sahne, prefab, sprite ya da font ayarlamanıza gerek yoktur.

## İçindekiler

| Ekran | Ne yapar |
|---|---|
| Açılış | Nefes alıp veren logo animasyonu |
| Profil seçimi | Birden fazla çocuk için ayrı profil (isim + renk) |
| Ana menü | Dört oyun kartı, bahçe önizlemesi, seri gün sayısı, günün ipucu |
| Kalibrasyon | 3 adım: nefesi ver-bekle / karından nefes / göğüsten nefes |
| **Sıcak Hava Balonu** | Nefes derinliği = balonun yüksekliği. Karından nefes alınırsa brülör turuncu ve güçlü, göğüsten alınırsa mavi ve zayıf yanar. 8 nefes. |
| **Mum** | Mumu söndürmeden uzun ve yavaş nefes verme. Hedef süre başarıya göre 2,5–9 sn arasında değişir. 5 tur. |
| **Yelkenli** | Mikrofonla *yumuşak başlangıç (easy onset)*: ses nefes verirken mi başladı ve yavaş mı yükseldi? 5 tur. |
| **Melodiden Konuşmaya** | Python'daki alıştırmanın aynısı: 3 cümle × 4 aşama |
| Sonuç | Yıldızlar, istatistikler, yeni rozetler, bahçeye eklenen su |
| Bahçem ve rozetlerim | Çocuğun ilerleme ekranı: her karın nefesi 1 damla, 8 damla 1 çiçek. 10 rozet. |
| Veli / terapist paneli | PIN korumalı (varsayılan **1234**). Özet kartları, karın oranı ve nefes verme grafikleri, son oturumlar, CSV dışa aktarma |
| Ayarlar | Klavye / Simülasyon / ESP32 modu, port seçimi, mikrofon, ses düzeyi, canlı sensör görünümü |

Hiçbir oyunda kaybetme yoktur: mum sönerse yeniden yanar, balon her zaman hedefe varır.

## Kurulum (5 dakika)

1. **Unity Hub** → yeni proje → **Unity 6 (6000.x)** ya da **2022.3 LTS**, şablon olarak **Universal 2D** veya **2D (Built-in)**.
2. Bu paketteki `Assets/Stutterless` klasörünü projenizin `Assets` klasörüne kopyalayın.
3. **Seri port için zorunlu:** `Edit > Project Settings > Player > Other Settings > Api Compatibility Level` → **.NET Framework**.
   (Bunu yapmazsanız uygulama yine çalışır; sadece ESP32 modu kapalı olur ve Ayarlar ekranında uyarı görünür.)
4. Melodiden Konuşmaya ses kayıtları için Python projenizdeki `audio` klasörünü
   `Assets/StreamingAssets/audio/` içine kopyalayın (`1-1.wav`, `1-2.wav` … `3-3.wav`).
5. Projede açık olan sahne (ör. `SampleScene`) neyse onda **Play**'e basın. Uygulama kendini kurar.
6. Game penceresinin en-boy oranını **16:9** ya da **1920×1080** seçin.

> Input System: Proje hem yeni Input System hem eski Input Manager ile çalışır, ek ayar gerekmez.
> TextMeshPro kullanılmadı, içe aktarmanız gerekmez.

## Kontroller (klavye modu)

| Tuş | İşlev |
|---|---|
| Boşluk (basılı tut) | Karından nefes al |
| C (basılı tut) | Göğüsten nefes al (farkı göstermek için) |
| Bırak | Yavaşça nefes ver |
| Shift | Hızlı / sert nefes ver |
| V | Yumuşak ses (mikrofon yoksa) |
| Shift + V | Sert ses başlangıcı |
| Esc | Geri |

**Simülasyon** modunda nefes ve ses otomatik üretilir. Sunumda sensör yokken kullanışlıdır.

## ESP32 ile kullanım

- Firmware'de değişiklik yok: ESP32 115200 baud ile her satıra `karın,göğüs` gönderiyor olmalı (ör. `8412345,8233456`).
- Ayarlar → **ESP32 sensör** → portu seç (ör. COM5) → **Bağlan**.
- İlk oyundan önce kalibrasyon ekranı otomatik açılır. Kalibrasyon sırasında kemerlerin hangi yönde değiştiği de öğrenildiği için sensör değerinin artması ya da azalması fark etmez.
- Oyun sırasında kemer kayarsa normalizasyon yavaşça kendini düzeltir.
- Seri okuma ayrı bir thread'de yapılır; oyun takılmaz.

## Ölçülen metrikler

- **Derinlik:** iki kemerin büyük olanının kalibre edilmiş değeri (0–1)
- **Karın oranı:** bir nefeste karın genliği / (karın + göğüs genliği). %55 ve üstü "karın nefesi" sayılır.
- **Nefes verme süresi:** tepe noktasından dinlenme seviyesine kadar geçen süre
- **Yumuşak başlangıç (Yelkenli):** sesin %10'dan %70 şiddete çıkma süresi ≥ 0,14 sn ise yumuşak, ayrıca sesin nefes verme evresinde başlaması

Eşikler `BreathSensor.cs`, `CandleGame.cs` ve `SailGame.cs` dosyalarının başındaki sabitlerde bulunuyor. Terapistinizin önerisine göre değiştirebilirsiniz.

## Veriler nerede?

Tüm profiller, oturumlar, ayarlar ve kalibrasyon tek bir dosyada tutulur:
`Application.persistentDataPath/stutterless_save.json`
(Windows: `%USERPROFILE%\AppData\LocalLow\<Şirket>\<Proje>\`). Tam yol Ayarlar ekranının altında yazar.
CSV dışa aktarma da aynı klasöre yazılır (Türkçe Excel için `;` ayraçlı, UTF-8).

## Windows için derleme

`File > Build Profiles` (2022'de `Build Settings`) → Windows → açık sahneyi listeye ekleyin → **Build**.

## Kod yapısı

```
Scripts/
  Core/     App (giriş noktası, ekran yöneticisi, animasyon), BreathSensor (seri port, kalibrasyon,
            nefes algılama), VoiceInput (mikrofon), Sfx (kodla üretilen sesler), Data (kayıt, rozetler,
            seri gün), Theme (renkler + kodla üretilen sprite'lar), Keys (klavye)
  UI/       UIKit (buton, kart, etiket yardımcıları), Widgets (durum etiketi, nefes göstergesi,
            bahçe, dalga ve çizgi grafik çizimleri)
  Screens/  Menü, profil, kalibrasyon, ayarlar, sonuç, ilerleme, veli paneli
  Games/    GameScreen (ortak iskelet), BalloonGame, CandleGame, SailGame, MelodyGame
```

Yeni bir oyun eklemek için `GameScreen`'den türetin. `BuildWorld` ve `Step` metotlarını yazıp
`MainMenuScreen.Build` içine bir `GameCard` satırı eklemeniz yeterli. Oturum kaydı, puan, sonuç ekranı ve rozetler otomatik çalışır.
