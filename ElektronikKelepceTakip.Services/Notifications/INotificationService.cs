namespace ElektronikKelepceTakip.Services.Notifications
{
    // Gönderilen bir mesajın kaydı
    public record SentNotification(DateTime Time, string RecipientName, string Phone, string Message);

    // Bildirim gönderme sözleşmesi.
    // Bugün simülasyon, yarın gerçek bir SMS servisi bu arayüzü uygulayabilir.
    public interface INotificationService
    {
        event Action<SentNotification>? NotificationSent;
        void SendSms(string recipientName, string phone, string message);
    }
}