# Sistem Mimarisi

## 1. Mimari Yaklaşım

Projede Clean Architecture ilkelerinden yararlanan katmanlı bir mimari kullanılacaktır. İş kuralları altyapı teknolojilerinden ayrılacaktır.

## 2. Katmanlar

| Katman | Sorumluluk |
|---|---|
| Domain | Entity, enum, durum geçişleri ve domain invariant'ları |
| Application | Kullanım senaryoları, DTO ve servis sözleşmeleri |
| Infrastructure | PostgreSQL, EF Core, Identity, RabbitMQ ve dosya depolama |
| API | HTTP endpoint'leri, kimlik doğrulama ve yetkilendirme |
| Worker | Kuyruk tüketimi, dosya doğrulama ve metadata üretimi |
| UnitTests | Domain ve uygulama kurallarının test edilmesi |
| IntegrationTests | Gerçek altyapı ve uçtan uca akış testleri |

## Bağımlılık Yönü

Application, Domain katmanına bağımlıdır.

Infrastructure, Application ve Domain katmanlarına bağımlıdır.

API ve Worker, Application ile Infrastructure katmanlarına bağımlıdır.

Domain katmanı dış altyapı bileşenlerine bağımlı değildir.

## Kullandıklarım

- C# ve ASP.NET Core
- Entity Framework Core
- PostgreSQL
- ASP.NET Core Identity
- JWT Bearer Authentication
- RabbitMQ
- .NET Worker Service
- Docker ve Docker Compose
- xUnit
- Testcontainers
- GitHub Actions

## Belge İşleme Akışı

1. Kullanıcı kimlik doğrulamasından geçer.
2. API dosya boyutunu, adını, türünü ve erişim yetkisini doğrular.
3. Dosya güvenli depolama alanına kaydedilir.
4. Belge, sürüm ve outbox kayıtları aynı veritabanı transaction'ında oluşturulur.
5. API istemciye kabul edilen işin kimliğini döndürür.
6. Outbox Publisher yayınlanmamış mesajları tespit eder.
7. Mesaj RabbitMQ kuyruğuna gönderilir.
8. Worker mesajı teslim alır.
9. Worker işlemin daha önce tamamlanıp tamamlanmadığını kontrol eder.
10. Dosya içeriği doğrulanır ve SHA-256 hash üretilir.
11. Metadata ve işlem sonucu PostgreSQL'e kaydedilir.
12. Veritabanı işlemi başarıyla tamamlandıktan sonra mesaj acknowledge edilir.
13. Kullanıcı API üzerinden işlem durumunu sorgular.
14. Yetkili onaycı işlenen belgeyi onaylar veya reddeder.

## Domain Modeli

| Entity | Sorumluluk |
|---|---|
| ApplicationUser | Kullanıcı bilgileri |
| Document | Belge sahipliği ve güncel sürüm bilgisi |
| DocumentVersion | Sürüm, dosya metadata bilgisi ve işleme durumu |
| ApprovalRecord | Nihai karar ve karar geçmişi |
| DocumentAssignment | Belge ve yetkili onaycı ilişkisi |
| OutboxMessage | Güvenilir mesaj yayınlama kaydı |
| ProcessingAttempt | İşleme denemeleri ve hata geçmişi |

## Durum Modeli

Belge işleme durumları:

- Pending  - Processing   - Completed   - Failed

Geçerli geçişler:

- Pending → Processing
- Processing → Completed
- Processing → Failed
- Failed → Pending: Retry sınırı aşılmadıysa.
- Processing → Processing: Yalnızca güvenli recovery prosedürüyle, önceki işlemin sahipliği sona erdiğinde.

Completed durumundaki işlem yeniden yürütülmemelidir.

Onay durumları:  - Pending  - Approved  - Rejected

Bir belge sürümü yalnızca başarıyla işlendiğinde onay kararına uygun hale gelir.Yeni sürüm yeni bir onay süreci başlatır. Eski sürümün karar kayıtları korunur.

## Dosya Depolama

Dosyalar kalıcı Docker volume içerisinde saklanacaktır. Veritabanı dosya içeriğini değil, güvenli depolama anahtarını ve metadata bilgilerini saklayacaktır. Fiziksel dosyalar doğrudan public web dizininden sunulmayacaktır. Dosya sistemi ve veritabanı ortak transaction kullanamadığı için başarısız kayıt işlemlerinde telafi edici silme ve sahipsiz dosya temizleme prosedürü uygulanacaktır.

## Güvenilirlik

