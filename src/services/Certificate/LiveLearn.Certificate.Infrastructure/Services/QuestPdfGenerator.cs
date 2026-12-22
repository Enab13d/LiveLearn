using System.Globalization;
using LiveLearn.Certificate.Application.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LiveLearn.Certificate.Infrastructure.Services;


// One landscape A4 page. Uses QuestPDF's bundled default font, so the container needs no system fonts.
internal sealed class QuestPdfGenerator : IPdfGenerator
{
    public byte[] Generate(CertificatePdfContent content) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.PageColor(Colors.White);

            page.Content()
                .Border(3).BorderColor(Colors.Blue.Darken3)
                .Padding(50)
                .AlignMiddle()
                .Column(column =>
                {
                    column.Spacing(18);

                    column.Item().AlignCenter().Text("LiveLearn").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                    column.Item().AlignCenter().Text("Certificate of Completion").FontSize(36).Bold();
                    column.Item().AlignCenter().Text("This certifies that").FontSize(14).FontColor(Colors.Grey.Darken2);
                    column.Item().AlignCenter().Text(content.StudentName).FontSize(30).SemiBold();
                    column.Item().AlignCenter().Text("has successfully completed the course").FontSize(14).FontColor(Colors.Grey.Darken2);
                    column.Item().AlignCenter().Text(content.CourseTitle).FontSize(22).SemiBold();

                    column.Item().PaddingTop(30).Row(row =>
                    {
                        row.RelativeItem().Text($"Issued {content.IssuedAt.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}")
                            .FontSize(11).FontColor(Colors.Grey.Darken1);
                        row.RelativeItem().AlignRight().Text($"Certificate ID {content.CertificateId}")
                            .FontSize(11).FontColor(Colors.Grey.Darken1);
                    });
                });
        })).GeneratePdf();
}
