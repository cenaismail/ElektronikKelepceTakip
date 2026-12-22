using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Reports;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace ElektronikKelepceTakip.Reports
{
    // Dönem raporu: seçilen tarih aralığındaki alarmlar, müdahaleler ve mağdura giden mesajlar
    public class PeriodReportDocument : ReportDocumentBase
    {
        private readonly PeriodReportData _data;

        public PeriodReportDocument(PeriodReportData data)
        {
            _data = data;
        }

        protected override string Title => "Dönem Raporu";
        protected override string Subtitle => _data.From == _data.To
            ? $"{_data.From:dd.MM.yyyy}"
            : $"{_data.From:dd.MM.yyyy} – {_data.To:dd.MM.yyyy}";
        protected override DateTime CreatedAt => _data.CreatedAt;
        protected override string OfficerName => _data.OfficerName;

        protected override void ComposeContent(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(8);

                // --- Özet kutuları ---
                column.Item().Element(c => SectionTitle(c, "Özet"));
                column.Item().Row(row =>
                {
                    row.Spacing(8);
                    row.RelativeItem().Element(c => StatBox(c, "Kritik alarm", _data.CriticalAlarms.ToString(), CriticalColor));
                    row.RelativeItem().Element(c => StatBox(c, "Uyarı", _data.WarningAlarms.ToString(), WarningColor));
                    row.RelativeItem().Element(c => StatBox(c, "Görevli müdahalesi", _data.TotalInterventions.ToString(), AccentColor));
                    row.RelativeItem().Element(c => StatBox(c, "Mağdura otomatik mesaj", _data.VictimMessages.ToString(), AccentColor));
                    row.RelativeItem().Element(c => StatBox(c, "Ort. müdahale süresi",
                        _data.AverageResponseMinutes == null ? "-" : $"{_data.AverageResponseMinutes:0.#} dk", TextColor));
                });

                if (_data.TotalAlarms == 0 && _data.TotalInterventions == 0)
                {
                    column.Item().PaddingTop(10).Text("Bu dönemde kayıtlı alarm ya da müdahale bulunmuyor.").FontColor(MutedColor);
                    return;
                }

                // --- Alarm türlerine göre dağılım ve müdahaleler yan yana ---
                column.Item().Row(row =>
                {
                    row.Spacing(16);
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Element(c => SectionTitle(c, "Alarm türlerine göre"));
                        left.Item().Element(ComposeAlarmTypes);
                    });
                    row.RelativeItem().Column(right =>
                    {
                        right.Item().Element(c => SectionTitle(c, "Müdahaleler"));
                        right.Item().Element(ComposeInterventions);
                    });
                });

                // --- Kişi bazında ---
                if (_data.People.Count > 0)
                {
                    column.Item().Element(c => SectionTitle(c, "Kişi bazında alarmlar"));
                    column.Item().Element(ComposePeople);
                }

                // --- Kritik alarmların listesi ---
                if (_data.CriticalList.Count > 0)
                {
                    column.Item().Element(c => SectionTitle(c, "Kritik alarmlar"));
                    column.Item().Element(ComposeCriticalList);
                }
            });
        }

        private void ComposeAlarmTypes(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.ConstantColumn(50);
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("Tür").SemiBold();
                    h.Cell().Element(HeaderCell).AlignRight().Text("Adet").SemiBold();
                });
                foreach (var pair in _data.AlarmsByType.OrderByDescending(p => p.Value))
                {
                    table.Cell().Element(BodyCell).Text(DisplayText.Of(pair.Key));
                    table.Cell().Element(BodyCell).AlignRight().Text(pair.Value.ToString());
                }
            });
        }

        private void ComposeInterventions(IContainer container)
        {
            if (_data.InterventionsByType.Count == 0)
            {
                container.Text("Bu dönemde müdahale kaydı yok.").FontColor(MutedColor);
                return;
            }

            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn();
                    c.ConstantColumn(50);
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("İşlem").SemiBold();
                    h.Cell().Element(HeaderCell).AlignRight().Text("Adet").SemiBold();
                });
                foreach (var pair in _data.InterventionsByType.OrderByDescending(p => p.Value))
                {
                    table.Cell().Element(BodyCell).Text(DisplayText.Of(pair.Key));
                    table.Cell().Element(BodyCell).AlignRight().Text(pair.Value.ToString());
                }
            });
        }

        private void ComposePeople(IContainer container)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn();
                    c.RelativeColumn();
                    c.RelativeColumn();
                });
                table.Header(h =>
                {
                    h.Cell().Element(HeaderCell).Text("Kişi").SemiBold();
                    h.Cell().Element(HeaderCell).AlignRight().Text("Kritik").SemiBold();
                    h.Cell().Element(HeaderCell).AlignRight().Text("Uyarı").SemiBold();
                    h.Cell().Element(HeaderCell).AlignRight().Text("Müdahale").SemiBold();
                });
                foreach (var person in _data.People)
                {
                    table.Cell().Element(BodyCell).Text(person.PersonName);
                    table.Cell().Element(BodyCell).AlignRight().Text(person.CriticalAlarms.ToString())
                        .FontColor(person.CriticalAlarms > 0 ? CriticalColor : TextColor);
                    table.Cell().Element(BodyCell).AlignRight().Text(person.WarningAlarms.ToString());
                    table.Cell().Element(BodyCell).AlignRight().Text(person.Interventions.ToString());
                }
            });
        }

        private void ComposeCriticalList(IContainer container)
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
                    h.Cell().Element(HeaderCell).Text("Kişi").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Tür").SemiBold();
                    h.Cell().Element(HeaderCell).Text("Açıklama").SemiBold();
                });
                foreach (var alarm in _data.CriticalList)
                {
                    table.Cell().Element(BodyCell).Text(alarm.StartTime.ToString("dd.MM HH:mm"));
                    table.Cell().Element(BodyCell).Text(alarm.MonitoredPerson?.FullName ?? "-");
                    table.Cell().Element(BodyCell).Text(DisplayText.Of(alarm.Type)).FontColor(CriticalColor);
                    table.Cell().Element(BodyCell).Text(alarm.Message);
                }
            });
        }
    }
}