- Transactional Outbox
- Publisher Confirmation
- Durable Queue
- Persistent Message
- Manual Acknowledgement
- Idempotent Processing
- Bounded Retry
- Dead-Letter Queue
- Optimistic Concurrency Control

##  Güvenlik

Kimlik doğrulama JWT ile sağlanacaktır. Rol bazlı kontroller kaynak bazlı erişim denetimleriyle desteklenecektir. Dosya boyutu, uzantı, imza ve içerik doğrulaması yapılacaktır. Parolalar, token'lar ve hassas içerikler loglanmayacaktır. Hata cevaplarında dahili exception detayları istemciye gösterilmeyecektir.

##  Ölçeklenme Riskleri

- Birden fazla Worker'ın aynı işi işlemeye çalışması
- Outbox Publisher tarafından tekrar mesaj yayınlanması
- Büyük dosyaların disk ve bellek tüketimi
- PostgreSQL bağlantı havuzu kapasitesi
- RabbitMQ kuyruk büyümesi
- Ortak dosya depolama alanının farklı sunucular arasında paylaşılması
- İşlem ve onay taleplerinin eşzamanlı güncelleme oluşturması

İlk sürüm tek sunucuda Docker Compose ile çalışacak şekilde tasarlanacaktır. Çok sunuculu dağıtımda paylaşımlı nesne depolama ve dağıtık altyapı seçenekleri ayrıca değerlendirilmelidir.

##  Gözlemlenebilirlik

API ve Worker boyunca correlation ID kullanılacaktır. Structured logging ile belge kimliği, sürüm kimliği, mesaj kimliği ve işlem sonucu takip edilecektir. Health endpoint'leri servislerin canlılık ve hazır olma durumlarını gösterecektir.

## Alternatif Mimari

Tek katmanlı uygulama başlangıçta daha kolay geliştirilebilir ancak altyapı bağımlılıklarının iş kurallarıyla karışmasına neden olabilir. Mikroservis mimarisi bağımsız dağıtım avantajı sunar ancak bu proje için dağıtık transaction ve operasyon yönetimi maliyetini artırır.

Bu nedenle katmanlı API ve bağımsız Worker yaklaşımı seçilmiştir.



## Sistem Mimarisi Diyagramı

```mermaid
flowchart TD
    U[Web Client] --> API[ASP.NET Core API]
    API --> APP[Application Layer]
    APP --> DOM[Domain Layer]
    API --> INF[Infrastructure]
    INF --> PG[(PostgreSQL)]
    INF --> FS[(Document Volume)]
    PUB[Outbox Publisher] --> PG
    PUB --> MQ[RabbitMQ]
    MQ --> W1[Worker Instance 1]
    MQ --> W2[Worker Instance 2]
    W1 --> PG
    W2 --> PG
    W1 --> FS
    W2 --> FS
```
##  Dosya Yükleme ve Belge Yönetimi

Dosyalar IFileStorage ve LocalFileStorage kullanılarak güvenli bir depolama dizininde saklanır. Yükleme sırasında dosya boyutu, boş dosya, uzantı, magic bytes ve depolama yolu kontrolleri yapılır. Dosyalara benzersiz GUID tabanlı isimler verilir.

Belge, belge sürümü ve outbox kayıtları tek PostgreSQL transaction'ında kaydedilir. Yükleme işlemi HTTP 202 Accepted cevabı döndürür. Ayrıntılı dosya doğrulama ve işleme işlemleri Worker tarafından gerçekleştirilir.

##  Kaynak Bazlı Yetkilendirme

DocumentAccessService, kullanıcıların yalnızca yetkili oldukları belgelere erişmesini sağlar. DocumentAssignment, belge ve onaycı ilişkisini saklar. Yetkilendirme sırasında güncel kullanıcı rolleri ve belge atamaları kontrol edilir. Yetkisiz isteklere HTTP 404 döndürülür. Admin rolü tek başına belge indirme yetkisi sağlamaz.

## Dosya Depolama Sınırlamaları

Dosya sistemi PostgreSQL transaction'ına dahil olmadığından veritabanı hatalarında sahipsiz dosyalar oluşabilir. Kesin olarak geri alınan eşzamanlılık işlemlerinde dosya silinir, commit sonucunun belirsiz olduğu durumlarda ise korunur. Sahipsiz dosyaların temizlenmesi daha sonra ele alınacaktır.

Maksimum dosya boyutu 10 MiB'dır. Bellek tabanlı yükleme, yoğun trafik altında kaynak tüketimini artırabilir. Yalnızca içerik doğrulaması başarılı olan belge sürümleri indirilebilir.