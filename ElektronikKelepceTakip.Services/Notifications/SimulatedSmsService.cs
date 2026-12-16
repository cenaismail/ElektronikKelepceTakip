namespace ElektronikKelepceTakip.Services.Notifications
{
    // Gerçek SMS göndermez, mesajları kaydeder ve ekranda gösterilmek üzere olay fırlatır
    public class SimulatedSmsService : INotificationService
    {
        public List<SentNotification> History { get; } = new();

        public event Action<SentNotification>? NotificationSent;

        public void SendSms(string recipientName, string phone, string message)
        {
            var notification = new SentNotification(DateTime.Now, recipientName, phone, message);
            History.Add(notification);
            NotificationSent?.Invoke(notification);
        }
    }
}