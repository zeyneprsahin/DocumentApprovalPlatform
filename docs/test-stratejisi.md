# Test Stratejisi

## 1. Amaç

Sistemin fonksiyonel doğruluğunu, güvenliğini, asenkron güvenilirliğini ve hata toleransını doğrulamak.

## 2. Test Araçları

- xUnit
- ASP.NET Core WebApplicationFactory
- Testcontainers
- Gerçek PostgreSQL
- Gerçek RabbitMQ
- Docker Compose
- Swagger

## 3. Unit Test Senaryoları
Tablolar halinde:

| ID | Senaryo | Beklenen Sonuç |
|---|---|---|
| UT-01 | Yeni belge oluşturma | Pending onay durumu |
| UT-02 | Geçerli onay işlemi | Approved |
| UT-03 | Gerekçesiz ret | İşlem reddedilir |
| UT-04 | Yeni sürüm oluşturma | Sürüm artar, onay sıfırlanır |
| UT-05 | Pending → Processing | Başarılı |
| UT-06 | Processing → Completed | Başarılı |
| UT-07 | Pending → Completed | Geçersiz geçiş |
| UT-08 | Başarısız işi yeniden deneme | Sınır içinde başarılı |
| UT-09 | Retry sınırını aşma | İşlem reddedilir |
| UT-10 | Completed işi tekrar başlatma | Geçersiz geçiş |
| UT-11 | Onay kaydı oluşturma | Geçmiş korunur |
| UT-12 | İşlenmemiş belgeyi onaylama | İşlem reddedilir |
| UT-13 | Kullanıcının kendi belgesini onaylaması | İşlem reddedilir |
| UT-14 | Yetkisiz onaycı | İşlem reddedilir |

## 4. Integration Test Senaryoları

| ID | Senaryo | Beklenen Sonuç |
|---|---|---|
| IT-01 | Kullanıcı kayıt ve giriş | Geçerli JWT |
| IT-02 | Geçerli PDF yükleme | Belge ve outbox kaydı |
| IT-03 | Geçerli PNG yükleme | Belge ve outbox kaydı |
| IT-04 | Uçtan uca kuyruk işleme | Completed ve metadata |
| IT-05 | Yeni sürüm yükleme | Önceki sürüm korunur |
| IT-06 | Yetkili onay | Approved ve geçmiş kaydı |
| IT-07 | Gerekçeli ret | Rejected ve geçmiş kaydı |
| IT-08 | Yetkili dosya indirme | Doğru dosya içeriği |
| IT-09 | Container yeniden oluşturma | Kalıcı veriler korunur |

## 5. Güvenlik Testleri

| ID | Senaryo | Beklenen Sonuç |
|---|---|---|
| ST-01 | Token olmadan belgeye erişim | HTTP 401 |
| ST-02 | Başkasının belgesine erişim | HTTP 403 veya 404 |
| ST-03 | Yetkisiz onay işlemi | HTTP 403 veya 404 |
| ST-04 | Sahte PDF uzantısı | Dosya reddedilir |
| ST-05 | Boyut sınırını aşan dosya | HTTP 413 |
| ST-06 | Path traversal içeren dosya adı | Güvenli biçimde reddedilir veya etkisizleştirilir |
| ST-07 | Geçersiz JWT | HTTP 401 |
| ST-08 | Kullanıcının Admin rolü istemesi | Yetki yükseltme engellenir |
| ST-09 | Yetkisiz onay geçmişi sorgulama | HTTP 403 veya 404 |

## 6. Failure Test Senaryoları

| ID | Senaryo | Beklenen Sonuç |
|---|---|---|
| FT-01 | RabbitMQ kapalıyken belge yükleme | Outbox kaydı korunur |
| FT-02 | RabbitMQ tekrar başlatma | Bekleyen mesaj yayınlanır |
| FT-03 | Duplicate message | Tek tutarlı işlem sonucu |
| FT-04 | Worker işlem sırasında durdurulur | İş kurtarılır ve tamamlanır |
| FT-05 | Bozuk dosya işleme | Kontrollü Failed durumu |
| FT-06 | Retry sınırının dolması | Dead-letter queue |
| FT-07 | Eşzamanlı onay ve ret | Yalnızca bir karar kabul edilir |
| FT-08 | Eşzamanlı sürüm güncelleme | Çelişkili sürüm oluşmaz |
| FT-09 | İki Worker instance | İşler paylaşılır, tutarlılık korunur |
| FT-10 | Outbox yayını sonrası publisher çökmesi | Tekrar teslim güvenli biçimde yönetilir |

## 7. Kanıt Yönetimi

Test sonuçları docs/kanit dizininde saklanacaktır.

Her test için kullanılan ortam, tarih, beklenen sonuç, gerçek sonuç ve ilgili commit kaydedilecektir.

Testler gerçekten çalıştırılmadan başarılı olarak işaretlenmeyecektir.

## 8. CI Politikası

GitHub Actions içerisinde restore, build ve test işlemleri çalıştırılacaktır.

Başarısız test durumunda Docker image yayınlama aşamasına geçilmeyecektir.