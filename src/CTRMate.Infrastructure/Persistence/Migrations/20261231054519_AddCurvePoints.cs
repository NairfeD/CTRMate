using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CTRMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCurvePoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CurvePoints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CommodityId = table.Column<int>(type: "int", nullable: false),
                    LocationId = table.Column<int>(type: "int", nullable: false),
                    DeliveryMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurvePoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CurvePoints_Commodities_CommodityId",
                        column: x => x.CommodityId,
                        principalTable: "Commodities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CurvePoints_Locations_LocationId",
                        column: x => x.LocationId,
                        principalTable: "Locations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CurvePoints_CommodityId",
                table: "CurvePoints",
                column: "CommodityId");

            migrationBuilder.CreateIndex(
                name: "IX_CurvePoints_CurveDate_CommodityId_LocationId_DeliveryMonth",
                table: "CurvePoints",
                columns: new[] { "CurveDate", "CommodityId", "LocationId", "DeliveryMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurvePoints_LocationId",
                table: "CurvePoints",
                column: "LocationId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CurvePoints");
        }
    }
}
