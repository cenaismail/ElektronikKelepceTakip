using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.AI;
using ElektronikKelepceTakip.Services.Reports;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace ElektronikKelepceTakip.Reports
{
    // Kişi risk raporu: yükümlünün bilgileri, tedbir kararı, risk puanı, son 30 günün alarmları ve müdahaleleri
    public class PersonReportDocument : ReportDocumentBase
    {
        private readonly PersonReportData _data;

        public PersonReportDocument(PersonReportData data)
        {
            _data = data;
        }

        protected override string Title => "Kişi Risk Raporu";
        protected override string Subtitle => $"{_data.Person.FullName} · son 30 gün";
        protected override DateTime CreatedAt => _data.CreatedAt;
        protected override string OfficerName => _data.OfficerName;

        protected override void ComposeContent(IContainer container)
        {
            var risk = _data.Risk;

            container.Column(column =>
            {
                column.Spacing(8);

                // --- Kişi ve tedbir bilgileri yan yana ---
                column.Item().Row(row =>
                {
                    row.Spacing(16);
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Element(c => SectionTitle(c, "Kişi bilgileri"));
                        InfoLine(left, "Ad soyad", _data.Person.FullName);
                        InfoLine(left, "TC kimlik no", MaskTcNo(_data.Person.TcNo));
                        InfoLine(left, "Hukuki dayanak", DisplayText.Of(_data.Person.LegalBasis));
                        InfoLine(left, "Suç türü", _data.Person.CrimeType?.Name ?? "-");
                        InfoLine(left, "Takip durumu", DisplayText.Of(_data.Person.Status));
                        InfoLine(left, "Pil", $"%{_data.Person.BatteryLevel}");
                    });
                    row.RelativeItem().Column(right =>
                    {
                        right.Item().Element(c => SectionTitle(c, "Koruma tedbiri"));
                        if (_data.Order == null)
                        {
                            right.Item().Text("Aktif koruma tedbiri bulunmuyor.").FontColor(MutedColor);
                        }
                        else
                        {
                            var order = _data.Order;
                            InfoLine(right, "Korunan mağdur", Initials(order.Victim.FirstName, order.Victim.LastName));
                            InfoLine(right, "Yaklaşmama mesafesi", $"{order.MinDistanceMeters} m");
                            InfoLine(right, "Geçerlilik", $"{order.StartDate:dd.MM.yyyy} – {order.EndDate:dd.MM.yyyy}");
                            if (risk.CurrentDistanceMeters != null)
                                InfoLine(right, "Mağdura şu anki uzaklık", $"{risk.CurrentDistanceMeters:0} m");
                        }
                    });
                });

                // --- Risk puanı ---
                column.Item().Element(c => SectionTitle(c, "Risk değerlendirmesi"));
                column.Item().Row(row =>
                {
                    row.Spacing(8);
                    row.ConstantItem(110).Element(c => StatBox(c, "Risk puanı (100 üzerinden)", risk.Score.ToString(), LevelColor(risk.Level)));
                    row.ConstantItem(110).Element(c => StatBox(c, "Risk seviyesi", LevelText(risk.Level), LevelColor(risk.Level)));
                    row.RelativeItem().Element(ComposeFactors);
                });

                // --- Yapay zekâ yorumu (seçildiyse) ---
                if (_data.Narrative != null)
                {
                    column.Item().Element(c => SectionTitle(c, "Değerlendirme yorumu"));
                    column.Item().Border(0.5f).BorderColor(LineColor).Padding(8).Column(box =>
                    {
                        box.Item().Text(_data.Narrative.Text).LineHeight(1.35f);
                        box.Item().PaddingTop(6).Text($"Kaynak: {_data.Narrative.Source}. Puan kod tarafından hesaplanmış, yorum bu puana dayanılarak üretilmiştir.")
                            .FontSize(7.5f).FontColor(MutedColor);
                    });
                }

                // --- Son 30 günün alarmları ---
                column.Item().Element(c => SectionTitle(c, $"Son 30 günün alarmları ({_data.Alarms.Count})"));
                if (_data.Alarms.Count == 0)
                    column.Item().Text("Kayıtlı alarm yok.").FontColor(MutedColor);
                else
                    column.Item().Element(ComposeAlarms);

                // --- Müdahaleler ---
                column.Item().Element(c => SectionTitle(c, $"Görevli müdahaleleri ({_data.Interventions.Count})"));
                if (_data.Interventions.Count == 0)
                    column.Item().Text("Kayıtlı müdahale yok.").FontColor(MutedColor);
                else
                    column.Item().Element(ComposeInterventions);
            });
        }

        private static void InfoLine(ColumnDescriptor column, string label, string value)
        {
            column.Item().PaddingVertical(1.5f).Row(row =>
            {
                row.ConstantItem(120).Text(label).FontColor(MutedColor);
                row.RelativeItem().Text(value);
            });
        }

        private void ComposeFactors(IContainer container)
        {
            container.Border(0.5f).BorderColor(LineColor).Padding(8).Column(column =>
            {
                column.Item().PaddingBottom(3).Text("Puanı oluşturan etkenler").FontSize(8).SemiBold().FontColor(MutedColor);
                if (_data.Risk.Factors.Count == 0)
                    column.Item().Text("Belirgin bir risk etkeni yok.");

                foreach (var factor in _data.Risk.Factors)
                {
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"• {factor.Description}");
                        row.ConstantItem(32).AlignRight().Text($"+{factor.Points}").SemiBold();
                    });
                }
            });
        }

        private void ComposeAlarms(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(78);
                    c.ConstantColumn(50);
                    c.RelativeColumn(2);
                    c.RelativeColumn(4);
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("Zaman").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Seviye").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Tür").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Açıklama").SemiBold();
                });
                foreach (var alarm in _data.Alarms)
                {
                    table.Cell().Element(BodyCell).Text(alarm.StartTime.ToString("dd.MM HH:mm"));
                    table.Cell().Element(BodyCell).Text(SeverityText(alarm.Severity)).FontColor(SeverityColor(alarm.Severity));
                    table.Cell().Element(BodyCell).Text(DisplayText.Of(alarm.Type));
                    table.Cell().Element(BodyCell).Text(alarm.Message);
                }
            });
        }

        private void ComposeInterventions(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(78);
                    c.RelativeColumn(2);
                    c.RelativeColumn(2);
                    c.RelativeColumn(4);
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("Zaman").SemiBold();
                    h.Cell().Element(HeaderCell).Text("İşlem").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Görevli").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Not").SemiBold();
                });
                foreach (var log in _data.Interventions)
                {
                    table.Cell().Element(BodyCell).Text(log.Timestamp.ToString("dd.MM HH:mm"));
                    table.Cell().Element(BodyCell).Text(DisplayText.Of(log.Type));
                    table.Cell().Element(BodyCell).Text(log.Officer?.FullName ?? "Sistem");
                    table.Cell().Element(BodyCell).Text(log.Note);
                }
            });
        }

        private static string LevelText(RiskLevel level) => level switch
        {
            RiskLevel.High => "Yüksek",
            RiskLevel.Medium => "Orta",
            _ => "Düşük"
        };

        private static string LevelColor(RiskLevel level) => level switch
        {
            RiskLevel.High => CriticalColor,
            RiskLevel.Medium => WarningColor,
            _ => "#2E7D32"
        };
    }
}
