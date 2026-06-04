using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Persistense.Migrations
{
    /// <inheritdoc />
    public partial class AddQoArTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "qo_ar_contact",
                schema: "Back-End-Team",
                columns: table => new
                {
                    ar_contact_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ar_master_id = table.Column<long>(type: "bigint", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    contact_name = table.Column<string>(type: "text", nullable: true),
                    position = table.Column<string>(type: "text", nullable: true),
                    phone_no = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true),
                    birth_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    gender = table.Column<string>(type: "text", nullable: true),
                    religion = table.Column<string>(type: "text", nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: true),
                    contact_flag = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_qo_ar_contact", x => x.ar_contact_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_ar_currency",
                schema: "Back-End-Team",
                columns: table => new
                {
                    ar_currency_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ar_master_id = table.Column<long>(type: "bigint", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    curr_code = table.Column<string>(type: "text", nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: true),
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
                    table.PrimaryKey("PK_qo_ar_currency", x => x.ar_currency_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_ar_delivery",
                schema: "Back-End-Team",
                columns: table => new
                {
                    ar_delivery_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ar_master_id = table.Column<long>(type: "bigint", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    contact_name = table.Column<string>(type: "text", nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: true),
                    add_number = table.Column<string>(type: "text", nullable: true),
                    add_moo = table.Column<string>(type: "text", nullable: true),
                    add_building = table.Column<string>(type: "text", nullable: true),
                    add_soi = table.Column<string>(type: "text", nullable: true),
                    add_road = table.Column<string>(type: "text", nullable: true),
                    add_tumbon = table.Column<string>(type: "text", nullable: true),
                    add_amphur = table.Column<string>(type: "text", nullable: true),
                    province_code = table.Column<string>(type: "text", nullable: true),
                    postal_code = table.Column<string>(type: "text", nullable: true),
                    country_code = table.Column<string>(type: "text", nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    phone_no = table.Column<string>(type: "text", nullable: true),
                    fax_no = table.Column<string>(type: "text", nullable: true),
                    port_of_discharge = table.Column<string>(type: "text", nullable: true),
                    port_of_destination = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_ar_delivery", x => x.ar_delivery_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_ar_invoice_addr",
                schema: "Back-End-Team",
                columns: table => new
                {
                    ar_invoice_addr_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ar_master_id = table.Column<long>(type: "bigint", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    contact_name = table.Column<string>(type: "text", nullable: true),
                    is_default = table.Column<bool>(type: "boolean", nullable: true),
                    add_number = table.Column<string>(type: "text", nullable: true),
                    add_moo = table.Column<string>(type: "text", nullable: true),
                    add_building = table.Column<string>(type: "text", nullable: true),
                    add_soi = table.Column<string>(type: "text", nullable: true),
                    add_road = table.Column<string>(type: "text", nullable: true),
                    add_tumbon = table.Column<string>(type: "text", nullable: true),
                    add_amphur = table.Column<string>(type: "text", nullable: true),
                    province_code = table.Column<string>(type: "text", nullable: true),
                    postal_code = table.Column<string>(type: "text", nullable: true),
                    country_code = table.Column<string>(type: "text", nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    phone_no = table.Column<string>(type: "text", nullable: true),
                    fax_no = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_ar_invoice_addr", x => x.ar_invoice_addr_id);
                });

            migrationBuilder.CreateTable(
                name: "qo_ar_master",
                schema: "Back-End-Team",
                columns: table => new
                {
                    ar_master_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    ar_code = table.Column<string>(type: "text", nullable: false),
                    prefix_code = table.Column<string>(type: "text", nullable: true),
                    ar_name_tha = table.Column<string>(type: "text", nullable: true),
                    ar_name_eng = table.Column<string>(type: "text", nullable: true),
                    short_name = table.Column<string>(type: "text", nullable: true),
                    arstatus = table.Column<string>(type: "text", nullable: true),
                    ar_type = table.Column<string>(type: "text", nullable: true),
                    main_ar_code = table.Column<string>(type: "text", nullable: true),
                    group_code = table.Column<string>(type: "text", nullable: true),
                    country_flag = table.Column<string>(type: "text", nullable: true),
                    type_code = table.Column<string>(type: "text", nullable: true),
                    receive_type_code = table.Column<string>(type: "text", nullable: true),
                    effective = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ref_doctype = table.Column<string>(type: "text", nullable: true),
                    tax_id = table.Column<string>(type: "text", nullable: true),
                    id_card = table.Column<string>(type: "text", nullable: true),
                    register_limit = table.Column<decimal>(type: "numeric", nullable: true),
                    address = table.Column<string>(type: "text", nullable: true),
                    add_number = table.Column<string>(type: "text", nullable: true),
                    add_moo = table.Column<string>(type: "text", nullable: true),
                    add_building = table.Column<string>(type: "text", nullable: true),
                    add_soi = table.Column<string>(type: "text", nullable: true),
                    add_road = table.Column<string>(type: "text", nullable: true),
                    add_tumbon = table.Column<string>(type: "text", nullable: true),
                    add_amphur = table.Column<string>(type: "text", nullable: true),
                    province_code = table.Column<string>(type: "text", nullable: true),
                    postal_code = table.Column<string>(type: "text", nullable: true),
                    country_code = table.Column<string>(type: "text", nullable: true),
                    phone_no = table.Column<string>(type: "text", nullable: true),
                    fax_no = table.Column<string>(type: "text", nullable: true),
                    web_site = table.Column<string>(type: "text", nullable: true),
                    facebook = table.Column<string>(type: "text", nullable: true),
                    lineid = table.Column<string>(type: "text", nullable: true),
                    vat_type = table.Column<string>(type: "text", nullable: true),
                    vat_rate = table.Column<decimal>(type: "numeric", nullable: true),
                    zone_code = table.Column<string>(type: "text", nullable: true),
                    zone_group_code = table.Column<string>(type: "text", nullable: true),
                    sales_group = table.Column<string>(type: "text", nullable: true),
                    so_maintype_id = table.Column<decimal>(type: "numeric", nullable: true),
                    so_subtype_id = table.Column<decimal>(type: "numeric", nullable: true),
                    head_sales_id = table.Column<string>(type: "text", nullable: true),
                    sales_id = table.Column<string>(type: "text", nullable: true),
                    sales_type = table.Column<string>(type: "text", nullable: true),
                    incoterms = table.Column<string>(type: "text", nullable: true),
                    incoterms_remark = table.Column<string>(type: "text", nullable: true),
                    logtype_code = table.Column<string>(type: "text", nullable: true),
                    stdpricelist = table.Column<string>(type: "text", nullable: true),
                    payment_code = table.Column<string>(type: "text", nullable: true),
                    credit_code = table.Column<string>(type: "text", nullable: true),
                    credit_limit = table.Column<decimal>(type: "numeric", nullable: true),
                    billing_method = table.Column<string>(type: "text", nullable: true),
                    billing = table.Column<string>(type: "text", nullable: true),
                    billing_ou_code = table.Column<string>(type: "text", nullable: true),
                    sales_prepared_by = table.Column<string>(type: "text", nullable: true),
                    sales_prepared_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sales_approved_by = table.Column<string>(type: "text", nullable: true),
                    sales_approved_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sales_reject_by = table.Column<string>(type: "text", nullable: true),
                    sales_reject_date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reject_reason = table.Column<string>(type: "text", nullable: true),
                    reject_remark = table.Column<string>(type: "text", nullable: true),
                    ar_remark = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: true),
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
                    table.PrimaryKey("PK_qo_ar_master", x => x.ar_master_id);
                    table.UniqueConstraint("AK_qo_ar_master_ou_code_ar_code", x => new { x.ou_code, x.ar_code });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qo_ar_contact",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_ar_currency",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_ar_delivery",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_ar_invoice_addr",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_ar_master",
                schema: "Back-End-Team");
        }
    }
}
