using DailyLedgerSystem.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;

namespace DailyLedgerSystem.Services
{
    public class PdfService : IPdfService
    {
        private readonly IMonthlyBillService _billService;
        private readonly ISettingsService _settingsService;
        private readonly IWebHostEnvironment _environment;

        public PdfService(
          IMonthlyBillService billService,
          ISettingsService settingsService,
          IWebHostEnvironment environment)
        {
            _billService = billService;
            _settingsService = settingsService;
            _environment = environment;
            QuestPDF.Settings.License = LicenseType.Community;
        }



        public async Task<byte[]> GenerateMonthlyBillPdfAsync(int monthlyBillId)
        {
            var primary = "#00B36B";
            var primaryDark = "#006B4A";
            var lightBg = "#F8FFF9";
            var danger = "#E63946";

            var detail = await _billService.GetBillDetailAsync(monthlyBillId);
            if (detail == null)
                throw new Exception("Bill not found.");

            var bill = detail.Bill;
            var customer = bill.Customer;
            var settings = await _settingsService.GetBusinessSettingsAsync();

            var invoiceNo = string.IsNullOrWhiteSpace(bill.InvoiceNumber)
                ? $"INV-{bill.Id:D4}"
                : bill.InvoiceNumber;

            byte[]? logoBytes = null;

            if (!string.IsNullOrWhiteSpace(settings.BusinessLogo))
            {
                var logoPath = Path.Combine(
                    _environment.WebRootPath,
                    settings.BusinessLogo.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));

                if (File.Exists(logoPath))
                    logoBytes = await File.ReadAllBytesAsync(logoPath);
            }

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(0);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header()
                        .Background(primaryDark)
                        .Padding(28)
                        .Row(row =>
                        {
                            row.RelativeItem().Row(leftRow =>
                            {
                                if (logoBytes != null)
                                {
                                    leftRow.ConstantItem(55)
                                        .Height(55)
                                        .Background(Colors.White)
                                        .Padding(4)
                                        .Image(logoBytes)
                                        .FitArea();

                                    leftRow.ConstantItem(12);
                                }

                                leftRow.RelativeItem().Column(col =>
                                {
                                    col.Item().Text(settings.BusinessName)
                                        .FontSize(24)
                                        .Bold()
                                        .FontColor(Colors.White);

                                    col.Item().PaddingTop(4)
                                        .Text($"{settings.BusinessAddress} • {settings.BusinessMobile} • {settings.BusinessEmail}")
                                        .FontSize(9)
                                        .FontColor(Colors.Grey.Lighten3);
                                });
                            });

                            row.ConstantItem(160).AlignRight().Column(col =>
                            {
                                col.Item().Text("INVOICE")
                                    .FontSize(30)
                                    .Bold()
                                    .FontColor(Colors.White);

                                col.Item().PaddingTop(6).Text(invoiceNo)
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor(Colors.White);

                                col.Item().Text($"Date: {bill.GeneratedDate:dd MMM yyyy}")
                                    .FontSize(9)
                                    .FontColor(Colors.Grey.Lighten3);
                            });
                        });

