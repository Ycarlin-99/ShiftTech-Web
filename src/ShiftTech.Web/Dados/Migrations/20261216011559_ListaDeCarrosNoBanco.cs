using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftTech.Web.Dados.Migrations
{
    /// <inheritdoc />
    public partial class ListaDeCarrosNoBanco : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ModeloCarro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Marca = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(141)", maxLength: 141, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModeloCarro", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MotorCarro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModeloCarroId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Combustivel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MotorCarro", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MotorCarro_ModeloCarro_ModeloCarroId",
                        column: x => x.ModeloCarroId,
                        principalTable: "ModeloCarro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VersaoCarro",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModeloCarroId = table.Column<int>(type: "int", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersaoCarro", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VersaoCarro_ModeloCarro_ModeloCarroId",
                        column: x => x.ModeloCarroId,
                        principalTable: "ModeloCarro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ModeloCarro_Chave",
                table: "ModeloCarro",
                column: "Chave",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MotorCarro_ModeloCarroId_Chave",
                table: "MotorCarro",
                columns: new[] { "ModeloCarroId", "Chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersaoCarro_ModeloCarroId_Chave",
                table: "VersaoCarro",
                columns: new[] { "ModeloCarroId", "Chave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MotorCarro");

            migrationBuilder.DropTable(
                name: "VersaoCarro");

            migrationBuilder.DropTable(
                name: "ModeloCarro");
        }
    }
}
