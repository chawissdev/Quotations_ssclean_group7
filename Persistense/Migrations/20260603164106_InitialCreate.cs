using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Persistense.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "su");

            migrationBuilder.EnsureSchema(
                name: "Back-End-Team");

            migrationBuilder.EnsureSchema(
                name: "tm");

            migrationBuilder.EnsureSchema(
                name: "et");

            migrationBuilder.EnsureSchema(
                name: "db");

            migrationBuilder.CreateTable(
                name: "activity_type",
                schema: "su",
                columns: table => new
                {
                    activity_type_code = table.Column<string>(type: "text", nullable: false),
                    activity_type_name = table.Column<string>(type: "text", nullable: true),
                    activity_group_code = table.Column<string>(type: "text", nullable: true),
                    log_template = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_activity_type", x => x.activity_type_code);
                });

            migrationBuilder.CreateTable(
                name: "ApiClient",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClientId = table.Column<string>(type: "text", nullable: true),
                    ClientName = table.Column<string>(type: "text", nullable: true),
                    PublicKey = table.Column<string>(type: "text", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreatedProgram = table.Column<string>(type: "text", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    UpdatedProgram = table.Column<string>(type: "text", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiClient", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "content",
                schema: "su",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "text", nullable: true),
                    path = table.Column<string>(type: "text", nullable: true),
                    reference = table.Column<bool>(type: "boolean", nullable: true),
                    validate_path = table.Column<bool>(type: "boolean", nullable: false),
                    container = table.Column<string>(type: "text", nullable: true),
                    size = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_content", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "db_currency",
                schema: "Back-End-Team",
                columns: table => new
                {
                    curr_code = table.Column<string>(type: "text", nullable: false),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    cur_name_tha = table.Column<string>(type: "text", nullable: true),
                    cur_name_eng = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_db_currency", x => new { x.curr_code, x.ou_code });
                });

            migrationBuilder.CreateTable(
                name: "db_unit",
                schema: "Back-End-Team",
                columns: table => new
                {
                    unit_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    unit_code = table.Column<string>(type: "text", nullable: false),
                    unit_name = table.Column<string>(type: "text", nullable: true),
                    unit_name_eng = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_db_unit", x => x.unit_id);
                    table.UniqueConstraint("AK_db_unit_ou_code_unit_code", x => new { x.ou_code, x.unit_code });
                });

            migrationBuilder.CreateTable(
                name: "employee",
                schema: "tm",
                columns: table => new
                {
                    employee_code = table.Column<string>(type: "text", nullable: false),
                    employee_firstname_th = table.Column<string>(type: "text", nullable: true),
                    employee_surname_th = table.Column<string>(type: "text", nullable: true),
                    employee_name_en = table.Column<string>(type: "text", nullable: true),
                    employee_surname_en = table.Column<string>(type: "text", nullable: true),
                    team_code = table.Column<Guid>(type: "uuid", nullable: false),
                    gender = table.Column<bool>(type: "boolean", nullable: false),
                    bate_of_birth = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    nationality = table.Column<string>(type: "text", nullable: true),
                    religion = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<int>(type: "integer", nullable: false),
                    email = table.Column<string>(type: "text", nullable: true),
                    position_code = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    sequene_id = table.Column<Guid>(type: "uuid", nullable: false),
                    language_code = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_employee", x => x.employee_code);
                });

            migrationBuilder.CreateTable(
                name: "evaluation",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    employee_code = table.Column<string>(type: "text", nullable: true),
                    start_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    end_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    status = table.Column<Guid>(type: "uuid", nullable: false),
                    soft_skills = table.Column<string>(type: "text", nullable: true),
                    hard_skills = table.Column<string>(type: "text", nullable: true),
                    goals = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_evaluation", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "evaluation_master",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    position_code = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_evaluation_master", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "in_goods",
                schema: "Back-End-Team",
                columns: table => new
                {
                    item_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: true),
                    item_code = table.Column<string>(type: "text", nullable: true),
                    item_name = table.Column<string>(type: "text", nullable: true),
                    item_name_eng = table.Column<string>(type: "text", nullable: true),
                    product_type = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<decimal>(type: "numeric", nullable: true),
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
                    table.PrimaryKey("PK_in_goods", x => x.item_id);
                });

            migrationBuilder.CreateTable(
                name: "iv_service_item",
                schema: "Back-End-Team",
                columns: table => new
                {
                    item_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    item_code = table.Column<string>(type: "text", nullable: false),
                    item_name = table.Column<string>(type: "text", nullable: true),
                    item_name_eng = table.Column<string>(type: "text", nullable: true),
                    product_type = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_iv_service_item", x => x.item_id);
                    table.UniqueConstraint("AK_iv_service_item_ou_code_item_code", x => new { x.ou_code, x.item_code });
                });

            migrationBuilder.CreateTable(
                name: "language",
                schema: "db",
                columns: table => new
                {
                    language_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    pattern = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_language", x => x.language_code);
                });

            migrationBuilder.CreateTable(
                name: "list_item_group",
                schema: "db",
                columns: table => new
                {
                    list_item_group_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    list_item_group_name = table.Column<string>(type: "text", nullable: true),
                    system_code = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_list_item_group", x => x.list_item_group_code);
                });

            migrationBuilder.CreateTable(
                name: "member_hierarchy",
                schema: "tm",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    head_user = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_member_hierarchy", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "menu",
                schema: "su",
                columns: table => new
                {
                    menu_code = table.Column<string>(type: "text", nullable: false),
                    system_code = table.Column<string>(type: "text", nullable: true),
                    main_menu = table.Column<string>(type: "text", nullable: true),
                    program_code = table.Column<string>(type: "text", nullable: true),
                    icon = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_menu", x => x.menu_code);
                    table.ForeignKey(
                        name: "FK_menu_menu_main_menu",
                        column: x => x.main_menu,
                        principalSchema: "su",
                        principalTable: "menu",
                        principalColumn: "menu_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "message",
                schema: "su",
                columns: table => new
                {
                    message_code = table.Column<string>(type: "text", nullable: false),
                    language_code = table.Column<string>(type: "text", nullable: false),
                    message_desc = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_message", x => new { x.message_code, x.language_code });
                });

            migrationBuilder.CreateTable(
                name: "parameter",
                schema: "su",
                columns: table => new
                {
                    parameter_group_code = table.Column<string>(type: "text", nullable: false),
                    parameter_code = table.Column<string>(type: "text", nullable: false),
                    parameter_value = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_parameter", x => new { x.parameter_group_code, x.parameter_code });
                });

            migrationBuilder.CreateTable(
                name: "profile",
                schema: "su",
                columns: table => new
                {
                    profile_code = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_profile", x => x.profile_code);
                });

            migrationBuilder.CreateTable(
                name: "program",
                schema: "su",
                columns: table => new
                {
                    program_code = table.Column<string>(type: "text", nullable: false),
                    program_name = table.Column<string>(type: "text", nullable: true),
                    program_path = table.Column<string>(type: "text", nullable: true),
                    system_code = table.Column<string>(type: "text", nullable: true),
                    module_code = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_program", x => x.program_code);
                });

            migrationBuilder.CreateTable(
                name: "qo_price_detail",
                schema: "Back-End-Team",
                columns: table => new
                {
                    pl_det_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    pl_id = table.Column<decimal>(type: "numeric", nullable: false),
                    item_id = table.Column<decimal>(type: "numeric", nullable: false),
                    unit_id = table.Column<decimal>(type: "numeric", nullable: false),
                    product_type = table.Column<string>(type: "text", nullable: true),
                    price_standard = table.Column<decimal>(type: "numeric", nullable: true),
                    price = table.Column<decimal>(type: "numeric", nullable: true),
                    edit_type = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("PK_qo_price_detail", x => x.pl_det_id);
                    table.UniqueConstraint("AK_qo_price_detail_ou_code_pl_id_item_id_unit_id", x => new { x.ou_code, x.pl_id, x.item_id, x.unit_id });
                });

            migrationBuilder.CreateTable(
                name: "qo_price_master",
                schema: "Back-End-Team",
                columns: table => new
                {
                    pl_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    pl_code = table.Column<string>(type: "text", nullable: false),
                    pl_type = table.Column<string>(type: "text", nullable: true),
                    pl_name_tha = table.Column<string>(type: "text", nullable: true),
                    pl_name_eng = table.Column<string>(type: "text", nullable: true),
                    curr_code = table.Column<string>(type: "text", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    vat_type = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_qo_price_master", x => x.pl_id);
                    table.UniqueConstraint("AK_qo_price_master_ou_code_pl_code", x => new { x.ou_code, x.pl_code });
                });

            migrationBuilder.CreateTable(
                name: "qo_setup",
                schema: "Back-End-Team",
                columns: table => new
                {
                    data_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ou_code = table.Column<string>(type: "text", nullable: false),
                    pl_type = table.Column<string>(type: "text", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    qo_setup_name_tha = table.Column<string>(type: "text", nullable: true),
                    qo_setup_name_eng = table.Column<string>(type: "text", nullable: true),
                    running_no = table.Column<string>(type: "text", nullable: true),
                    digit = table.Column<decimal>(type: "numeric", nullable: true),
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
                    table.PrimaryKey("PK_qo_setup", x => x.data_id);
                    table.UniqueConstraint("AK_qo_setup_ou_code_pl_type", x => new { x.ou_code, x.pl_type });
                });

            migrationBuilder.CreateTable(
                name: "skill_matrix_master",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    position_code = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_skill_matrix_master", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user",
                schema: "su",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    firstname = table.Column<string>(type: "text", nullable: true),
                    lastname = table.Column<string>(type: "text", nullable: true),
                    password_policy_code = table.Column<string>(type: "text", nullable: true),
                    default_lang = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
                    force_change_password = table.Column<bool>(type: "boolean", nullable: false),
                    start_effective_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    end_effective_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    last_change_password = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    created_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    created_program = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true),
                    updated_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    updated_program = table.Column<string>(type: "text", nullable: true),
                    ripple = table.Column<bool>(type: "boolean", nullable: true),
                    inputstyle = table.Column<string>(type: "text", nullable: true),
                    menumode = table.Column<string>(type: "text", nullable: true),
                    colorscheme = table.Column<string>(type: "text", nullable: true),
                    color = table.Column<string>(type: "text", nullable: true),
                    scale = table.Column<int>(type: "integer", nullable: true),
                    firstname_th = table.Column<string>(type: "text", nullable: true),
                    lastname_th = table.Column<string>(type: "text", nullable: true),
                    user_name = table.Column<string>(type: "text", nullable: true),
                    normalized_user_name = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "activity_log",
                schema: "su",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    activity_type_code = table.Column<string>(type: "text", nullable: true),
                    log_message = table.Column<string>(type: "text", nullable: true),
                    logged_by = table.Column<string>(type: "text", nullable: true),
                    logged_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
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
                    table.PrimaryKey("PK_activity_log", x => x.id);
                    table.ForeignKey(
                        name: "FK_activity_log_activity_type_activity_type_code",
                        column: x => x.activity_type_code,
                        principalSchema: "su",
                        principalTable: "activity_type",
                        principalColumn: "activity_type_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "evaluation_detail",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: true),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_group = table.Column<Guid>(type: "uuid", nullable: true),
                    descriptions = table.Column<string>(type: "text", nullable: true),
                    max_score = table.Column<decimal>(type: "numeric", nullable: false),
                    score = table.Column<decimal>(type: "numeric", nullable: true),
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
                    table.PrimaryKey("PK_evaluation_detail", x => x.id);
                    table.ForeignKey(
                        name: "FK_evaluation_detail_evaluation_evaluation_id",
                        column: x => x.evaluation_id,
                        principalSchema: "et",
                        principalTable: "evaluation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_matrix",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    evaluation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: true),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_group = table.Column<Guid>(type: "uuid", nullable: true),
                    descriptions = table.Column<string>(type: "text", nullable: true),
                    max_score = table.Column<decimal>(type: "numeric", nullable: false),
                    score = table.Column<decimal>(type: "numeric", nullable: false),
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
                    table.PrimaryKey("PK_skill_matrix", x => x.id);
                    table.ForeignKey(
                        name: "FK_skill_matrix_evaluation_evaluation_id",
                        column: x => x.evaluation_id,
                        principalSchema: "et",
                        principalTable: "evaluation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "evaluation_master_detail",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    evaluation_master_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: true),
                    subject_group = table.Column<Guid>(type: "uuid", nullable: true),
                    descriptions = table.Column<string>(type: "text", nullable: true),
                    max_score = table.Column<decimal>(type: "numeric", nullable: false),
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
                    table.PrimaryKey("PK_evaluation_master_detail", x => x.id);
                    table.ForeignKey(
                        name: "FK_evaluation_master_detail_evaluation_master_detail_subject_g~",
                        column: x => x.subject_group,
                        principalSchema: "et",
                        principalTable: "evaluation_master_detail",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_evaluation_master_detail_evaluation_master_evaluation_maste~",
                        column: x => x.evaluation_master_id,
                        principalSchema: "et",
                        principalTable: "evaluation_master",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "language_lang",
                schema: "db",
                columns: table => new
                {
                    language_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    language_code_forname = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    language_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_language_lang", x => new { x.language_code, x.language_code_forname });
                    table.ForeignKey(
                        name: "FK_language_lang_language_language_code",
                        column: x => x.language_code,
                        principalSchema: "db",
                        principalTable: "language",
                        principalColumn: "language_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "list_item_group_lang",
                schema: "db",
                columns: table => new
                {
                    list_item_group_code = table.Column<string>(type: "character varying(100)", nullable: false),
                    list_item_code = table.Column<string>(type: "text", nullable: true),
                    list_item_name_tha = table.Column<string>(type: "text", nullable: true),
                    list_item_name_eng = table.Column<string>(type: "text", nullable: true),
                    sequence = table.Column<int>(type: "integer", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    attibute1 = table.Column<string>(type: "text", nullable: true),
                    attibute2 = table.Column<string>(type: "text", nullable: true),
                    attibute3 = table.Column<string>(type: "text", nullable: true),
                    attibute4 = table.Column<string>(type: "text", nullable: true),
                    attibute5 = table.Column<string>(type: "text", nullable: true),
                    list_item_short_name_tha = table.Column<string>(type: "text", nullable: true),
                    list_item_short_name_eng = table.Column<string>(type: "text", nullable: true),
                    list_item_code_mua = table.Column<string>(type: "text", nullable: true),
                    list_item_code_tha = table.Column<string>(type: "text", nullable: true),
                    list_item_code_eng = table.Column<string>(type: "text", nullable: true),
                    active = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("PK_list_item_group_lang", x => x.list_item_group_code);
                    table.ForeignKey(
                        name: "FK_list_item_group_lang_list_item_group_list_item_group_code",
                        column: x => x.list_item_group_code,
                        principalSchema: "db",
                        principalTable: "list_item_group",
                        principalColumn: "list_item_group_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "menu_label",
                schema: "su",
                columns: table => new
                {
                    menu_code = table.Column<string>(type: "text", nullable: false),
                    language_code = table.Column<string>(type: "text", nullable: false),
                    system_code = table.Column<string>(type: "text", nullable: true),
                    menu_name = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_menu_label", x => new { x.menu_code, x.language_code });
                    table.ForeignKey(
                        name: "FK_menu_label_menu_menu_code",
                        column: x => x.menu_code,
                        principalSchema: "su",
                        principalTable: "menu",
                        principalColumn: "menu_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "profile_lang",
                columns: table => new
                {
                    profile_code = table.Column<string>(type: "text", nullable: false),
                    language_code = table.Column<string>(type: "text", nullable: false),
                    profile_name = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_profile_lang", x => new { x.profile_code, x.language_code });
                    table.ForeignKey(
                        name: "FK_profile_lang_profile_profile_code",
                        column: x => x.profile_code,
                        principalSchema: "su",
                        principalTable: "profile",
                        principalColumn: "profile_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "profile_menu",
                schema: "su",
                columns: table => new
                {
                    profile_code = table.Column<string>(type: "text", nullable: false),
                    menu_code = table.Column<string>(type: "text", nullable: false),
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
                    table.PrimaryKey("PK_profile_menu", x => new { x.profile_code, x.menu_code });
                    table.ForeignKey(
                        name: "FK_profile_menu_profile_profile_code",
                        column: x => x.profile_code,
                        principalSchema: "su",
                        principalTable: "profile",
                        principalColumn: "profile_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "program_label",
                schema: "su",
                columns: table => new
                {
                    program_code = table.Column<string>(type: "text", nullable: false),
                    field_name = table.Column<string>(type: "text", nullable: false),
                    language_code = table.Column<string>(type: "text", nullable: false),
                    label_name = table.Column<string>(type: "text", nullable: true),
                    system_code = table.Column<string>(type: "text", nullable: true),
                    module_code = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("PK_program_label", x => new { x.program_code, x.field_name, x.language_code });
                    table.ForeignKey(
                        name: "FK_program_label_program_program_code",
                        column: x => x.program_code,
                        principalSchema: "su",
                        principalTable: "program",
                        principalColumn: "program_code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_matrix_master_detail",
                schema: "et",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    skill_matrix_master_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: true),
                    subject_group = table.Column<Guid>(type: "uuid", nullable: true),
                    descriptions = table.Column<string>(type: "text", nullable: true),
                    max_score = table.Column<decimal>(type: "numeric", nullable: false),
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
                    table.PrimaryKey("PK_skill_matrix_master_detail", x => x.id);
                    table.ForeignKey(
                        name: "FK_skill_matrix_master_detail_skill_matrix_master_detail_subje~",
                        column: x => x.subject_group,
                        principalSchema: "et",
                        principalTable: "skill_matrix_master_detail",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skill_matrix_master_detail_skill_matrix_master_skill_matrix~",
                        column: x => x.skill_matrix_master_id,
                        principalSchema: "et",
                        principalTable: "skill_matrix_master",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_profile",
                schema: "su",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    profile_code = table.Column<string>(type: "text", nullable: false),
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
                    table.PrimaryKey("PK_user_profile", x => new { x.user_id, x.profile_code });
                    table.ForeignKey(
                        name: "FK_user_profile_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "su",
                        principalTable: "user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_activity_log_activity_type_code",
                schema: "su",
                table: "activity_log",
                column: "activity_type_code");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_detail_evaluation_id",
                schema: "et",
                table: "evaluation_detail",
                column: "evaluation_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_master_detail_evaluation_master_id",
                schema: "et",
                table: "evaluation_master_detail",
                column: "evaluation_master_id");

            migrationBuilder.CreateIndex(
                name: "IX_evaluation_master_detail_subject_group",
                schema: "et",
                table: "evaluation_master_detail",
                column: "subject_group");

            migrationBuilder.CreateIndex(
                name: "IX_menu_main_menu",
                schema: "su",
                table: "menu",
                column: "main_menu");

            migrationBuilder.CreateIndex(
                name: "IX_skill_matrix_evaluation_id",
                schema: "et",
                table: "skill_matrix",
                column: "evaluation_id");

            migrationBuilder.CreateIndex(
                name: "IX_skill_matrix_master_detail_skill_matrix_master_id",
                schema: "et",
                table: "skill_matrix_master_detail",
                column: "skill_matrix_master_id");

            migrationBuilder.CreateIndex(
                name: "IX_skill_matrix_master_detail_subject_group",
                schema: "et",
                table: "skill_matrix_master_detail",
                column: "subject_group");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activity_log",
                schema: "su");

            migrationBuilder.DropTable(
                name: "ApiClient");

            migrationBuilder.DropTable(
                name: "content",
                schema: "su");

            migrationBuilder.DropTable(
                name: "db_currency",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "db_unit",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "employee",
                schema: "tm");

            migrationBuilder.DropTable(
                name: "evaluation_detail",
                schema: "et");

            migrationBuilder.DropTable(
                name: "evaluation_master_detail",
                schema: "et");

            migrationBuilder.DropTable(
                name: "in_goods",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "iv_service_item",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "language_lang",
                schema: "db");

            migrationBuilder.DropTable(
                name: "list_item_group_lang",
                schema: "db");

            migrationBuilder.DropTable(
                name: "member_hierarchy",
                schema: "tm");

            migrationBuilder.DropTable(
                name: "menu_label",
                schema: "su");

            migrationBuilder.DropTable(
                name: "message",
                schema: "su");

            migrationBuilder.DropTable(
                name: "parameter",
                schema: "su");

            migrationBuilder.DropTable(
                name: "profile_lang");

            migrationBuilder.DropTable(
                name: "profile_menu",
                schema: "su");

            migrationBuilder.DropTable(
                name: "program_label",
                schema: "su");

            migrationBuilder.DropTable(
                name: "qo_price_detail",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_price_master",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "qo_setup",
                schema: "Back-End-Team");

            migrationBuilder.DropTable(
                name: "skill_matrix",
                schema: "et");

            migrationBuilder.DropTable(
                name: "skill_matrix_master_detail",
                schema: "et");

            migrationBuilder.DropTable(
                name: "user_profile",
                schema: "su");

            migrationBuilder.DropTable(
                name: "activity_type",
                schema: "su");

            migrationBuilder.DropTable(
                name: "evaluation_master",
                schema: "et");

            migrationBuilder.DropTable(
                name: "language",
                schema: "db");

            migrationBuilder.DropTable(
                name: "list_item_group",
                schema: "db");

            migrationBuilder.DropTable(
                name: "menu",
                schema: "su");

            migrationBuilder.DropTable(
                name: "profile",
                schema: "su");

            migrationBuilder.DropTable(
                name: "program",
                schema: "su");

            migrationBuilder.DropTable(
                name: "evaluation",
                schema: "et");

            migrationBuilder.DropTable(
                name: "skill_matrix_master",
                schema: "et");

            migrationBuilder.DropTable(
                name: "user",
                schema: "su");
        }
    }
}
