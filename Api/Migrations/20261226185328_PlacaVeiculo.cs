using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FrotaApi.Migrations
{
    /// <inheritdoc />
    public partial class PlacaVeiculo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModeloBusca",
                table: "Vehicles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NomeBusca",
                table: "Vehicles",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Placa",
                table: "Vehicles",
                type: "character varying(7)",
                maxLength: 7,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_ModeloBusca",
                table: "Vehicles",
                column: "ModeloBusca");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_NomeBusca",
                table: "Vehicles",
                column: "NomeBusca");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Placa",
                table: "Vehicles",
                column: "Placa",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Vehicles_ModeloBusca",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_NomeBusca",
                table: "Vehicles");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_Placa",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "ModeloBusca",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "NomeBusca",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "Placa",
                table: "Vehicles");
        }
    }
}
