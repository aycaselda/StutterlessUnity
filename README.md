# Stutterless

**Stutterless**, kekemeliği olan çocuklar için geliştirilmiş, donanım destekli bir nefes ve konuşma akıcılığı (biyogeri bildirim) uygulamasıdır.
Göğüs ve karın kemerlerindeki yük hücreleri (HX711 + ESP32) nefesi ölçer; oyunlar diyafram (karın) nefesini, uzun ve kontrollü nefes vermeyi
ve konuşmaya yumuşak başlangıcı ödüllendirir.

## Depo yapısı

```
Assets/Stutterless/Scripts/   Unity uygulaması (C#)
  Core/      Giriş noktası, sensör okuma ve nefes algılama, mikrofon, kayıt sistemi
  UI/        Arayüz yardımcıları, grafikler, bahçe görünümü
  Screens/   Menü, profil, kalibrasyon, ayarlar, sonuç, ilerleme, veli paneli
  Games/     Sıcak Hava Balonu, Mum, Yelkenli, Melodiden Konuşmaya
Assets/StreamingAssets/audio/ Melodiden Konuşmaya ses kayıtları
python/                       İlk prototip (Tkinter oyunları ve Matplotlib sensör grafiği)
KURULUM.md                    Unity kurulum ve kullanım rehberi
```

## Oyunlar

| Oyun | Çalıştırdığı beceri |
|---|---|
| Sıcak Hava Balonu | Diyafram (karın) nefesi: karından alınan nefes brülörü güçlü yakar |
| Mum | Uzun ve yavaş nefes verme: mum sönmeden alev dans etmeli |
| Yelkenli | Yumuşak başlangıç (easy onset): ses nefes verirken başlamalı ve yavaşça yükselmeli (mikrofon) |
| Melodiden Konuşmaya | Cümleyi ezgiden günlük konuşmaya aşama aşama taşıma |

Uygulamada ayrıca profil sistemi, sensör kalibrasyonu, çocuk için ilerleme ekranı (bahçe ve rozetler) ve
PIN korumalı veli/terapist paneli (grafikler, CSV dışa aktarma) bulunur.

## Donanım

- ESP32, 2 × HX711 (24-bit ADC), göğüs ve karın yük hücresi kemerleri
- USB seri, 115200 baud, her satırda `karın,göğüs` (ör. `8412345,8233456`)

## Unity ile çalıştırma

1. Unity Hub'da **Unity 6 (6000.x)** ile yeni bir **Universal 2D** projesi oluşturun ya da bu depoyu proje klasörü olarak açın.
2. `Assets/Stutterless` klasörü projede olsun.
3. `Project Settings > Player > Api Compatibility Level` ayarını **.NET Framework** yapın (seri port için).
4. Herhangi bir sahnede **Play**'e basın. Uygulama kendini kurar.

Sensör olmadan **Klavye** ya da **Simülasyon** modunda denenebilir. Ayrıntılar için [KURULUM.md](KURULUM.md).

## Python prototipi

```
pip install pyserial matplotlib
python python/breathing_balloon.py              # klavye modu
python python/breathing_balloon.py --port COM5  # ESP32 ile
python python/sensor_graph.py                   # canlı sensör grafiği
```
