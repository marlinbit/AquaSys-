using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AquaSys.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEntidadesDominio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 300.00m, 3.00m, 200.00m, 2.00m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 400.00m, 4.00m, 300.00m, 3.00m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AlertaStockCriticoActiva", "StockActualLibras", "StockActualQuintales" },
                values: new object[] { true, 250.00m, 2.50m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 25.00m, 0.25m, 10.00m, 0.10m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 1000.00m, 10.00m, 300.00m, 3.00m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 1500.00m, 15.00m, 500.00m, 5.00m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AlertaStockCriticoActiva", "StockActualLibras", "StockActualQuintales" },
                values: new object[] { false, 2000.00m, 20.00m });

            migrationBuilder.UpdateData(
                table: "Insumos",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "StockActualLibras", "StockActualQuintales", "UmbralMinimoLibras", "UmbralMinimoQuintales" },
                values: new object[] { 200.00m, 2.00m, 50.00m, 0.50m });
        }
    }
}
