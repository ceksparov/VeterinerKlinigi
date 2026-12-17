using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikAdi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "KlinikBilgileri",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Whiskers Veteriner");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "KlinikBilgileri",
                keyColumn: "Id",
                keyValue: 1,
                column: "Ad",
                value: "Patiler Veteriner Kliniği");
        }
    }
}
