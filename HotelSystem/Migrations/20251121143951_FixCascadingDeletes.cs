using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelSystem.Migrations
{
    /// <inheritdoc />
    public partial class FixCascadingDeletes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "amenities_ibfk_3",
                table: "amenities");

            migrationBuilder.AddForeignKey(
                name: "amenities_ibfk_3",
                table: "amenities",
                column: "Hotel_ID",
                principalTable: "hotels",
                principalColumn: "Hotel_ID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "amenities_ibfk_3",
                table: "amenities");

            migrationBuilder.AddForeignKey(
                name: "amenities_ibfk_3",
                table: "amenities",
                column: "Hotel_ID",
                principalTable: "hotels",
                principalColumn: "Hotel_ID");
        }
    }
}
