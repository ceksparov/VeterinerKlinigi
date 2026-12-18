using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Data.Migrations
{
    /// <inheritdoc />
    public partial class KlinikIletisim : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "KlinikBilgileri",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Adres", "Telefon" },
                values: new object[] { "Serdivan / Sakarya", "0264 274 18 36" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "KlinikBilgileri",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Adres", "Telefon" },
                values: new object[] { "Kemalpaşa Mah. Üniversite Cad. No: 12, Serdivan / Sakarya", "0264 000 00 00" });
        }
    }
}
