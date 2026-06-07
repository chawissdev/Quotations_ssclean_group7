using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Persistense.Migrations
{
    /// <inheritdoc />
    public partial class AddQoPromotion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "emp_id",
                schema: "Back-End-Team",
                table: "qo_ar_master",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "qo_promotion",
                schema: "Back-End-Team",
                columns: table => new
                {
                    promotion_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    promotion_code = table.Column<string>(type: "text", nullable: false),
                    promotion_name = table.Column<string>(type: "text", nullable: true),
                    promotion_type = table.Column<string>(type: "text", nullable: true),
                    start_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    end_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    condition_type = table.Column<string>(type: "text", nullable: true),
                    min_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    min_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_type = table.Column<string>(type: "text", nullable: true),
                    discount_rate = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    promotion_status = table.Column<string>(type: "text", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true),
                    prepared_by = table.Column<string>(type: "text", nullable: true),
                    prepared_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approved_by = table.Column<string>(type: "text", nullable: true),
                    approved_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reject_by = table.Column<string>(type: "text", nullable: true),
                    reject_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reject_reason = table.Column<string>(type: "text", nullable: true),
                    reject_remark = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_program = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    updated_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_program = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_qo_promotion", x => x.promotion_id);
                    table.UniqueConstraint("AK_qo_promotion_ou_code_promotion_code", x => new { x.ou_code, x.promotion_code });
                });

            migrationBuilder.CreateTable(
                name: "qo_promotion_detail",
                schema: "Back-End-Team",
                columns: table => new
                {
                    promotion_detail_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    promotion_id = table.Column<long>(type: "bigint", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    item_code = table.Column<string>(type: "text", nullable: true),
                    item_name = table.Column<string>(type: "text", nullable: true),
                    unit_code = table.Column<string>(type: "text", nullable: true),
                    min_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    max_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_rate = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    free_item_code = table.Column<string>(type: "text", nullable: true),
                    free_item_name = table.Column<string>(type: "text", nullable: true),
                    free_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    seq_no = table.Column<int>(type: "integer", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_program = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    updated_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_program = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_qo_promotion_detail", x => x.promotion_detail_id);
                    table.ForeignKey(
                        name: "FK_qo_promotion_detail_qo_promotion_promotion_id",
                        column: x => x.promotion_id,
                        principalSchema: "Back-End-Team",
                        principalTable: "qo_promotion",
                        principalColumn: "promotion_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_qo_promotion_detail_promotion_id",
                schema: "Back-End-Team",
                table: "qo_promotion_detail",
                column: "promotion_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qo_promotion_detail",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_promotion",
                schema: "Back-End-Team");

            migrationBuilder.DropColumn(
                name: "emp_id",
                schema: "Back-End-Team",
                table: "qo_ar_master");
        }
    }
}
