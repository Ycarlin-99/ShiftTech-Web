using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class VersaoEMotorDoVeiculo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoMotor",
                table: "Veiculo",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Versao",
                table: "Veiculo",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoMotor",
                table: "Veiculo");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Veiculo");
        }
    }
}
