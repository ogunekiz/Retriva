# Retriva - Kurumsal Akıllı RAG & Semantic Cache Asistanı

Retriva, kurumsal belgeleri (PDF, Word vb.) departman bazlı güvenli bir şekilde işleyen, LLM (Large Language Model) maliyetlerini ve hız sınırlarını (Rate Limit) optimize etmek amacıyla gelişmiş **Semantic Cache** ve **Query Rewriting** mekanizmaları barındıran hibrit bir **RAG (Retrieval-Augmented Generation)** asistanıdır.

Proje, hem lokalde Docker üzerinde tamamen ücretsiz koşan açık kaynaklı modelleri (Ollama/Llama3) hem de bulut tabanlı kurumsal servisleri (Google Gemini AI) tek bir bayrakla yönetebilen hibrit bir mimariye sahiptir.

<img width="2531" height="1282" alt="image" src="https://github.com/user-attachments/assets/32cec2da-9cd5-4e1c-9f4b-3def1d5c3116" />

---

## 🚀 Öne Çıkan Özellikler & Mimari Mimari

* **Çift Vektör Stratejisi (Double Embedding System):**
    * **Ham Vektör:** Kullanıcının doğal dilde sorduğu ham soru vektörleştirilerek RAG döküman aramasında kullanılır. Böylece yan kelimeler (ek ödeme, formül vb.) kaybolmaz.
    * **Standart Vektör:** Soru LLM tarafından temizlendikten sonra vektörleştirilerek **Semantic Cache** kontrolünde kullanılır. Farklı soru kalıplarının aynı önbelleğe vurmasını sağlar.
* **Akıllı Niyet Analizi & Erken Yetki Kontrolü (Intent & Domain Verification):**
    * Kullanıcı sorusu veritabanına gitmeden önce LLM tarafından analiz edilerek hangi departmanı (HR, Finance, IT vb.) ilgilendirdiği tespit edilir.
    * Eğer kullanıcının JWT (Token) departmanı ile sorunun niyet departmanı uyuşmuyorsa, veritabanına ve buluta gereksiz yük bindirilmeden kapıda **HTTP 403 Forbidden** fırlatılır.
* **Kurumsal Semantic Cache (PostgreSQL + pgvector):**
    * Aynı anlama gelen farklı sorular (Örn: "Maaş ne zaman yatar?" ve "Maaş ödeme günleri nedir?") tek bir standart paydada birleştirilir ve `< 0.20` kosinüs mesafesiyle önbellekten saniyeler içinde yanıtlanır.
* **429 Too Many Requests Koruması (Exponential Backoff):**
    * Bulut API'lerinin hız sınırlarına takılmamak için **Üstel Geri Çekilme (Retry)** mekanizması entegre edilmiştir. Hata durumunda sistem akıllıca bekleyip isteği yineler.
* **Hibrit LLM Desteği (isUseLocalLLM):**
    * `appsettings.json` üzerinden tek bir konfigürasyon ile tüm cevaplama motoru Docker üzerindeki lokal **Ollama (Llama3)** modeline veya buluttaki **Google Gemini AI**'a yönlendirilebilir.

---

## 🛠️ Kullanılan Teknolojiler

### Backend
* **.NET 8 Web API** (C#)
* **Entity Framework Core** & PostgreSQL (`pgvector` eklentisi ile vektör veri tabanı)
* **Microsoft.Extensions.AI** (Yeni nesil standart AI soyutlamaları)
* **Microsoft.Extensions.AI.Ollama** & **OllamaSharp**
* **GoogleAIGeminiChatCompletionService**

### Frontend
* **Angular 20**
* **RxJS** & **HttpClient**

---

## 📦 Kurulum ve Çalıştırma

### 1. Ön Gereksinimler
* Bilgisayarınızda .NET 8 SDK, Node.js (v18+) ve Docker Desktop kurulu olmalıdır.

### 2. Docker Üzerinde Yerel Yapay Zeka (Ollama) Kurulumu
Eğer projeyi tamamen lokalde ücretsiz ve sınırsız test etmek istiyorsanız aşağıdaki adımları takip edin:

```bash
# 1. Docker üzerinde önce aşağıdaki kodu uygulayın ve sonra Ollama konteynerini başlatın
Powershell üzerinde Retriva.Docker klasörüne gidin, ardından docker-compose up -d komutu ile ilgili araçları ayağa kaldırın.

Ardından aşağıdaki kodu çalıştırın;
docker run -d -v ollama:/root/.ollama -p 11434:11434 --name retriva_rag_ollama ollama/ollama

# 2. Konteyner içerisine girerek Llama3 modelini indirin
docker exec -it retriva_rag_ollama ollama run llama3
```
### 3. Backend (API) Yapılandırması
Retriva.API/appsettings.json dosyasını kendi ortamınıza göre düzenleyin:

```bash
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=rag_db;Username=rag_user;Password=your_password"
  },
  "AIConfig": {
    "IsUseLocalLLM": true, 
    "LocalModelId": "llama3",
    "LocalEndpoint": "http://localhost:11434"
  },
  "Gemini": {
    "ApiKey": "YOUR_GEMINI_API_KEY_HERE"
  }
}
```
### Not: IsUseLocalLLM değeri true ise Docker üzerindeki yerel model, false ise buluttaki Google Gemini AI aktif olur.

Backend'i ayağa kaldırmak için:

```bash
cd Retriva.API
dotnet ef database update
dotnet run
```
4. Frontend (Angular) Yapılandırması

Projenin frontend dizinine geçerek bağımlılıkları yükleyin ve uygulamayı başlatın:

```bash
cd Retriva.UI
npm install
ng serve --open
```
Uygulama varsayılan olarak http://localhost:4200 adresinde çalışacaktır.

🛡️ Güvenlik ve Hata Yönetimi

    HTTP 403 Forbidden: Yetkiniz olmayan (JWT Token'ınızdaki departman ile örtüşmeyen) dökümanları sorgulamaya çalıştığınızda frontend arayüzünde doğrudan güvenli servis koruması mesajı gösterilir.

    Global Hata Yönetimi: Angular tarafındaki güçlü subscribe mimarisi sayesinde, backend'den dönen tüm ham metin hataları veya nesne hataları süzülerek kullanıcıya temiz arayüz bildirimleri olarak yansıtılır.
