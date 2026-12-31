using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

// Draws a one-page certificate with QuestPDF, an open-source PDF library.
// Its Community license is free for individuals, open-source projects and companies under 1 million dollars of yearly revenue.
public static class CertificatePdf
{
    public static byte[] Create(string studentName, string courseTitle, DateTime completedAt)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.Letter.Landscape());
                page.Margin(60);
                page.Content().AlignMiddle().Column(column =>
                {
                    column.Spacing(14);
                    column.Item().AlignCenter().Text("Certificate of Completion").FontSize(34).Bold();
                    column.Item().AlignCenter().Text("This certifies that").FontSize(16);
                    column.Item().AlignCenter().Text(studentName).FontSize(30).SemiBold();
                    column.Item().AlignCenter().Text("has completed the course").FontSize(16);
                    column.Item().AlignCenter().Text(courseTitle).FontSize(24);
                    column.Item().AlignCenter().Text(completedAt.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)).FontSize(14);
                    column.Item().AlignCenter().Text("Learning Portal").FontSize(14).Italic();
                });
            });
        });

        return document.GeneratePdf();
    }
}
