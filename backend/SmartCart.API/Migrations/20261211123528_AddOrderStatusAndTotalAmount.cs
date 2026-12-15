using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartCart.API.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusAndTotalAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Orders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAmount",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("UPDATE Orders SET Status = 'Pending'");
            migrationBuilder.Sql(@"
                                UPDATE o
                                SET o.TotalAmount = x.Total
                                FROM Orders o
                                INNER JOIN (
                                    SELECT OrderId, SUM(UnitPrice * Quantity) AS Total
                                    FROM OrderItems
                                    GROUP BY OrderId
                                ) x ON x.OrderId = o.Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TotalAmount",
                table: "Orders");
        }
    }
}
