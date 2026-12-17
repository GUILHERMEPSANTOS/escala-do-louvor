using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EscalaDoLouvor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "hymns",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    titulo = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    tom_musical = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tom_referencia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    letra = table.Column<string>(type: "text", nullable: false),
                    palavras_chave = table.Column<string[]>(type: "character varying(120)[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hymns", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "musicians",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    instruments = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_musicians", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "volunteer_responses",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    musico_id = table.Column<int>(type: "integer", nullable: false),
                    instrument = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_volunteer_responses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sunday_plans",
                columns: table => new
                {
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    palavra_do_lider = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    primeiro_hino_id = table.Column<int>(type: "integer", nullable: false),
                    segundo_hino_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    confirmation_confirmed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    confirmation_leader_words = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    confirmation_hymn_ids = table.Column<int[]>(type: "integer[]", nullable: true),
                    confirmation_assignments = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sunday_plans", x => x.date);
                    table.ForeignKey(
                        name: "fk_sunday_plans_hymns_first_hymn_id",
                        column: x => x.primeiro_hino_id,
                        principalTable: "hymns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sunday_plans_hymns_second_hymn_id",
                        column: x => x.segundo_hino_id,
                        principalTable: "hymns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "musician_unavailabilities",
                columns: table => new
                {
                    musico_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_musician_unavailabilities", x => new { x.musico_id, x.date });
                    table.ForeignKey(
                        name: "fk_musician_unavailabilities_musicians_musician_id",
                        column: x => x.musico_id,
                        principalTable: "musicians",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sunday_plan_assignments",
                columns: table => new
                {
                    data_escala = table.Column<DateOnly>(type: "date", nullable: false),
                    instrument = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    musico_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sunday_plan_assignments", x => new { x.data_escala, x.instrument });
                    table.ForeignKey(
                        name: "fk_sunday_plan_assignments_musicians_musician_id",
                        column: x => x.musico_id,
                        principalTable: "musicians",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sunday_plan_assignments_sunday_plans_plan_date",
                        column: x => x.data_escala,
                        principalTable: "sunday_plans",
                        principalColumn: "date",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_musician_unavailabilities_date",
                table: "musician_unavailabilities",
                column: "date");

            migrationBuilder.CreateIndex(
                name: "ix_sunday_plan_assignments_musician_id",
                table: "sunday_plan_assignments",
                column: "musico_id");

            migrationBuilder.CreateIndex(
                name: "ix_sunday_plans_first_hymn_id",
                table: "sunday_plans",
                column: "primeiro_hino_id");

            migrationBuilder.CreateIndex(
                name: "ix_sunday_plans_second_hymn_id",
                table: "sunday_plans",
                column: "segundo_hino_id");

            migrationBuilder.CreateIndex(
                name: "ix_volunteer_responses_date_musician_id_instrument",
                table: "volunteer_responses",
                columns: new[] { "date", "musico_id", "instrument" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_volunteer_responses_musician_id",
                table: "volunteer_responses",
                column: "musico_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "musician_unavailabilities");

            migrationBuilder.DropTable(
                name: "sunday_plan_assignments");

            migrationBuilder.DropTable(
                name: "volunteer_responses");

            migrationBuilder.DropTable(
                name: "musicians");

            migrationBuilder.DropTable(
                name: "sunday_plans");

            migrationBuilder.DropTable(
                name: "hymns");
        }
    }
}
