using MediCare.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MediCare.Services.Implementations
{
    /// <summary>Builds the prescription PDF through the service that checks ownership.</summary>
    public class PrescriptionPdfService : IPrescriptionPdfService
    {
        private readonly IPrescriptionService _prescriptionService;

        public PrescriptionPdfService(IPrescriptionService prescriptionService)
        {
            _prescriptionService = prescriptionService;
        }

        public async Task<byte[]?> GenerateAsync(int medicalRecordId)
        {
            var model = await _prescriptionService.GetPrintModelAsync(medicalRecordId);

            if (model == null)
                return null;

            var pdf = Document.Create(document =>
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(style => style.FontSize(12));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text("MediCare").Bold().FontSize(24);
                        column.Item().AlignCenter().Text("Medical Prescription").FontSize(16);
                        column.Item().PaddingTop(10).LineHorizontal(1);
                    });

                    page.Content().PaddingVertical(20).Column(column =>
                    {
                        column.Spacing(8);

                        column.Item().Text($"Prescription No: {model.PrescriptionId}");
                        column.Item().Text($"Date: {model.CreatedAt.ToLocalTime():dd/MM/yyyy}");

                        column.Item().Text(text =>
                        {
                            text.Span("Patient: ").Bold();
                            text.Span($"{model.PatientName} ({model.PatientAge} years)");
                        });

                        column.Item().Text(text =>
                        {
                            text.Span("Doctor: ").Bold();
                            text.Span(string.IsNullOrWhiteSpace(model.DoctorSpecialization)
                                ? $"Dr. {model.DoctorName}"
                                : $"Dr. {model.DoctorName} - {model.DoctorSpecialization}");
                        });

                        if (!string.IsNullOrWhiteSpace(model.Diagnosis))
                        {
                            column.Item().Text(text =>
                            {
                                text.Span("Diagnosis: ").Bold();
                                text.Span(model.Diagnosis);
                            });
                        }

                        column.Item().PaddingTop(12).Text("Prescribed Medicines").Bold().FontSize(16);

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Medicine").Bold();
                                header.Cell().Element(CellStyle).Text("Dosage").Bold();
                                header.Cell().Element(CellStyle).Text("Frequency").Bold();
                                header.Cell().Element(CellStyle).Text("Duration").Bold();
                            });

                            foreach (var item in model.Items)
                            {
                                table.Cell().Element(CellStyle).Text(item.MedicationName);
                                table.Cell().Element(CellStyle).Text(item.Dosage);
                                table.Cell().Element(CellStyle).Text(item.Frequency);
                                table.Cell().Element(CellStyle).Text(item.Duration);
                            }
                        });

                        if (model.Items.Any(i => !string.IsNullOrWhiteSpace(i.Instructions)))
                        {
                            column.Item().PaddingTop(12).Text("Instructions").Bold().FontSize(16);

                            foreach (var item in model.Items.Where(i => !string.IsNullOrWhiteSpace(i.Instructions)))
                                column.Item().Text($"{item.MedicationName}: {item.Instructions}");
                        }

                        column.Item().PaddingTop(40).AlignRight()
                            .Text("Doctor's signature: ______________________");
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("MediCare - Page ");
                        text.CurrentPageNumber();
                    });
                });
            });

            return pdf.GeneratePdf();
        }

        private static IContainer CellStyle(IContainer container) =>
            container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
    }
}