                    page.Content().Padding(35).Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("BILL TO").FontSize(11).Bold();
                                c.Item().PaddingTop(10).Text(customer?.Name ?? "-").Bold();
                                c.Item().Text(customer?.Mobile ?? "-");
                                c.Item().Text(customer?.Email ?? "-");
                                c.Item().Text(customer?.Address ?? "-");
                            });

                            row.ConstantItem(25);

                            row.RelativeItem()
                                .Background(lightBg)
                                .BorderLeft(6)
                                .BorderColor(primary)
                                .Padding(18)
                                .Column(c =>
                                {
                                    c.Item().Text("BILL SUMMARY").Bold();

                                    c.Item().PaddingTop(10).Text(t =>
                                    {
                                        t.Span("Status: ");
                                        if (bill.Status == BillStatus.Paid)
                                            t.Span("PAID").Bold().FontColor(primary);
                                        else if (bill.Status == BillStatus.PartialPaid)
                                            t.Span("PARTIAL PAID").Bold().FontColor("#F59E0B");
                                        else
                                            t.Span("UNPAID").Bold().FontColor(danger);
                                    });

                                    c.Item().PaddingTop(10).Text(t =>
                                    {
                                        t.Span("Total Amount: ");
                                        t.Span($"Rs. {bill.TotalAmount:0.00}").Bold();
                                    });

                                    c.Item().Text(t =>
                                    {
                                        t.Span("Paid Amount: ");
                                        t.Span($"Rs. {bill.PaidAmount:0.00}").Bold();
                                    });

                                    c.Item().Text(t =>
                                    {
                                        t.Span("Pending Amount: ");
                                        t.Span($"Rs. {bill.PendingAmount:0.00}").Bold();
                                    });
                                });
                        });

                        col.Item().PaddingTop(28).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(35);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1.6f);
                                columns.RelativeColumn(1.6f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(c => TableHeader(c, primary)).Text("#");
                                header.Cell().Element(c => TableHeader(c, primary)).Text("Date");
                                header.Cell().Element(c => TableHeader(c, primary)).Text("Item");
                                header.Cell().Element(c => TableHeader(c, primary)).AlignCenter().Text("Qty");
                                header.Cell().Element(c => TableHeader(c, primary)).AlignRight().Text("Price");
                                header.Cell().Element(c => TableHeader(c, primary)).AlignRight().Text("Total");
                            });

                            var i = 1;
                            foreach (var item in detail.Entries)
                            {
                                table.Cell().Element(TableBody).Text(i.ToString());
                                table.Cell().Element(TableBody).Text(item.EntryDate.ToString("dd-MMM-yyyy"));
                                table.Cell().Element(TableBody).Text(item.Product?.ProductName ?? "-");
                                table.Cell().Element(TableBody).AlignCenter().Text(item.Quantity.ToString("0.##"));
                                table.Cell().Element(TableBody).AlignRight().Text($"Rs. {item.Price:0.00}");
                                table.Cell().Element(TableBody).AlignRight().Text($"Rs. {item.TotalAmount:0.00}");
                                i++;
                            }
                        });

                        col.Item().PaddingTop(25).AlignRight().Width(380).Column(total =>
                        {
                            total.Item().PaddingVertical(6).Row(row =>
                            {
                                row.RelativeItem().Text("Grand Total").FontSize(12);
                                row.ConstantItem(140).AlignRight().Text($"Rs. {bill.TotalAmount:0.00}").Bold();
                            });

                            total.Item().PaddingVertical(6).Row(row =>
                            {
                                row.RelativeItem().Text("Paid").FontSize(12);
                                row.ConstantItem(140).AlignRight().Text($"Rs. {bill.PaidAmount:0.00}");
                            });

                            total.Item()
                                .Background(primaryDark)
                                .Padding(14)
                                .Row(row =>
                                {
                                    row.RelativeItem().Text("Pending Amount")
                                        .FontSize(14)
                                        .Bold()
                                        .FontColor(Colors.White);

                                    row.ConstantItem(140).AlignRight().Text($"Rs. {bill.PendingAmount:0.00}")
                                        .FontSize(14)
                                        .Bold()
                                        .FontColor(Colors.White);
                                });
                        });

                        page.Footer().Column(col =>
                        {
                            col.Item()
                                .LineHorizontal(1)
                                .LineColor(Colors.Grey.Lighten2);

                            col.Item()
                                .PaddingTop(8)
                                .AlignCenter()
                                .Text(text =>
                                {
                                    text.DefaultTextStyle(x => x.FontSize(9));

                                    text.Span("Note: ").Bold();
                                    text.Span("Please make payment before the due date. Ignore this invoice if already paid.");
                                });

                            col.Item()
                                .PaddingTop(3)
                                .AlignCenter()
                                .Text(text =>
                                {
                                    text.DefaultTextStyle(x => x.FontSize(10).Bold());

                                    text.Span("Thank you for your business!");
                                });
                             
                        });
                    });
                });
            }).GeneratePdf();
        }

        private static IContainer TableHeader(IContainer container, string primary)
        {
            return container
                .Background(primary)
                .PaddingVertical(10)
                .PaddingHorizontal(8)
                .DefaultTextStyle(x => x.FontColor(Colors.White).Bold());
        }

        private static IContainer TableBody(IContainer container)
        {
            return container
                .BorderBottom(1)
                .BorderColor(Colors.Grey.Lighten3)
                .PaddingVertical(10)
                .PaddingHorizontal(8);
        }

    }
}
