# YMH219-Chatbot

Yerel çalışan bir büyük dil modeliyle (LLM) sohbet eden Windows Forms uygulaması. Konuşma geçmişi tutularak modelin önceki mesajların bağlamını koruması sağlanır. Nesne Tabanlı Programlama (YMH 219) dersi uygulama ödevidir.

## Kullanılan Teknolojiler

- C#
- .NET (Windows Forms)
- `HttpClient` ile POST isteği ve JSON gövde (`System.Net.Http.Json`)
- `System.Text.Json` ile JSON çözümleme
- `async` / `await` (arayüz donmaz)
- **Model tercihi:** [Ollama](https://ollama.com) ile yerel çalışan `gemma3:4b` modeli. Bulut API kullanılmadığı için API anahtarı yoktur.
- Visual Studio
- Git / GitHub

## Kurulum ve Çalıştırma

1. [Ollama](https://ollama.com)'yı kurun ve modeli indirin:

   ```
   ollama pull gemma3:4b
   ```

2. Depoyu klonlayın:

   ```
   git clone https://github.com/250541132-cloud/YMH219-Chatbot.git
   ```

3. `YMH219-Chatbot.slnx` dosyasını Visual Studio ile açın.
4. Ollama'nın çalıştığından emin olun (varsayılan adres: `http://localhost:11434`).
5. **F5** tuşuyla projeyi çalıştırın.

Gereksinim: Windows, .NET SDK, Ollama ve indirilmiş bir model.

## Nasıl Kullanılır

1. Alttaki kutuya mesajı yazıp **Enter** veya **Gönder**'e basın.
2. Bot cevabı sohbet alanında görünür, önceki mesajları hatırlar.
3. **Geçmişi Temizle** ile konuşmayı sıfırlayın, **Sohbeti Kaydet** ile .txt dosyasına yazın.
4. Üstteki listeden veya yazarak farklı bir model seçebilirsiniz.

## Temel Özellikler

- Kullanıcı mesajı gönderme ve bot cevabını gösterme
- Konuşma geçmişinin koleksiyonla (`List<ChatTurn>`) tutulması, her istekte modele gönderilmesi (bağlam yönetimi)
- Bota sistem talimatı ile ders asistanı rolü verilmesi
- Model seçimi, geçmişi temizleme ve sohbeti dosyaya kaydetme
- İstek sürerken arayüz donmaz
- Servise erişilemediğinde anlaşılır hata mesajı, uygulama çökmez
- Nesne tabanlı yapı: `ChatServisi` (sohbet mantığı), `ChatTurn`, `ChatHatasi`, `Form1` (arayüz)

## Ekran Görüntüleri

### Bağlamı koruyan sohbet

![Sohbet](screenshots/sohbet.png)

### Servise erişilemediğinde hata mesajı

![Hata](screenshots/hata.png)

### Hata sohbet alanında da gösterilir

![Hata 2](screenshots/hata2.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Cevap kalitesi ve hızı seçilen modele ve bilgisayar donanımına bağlıdır.
- Cevaplar akış (stream) olarak değil, tamamlandıktan sonra gösterilir.
- Çok uzun konuşmalarda modelin bağlam sınırı aşılabilir.

## Öğrenci

Ad Soyad: Esmanur Ulu

Öğrenci No: 250541132
