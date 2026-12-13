using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Core.Security;
using ElektronikKelepceTakip.Data;
using static System.Net.Mime.MediaTypeNames;

namespace ElektronikKelepceTakip.Services.Auth
{
    public record LoginResult(bool Success, Officer? Officer, string ErrorMessage);

    public class AuthService
    {
        private const int MaxFailedAttempts = 3;
        private const int LockoutMinutes = 5;
        private const string GenericError = "Sicil numarası ya da şifre hatalı.";

        public LoginResult Login(string badgeNumber, string password)
        {
            using var db = new AppDbContext();

            var officer = db.Officers.FirstOrDefault(o => o.BadgeNumber == badgeNumber);
            if (officer == null)
                return new LoginResult(false, null, GenericError);

            if (officer.IsLockedOut)
                return new LoginResult(false, null, $"Çok fazla hatalı deneme. Hesap {LockoutMinutes} dakikalığına kilitlendi.");

            if (!PasswordHasher.Verify(password, officer.PasswordHash))
            {
                officer.FailedLoginCount++;

                if (officer.FailedLoginCount >= MaxFailedAttempts)
                {
                    officer.LockoutEnd = DateTime.Now.AddMinutes(LockoutMinutes);
                    officer.FailedLoginCount = 0;
                }

                db.SaveChanges();
                return new LoginResult(false, null, GenericError);
            }

            // Başarılı giriş: sayaçları sıfırla ve log'a yaz
            officer.FailedLoginCount = 0;
            officer.LockoutEnd = null;
            db.LogEntries.Add(new LogEntry { Type = LogType.Login, Officer = officer, Note = "Sisteme giriş yapıldı." });
            db.SaveChanges();

            return new LoginResult(true, officer, string.Empty);
        }

        public void Logout(Officer officer)
        {
            using var db = new AppDbContext();
            db.LogEntries.Add(new LogEntry { Type = LogType.Logout, OfficerId = officer.Id, Note = "Sistemden çıkış yapıldı." });
            db.SaveChanges();
        }
    }
}