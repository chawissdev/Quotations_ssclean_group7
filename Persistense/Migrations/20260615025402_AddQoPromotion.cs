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
            migrationBuilder.EnsureSchema(
                name: "qo");

            migrationBuilder.CreateTable(
                name: "qo_pro_ar",
                schema: "qo",
                columns: table => new
                {
                    pro_ar_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pro_id = table.Column<int>(type: "integer", nullable: false),
                    ar_code = table.Column<string>(type: "text", nullable: true),
                    revision_flag = table.Column<bool>(type: "boolean", nullable: true),
                    revision_action = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_pro_ar", x => x.pro_ar_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_pro_cond",
                schema: "qo",
                columns: table => new
                {
                    pro_cond_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pro_id = table.Column<int>(type: "integer", nullable: false),
                    from_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    to_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    base_every = table.Column<decimal>(type: "numeric", nullable: true),
                    disc_amt = table.Column<decimal>(type: "numeric", nullable: true),
                    disc_type = table.Column<int>(type: "integer", nullable: true),
                    base_multi = table.Column<int>(type: "integer", nullable: true),
                    cond_description = table.Column<string>(type: "text", nullable: true),
                    flag_every = table.Column<bool>(type: "boolean", nullable: true),
                    free_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    revision_action = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_pro_cond", x => x.pro_cond_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_pro_detail",
                schema: "qo",
                columns: table => new
                {
                    pro_det_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pro_id = table.Column<int>(type: "integer", nullable: false),
                    pro_item_type = table.Column<int>(type: "integer", nullable: true),
                    item_id = table.Column<int>(type: "integer", nullable: true),
                    ums_code = table.Column<string>(type: "text", nullable: true),
                    pack_size_id = table.Column<int>(type: "integer", nullable: true),
                    qty = table.Column<decimal>(type: "numeric", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true),
                    free_link_seq = table.Column<int>(type: "integer", nullable: true),
                    fob_price = table.Column<decimal>(type: "numeric", nullable: true),
                    cif_price = table.Column<decimal>(type: "numeric", nullable: true),
                    exw_price = table.Column<decimal>(type: "numeric", nullable: true),
                    max_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    main_pack = table.Column<bool>(type: "boolean", nullable: true),
                    inactive_by = table.Column<string>(type: "text", nullable: true),
                    inactive_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    revision_action = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_pro_detail", x => x.pro_det_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_pro_master",
                schema: "qo",
                columns: table => new
                {
                    pro_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    pro_no = table.Column<string>(type: "text", nullable: true),
                    pro_rev = table.Column<int>(type: "integer", nullable: true),
                    is_max_rev = table.Column<bool>(type: "boolean", nullable: true),
                    pro_type_id = table.Column<string>(type: "text", nullable: true),
                    pro_desc_th = table.Column<string>(type: "text", nullable: true),
                    pro_desc_en = table.Column<string>(type: "text", nullable: true),
                    start_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    end_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    curr_code = table.Column<string>(type: "text", nullable: true),
                    base_on = table.Column<string>(type: "text", nullable: true),
                    all_fg = table.Column<bool>(type: "boolean", nullable: true),
                    collect_status = table.Column<bool>(type: "boolean", nullable: true),
                    item_cond = table.Column<int>(type: "integer", nullable: true),
                    customer_cond = table.Column<int>(type: "integer", nullable: true),
                    min_buy_amt = table.Column<decimal>(type: "numeric", nullable: true),
                    max_buy_amt = table.Column<decimal>(type: "numeric", nullable: true),
                    max_pro_amt = table.Column<decimal>(type: "numeric", nullable: true),
                    exccept_proitem = table.Column<bool>(type: "boolean", nullable: true),
                    free_link = table.Column<bool>(type: "boolean", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: true),
                    approve_by = table.Column<string>(type: "text", nullable: true),
                    approve_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    expired_reason = table.Column<string>(type: "text", nullable: true),
                    expired_by = table.Column<string>(type: "text", nullable: true),
                    expired_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    expired_remark = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_pro_master", x => x.pro_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_pro_type",
                schema: "qo",
                columns: table => new
                {
                    pro_type_id = table.Column<string>(type: "text", nullable: false),
                    pro_type_name = table.Column<string>(type: "text", nullable: true),
                    prefix = table.Column<string>(type: "text", nullable: true),
                    run_digit = table.Column<int>(type: "integer", nullable: true),
                    ctrl_year = table.Column<bool>(type: "boolean", nullable: true),
                    ctrl_month = table.Column<bool>(type: "boolean", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true),
                    last_run_no = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_qo_pro_type", x => x.pro_type_id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qo_pro_ar",
                schema: "qo");

            migrationBuilder.DropTable(
                name: "qo_pro_cond",
                schema: "qo");

            migrationBuilder.DropTable(
                name: "qo_pro_detail",
                schema: "qo");

            migrationBuilder.DropTable(
                name: "qo_pro_master",
                schema: "qo");

            migrationBuilder.DropTable(
                name: "qo_pro_type",
                schema: "qo");

            migrationBuilder.CreateTable(
                name: "qo_promotion",
                schema: "Back-End-Team",
                columns: table => new
                {
                    promotion_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    active = table.Column<bool>(type: "boolean", nullable: true),
                    approved_by = table.Column<string>(type: "text", nullable: true),
                    approved_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    condition_type = table.Column<string>(type: "text", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_program = table.Column<string>(type: "text", nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_rate = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_type = table.Column<string>(type: "text", nullable: true),
                    end_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    min_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    min_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    prepared_by = table.Column<string>(type: "text", nullable: true),
                    prepared_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    promotion_code = table.Column<string>(type: "text", nullable: false),
                    promotion_name = table.Column<string>(type: "text", nullable: true),
                    promotion_status = table.Column<string>(type: "text", nullable: true),
                    promotion_type = table.Column<string>(type: "text", nullable: true),
                    reject_by = table.Column<string>(type: "text", nullable: true),
                    reject_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reject_reason = table.Column<string>(type: "text", nullable: true),
                    reject_remark = table.Column<string>(type: "text", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: true),
                    start_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    updated_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_program = table.Column<string>(type: "text", nullable: true)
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
                    created_by = table.Column<string>(type: "text", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_program = table.Column<string>(type: "text", nullable: true),
                    discount_amount = table.Column<decimal>(type: "numeric", nullable: true),
                    discount_rate = table.Column<decimal>(type: "numeric", nullable: true),
                    free_item_code = table.Column<string>(type: "text", nullable: true),
                    free_item_name = table.Column<string>(type: "text", nullable: true),
                    free_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    item_code = table.Column<string>(type: "text", nullable: true),
                    item_name = table.Column<string>(type: "text", nullable: true),
                    max_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    min_qty = table.Column<decimal>(type: "numeric", nullable: true),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: true),
                    seq_no = table.Column<int>(type: "integer", nullable: true),
                    unit_code = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    updated_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_program = table.Column<string>(type: "text", nullable: true)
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
    }
}
