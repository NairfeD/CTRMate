using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CTRMate.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMtmResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MtmResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ValuationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DealId = table.Column<int>(type: "int", nullable: false),
                    CommodityId = table.Column<int>(type: "int", nullable: false),
                    LocationId = table.Column<int>(type: "int", nullable: false),
                    DeliveryMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    Volume = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DealPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CurveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CurvePrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Mtm = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DailyPnl = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MtmResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MtmResults_Deals_DealId",
                        column: x => x.DealId,
                        principalTable: "Deals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MtmResults_DealId_DeliveryMonth_ValuationDate",
                table: "MtmResults",
                columns: new[] { "DealId", "DeliveryMonth", "ValuationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MtmResults_ValuationDate_DealId_DeliveryMonth",
                table: "MtmResults",
                columns: new[] { "ValuationDate", "DealId", "DeliveryMonth" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MtmResults");
        }
    }
}
