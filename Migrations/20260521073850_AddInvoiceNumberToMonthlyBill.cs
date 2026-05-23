using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DailyLedgerSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceNumberToMonthlyBill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InvoiceNumber",
                table: "MonthlyBills",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InvoiceNumber",
                table: "MonthlyBills");
        }
    }
}
