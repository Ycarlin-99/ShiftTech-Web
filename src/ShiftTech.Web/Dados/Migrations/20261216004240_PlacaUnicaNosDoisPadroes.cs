using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class PlacaUnicaNosDoisPadroes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Veiculo_Placa",
                table: "Veiculo");

            migrationBuilder.AddColumn<string>(
                name: "PlacaMercosul",
                table: "Veiculo",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                computedColumnSql: "CONVERT(nvarchar(7), LEFT([Placa], 4) + TRANSLATE(SUBSTRING([Placa], 5, 1), '0123456789', 'ABCDEFGHIJ') + SUBSTRING([Placa], 6, 2))",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veiculo_PlacaMercosul",
                table: "Veiculo",
                column: "PlacaMercosul",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Veiculo_PlacaMercosul",
                table: "Veiculo");

            migrationBuilder.DropColumn(
                name: "PlacaMercosul",
                table: "Veiculo");

            migrationBuilder.CreateIndex(
                name: "IX_Veiculo_Placa",
                table: "Veiculo",
                column: "Placa",
                unique: true);
        }
    }
}
