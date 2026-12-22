using System.IO;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ElektronikKelepceTakip.Reports
{
    // Tüm PDF raporlarının ortak atası.
    // Sayfa düzeni, üst bilgi (logo, başlık) ve alt bilgi (sayfa numarası) burada bir kez yazılır;
    // her rapor sadece kendi içeriğini (ComposeContent) ve başlığını verir. → Kalıtım + soyut metot
    public abstract class ReportDocumentBase : IDocument
    {
        // Rapor renkleri (PDF açık zeminli: yazdırılabilir olsun diye)
        protected const string TextColor = "#1F2937";
        protected const string MutedColor = "#6B7280";
        protected const string LineColor = "#E5E7EB";
        protected const string HeaderBack = "#F3F4F6";
        protected const string AccentColor = "#185FA5";
        protected const string CriticalColor = "#C0392B";
        protected const string WarningColor = "#D68910";
        protected const string InfoColor = "#B7950B";

        protected abstract string Title { get; }
        protected abstract string Subtitle { get; }
        protected abstract DateTime CreatedAt { get; }
        protected abstract string OfficerName { get; }

        // Her rapor kendi içeriğini burada çizer
        protected abstract void ComposeContent(IContainer container);

        public DocumentMetadata GetMetadata() => new()
        {
            Title = Title,
            Author = "Elektronik Kelepçe Takip Merkezi",
            CreationDate = CreatedAt
        };

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily(ReportFonts.Family).FontColor(TextColor));

                page.Header().Element(ComposeHeader);
                page.Content().PaddingVertical(14).Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        private void ComposeHeader(IContainer container)
        {
            container.BorderBottom(1).BorderColor(AccentColor).PaddingBottom(8).Row(row =>
            {
                row.ConstantItem(34).Image(LogoPng());
                row.RelativeItem().PaddingLeft(10).Column(column =>
                {
                    column.Item().Text(Title).FontSize(15).SemiBold().FontColor(AccentColor);
                    column.Item().Text(Subtitle).FontColor(MutedColor);
                });
                row.ConstantItem(170).AlignRight().Column(column =>
                {
                    column.Item().AlignRight().Text("Elektronik Kelepçe Takip Merkezi").FontSize(8).SemiBold();
                    column.Item().AlignRight().Text($"Oluşturulma: {CreatedAt:dd.MM.yyyy HH:mm}").FontSize(8).FontColor(MutedColor);
                    column.Item().AlignRight().Text($"Hazırlayan: {OfficerName}").FontSize(8).FontColor(MutedColor);
                });
            });
        }

        private static void ComposeFooter(IContainer container)
        {
            container.BorderTop(0.5f).BorderColor(LineColor).PaddingTop(6).Row(row =>
            {
                row.RelativeItem().Text("GİZLİDİR · Bu belge kurgusal verilerle üretilmiş bir ders projesi çıktısıdır.")
                    .FontSize(7.5f).FontColor(MutedColor);
                row.ConstantItem(80).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(MutedColor));
                    text.Span("Sayfa ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }

        // =====================================================================
        // Alt sınıfların ortak kullandığı yardımcılar
        // =====================================================================
        protected static void SectionTitle(IContainer container, string text)
        {
            container.PaddingTop(6).PaddingBottom(4).Text(text).FontSize(11.5f).SemiBold().FontColor(AccentColor);
        }

        // Büyük sayı + altında açıklama (özet kutuları)
        protected static void StatBox(IContainer container, string label, string value, string color)
        {
            container.Border(0.5f).BorderColor(LineColor).Background(HeaderBack).Padding(8).Column(column =>
            {
                column.Item().Text(value).FontSize(17).SemiBold().FontColor(color);
                column.Item().Text(label).FontSize(8).FontColor(MutedColor);
            });
        }

        protected static IContainer HeaderCell(IContainer container) =>
            container.Background(HeaderBack).BorderBottom(0.5f).BorderColor(LineColor).PaddingVertical(4).PaddingHorizontal(5);

        protected static IContainer BodyCell(IContainer container) =>
            container.BorderBottom(0.5f).BorderColor(LineColor).PaddingVertical(4).PaddingHorizontal(5);

        protected static string SeverityColor(AlarmSeverity severity) => severity switch
        {
            AlarmSeverity.Critical => CriticalColor,
            AlarmSeverity.Warning => WarningColor,
            _ => InfoColor
        };

        protected static string SeverityText(AlarmSeverity severity) => severity switch
        {
            AlarmSeverity.Critical => "Kritik",
            AlarmSeverity.Warning => "Uyarı",
            _ => "Bilgi"
        };

        // Gizlilik: mağdurun sadece baş harfleri
        protected static string Initials(string firstName, string lastName) =>
            $"{FirstLetter(firstName)}. {FirstLetter(lastName)}.";

        private static string FirstLetter(string text) =>
            string.IsNullOrWhiteSpace(text) ? "?" : text.Trim()[0].ToString().ToUpper();

        // Gizlilik: TC numarasının ortası gizlenir → 100******05
        protected static string MaskTcNo(string tcNo) =>
            tcNo.Length == 11 ? $"{tcNo[..3]}******{tcNo[^2..]}" : "***";

        // Uygulama logosunu PDF'e koymak için PNG'ye çevir
        private static byte[] LogoPng()
        {
            using var logo = IconFactory.Logo(96);
            using var stream = new MemoryStream();
            logo.Save(stream, System.Drawing.Imaging.ImageFormat.Png);   // QuestPDF'te de ImageFormat var: tam adını yazıyoruz
            return stream.ToArray();
        }
    }
}
