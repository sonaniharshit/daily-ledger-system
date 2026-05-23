using ClosedXML.Excel;
using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Services
{
    public class ExcelExportService : IExcelExportService
    {
        private readonly ApplicationDbContext _context;

        public ExcelExportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<byte[]> ExportMonthlyReportAsync(int month, int year)
        {
            var entries = await _context.DailyEntries
                .Include(x => x.Customer)
                .Include(x => x.Product)
               .Where(x => !x.IsDeleted
                     && x.EntryDate.Month == month
                     && x.EntryDate.Year == year)
                .OrderBy(x => x.EntryDate)
                .ToListAsync();

            var monthlyBills = await _context.MonthlyBills
                .Where(x => !x.IsDeleted
                         && x.Month == month
                         && x.Year == year)
                .ToListAsync();

            var billLookup = monthlyBills.ToDictionary(x => x.CustomerId);

            using var workbook = new XLWorkbook();
            var ws = workbook.Worksheets.Add("Monthly Report");

            ws.Cell(1, 1).Value = "Date";
            ws.Cell(1, 2).Value = "Customer";
            ws.Cell(1, 3).Value = "Product";
            ws.Cell(1, 4).Value = "Quantity";
            ws.Cell(1, 5).Value = "Price";
            ws.Cell(1, 6).Value = "Total";
            ws.Cell(1, 7).Value = "Paid Amount";
            ws.Cell(1, 8).Value = "Pending Amount";
            ws.Cell(1, 9).Value = "Payment Status";

            var row = 2;
            foreach (var item in entries)
            {
                billLookup.TryGetValue(item.CustomerId, out var bill);

                ws.Cell(row, 1).Value = item.EntryDate.ToString("dd-MM-yyyy");
                ws.Cell(row, 2).Value = item.Customer?.Name;
                ws.Cell(row, 3).Value = item.Product?.ProductName;
                ws.Cell(row, 4).Value = item.Quantity;
                ws.Cell(row, 5).Value = item.Price;
                ws.Cell(row, 6).Value = item.TotalAmount;

                ws.Cell(row, 7).Value = bill?.PaidAmount ?? 0;
                ws.Cell(row, 8).Value = bill?.PendingAmount ?? item.TotalAmount;

                ws.Cell(row, 9).Value = bill?.Status switch
                {
                    BillStatus.Paid => "Paid",
                    BillStatus.PartialPaid => "Partial Paid",
                    _ => "Unpaid"
                };

                row++;
            }

            ws.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

    }
}
