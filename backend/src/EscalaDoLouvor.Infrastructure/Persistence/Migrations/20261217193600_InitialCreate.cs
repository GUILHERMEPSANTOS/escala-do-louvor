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
                    title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    musical_key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reference_key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    lyrics = table.Column<string>(type: "text", nullable: false),
                    keywords = table.Column<string[]>(type: "character varying(120)[]", nullable: false)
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
                    musician_id = table.Column<int>(type: "integer", nullable: false),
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
                    leader_words = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    first_hymn_id = table.Column<int>(type: "integer", nullable: false),
                    second_hymn_id = table.Column<int>(type: "integer", nullable: false),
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
                        column: x => x.first_hymn_id,
                        principalTable: "hymns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sunday_plans_hymns_second_hymn_id",
                        column: x => x.second_hymn_id,
                        principalTable: "hymns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "musician_unavailabilities",
                columns: table => new
                {
                    musician_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_musician_unavailabilities", x => new { x.musician_id, x.date });
                    table.ForeignKey(
                        name: "fk_musician_unavailabilities_musicians_musician_id",
                        column: x => x.musician_id,
                        principalTable: "musicians",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sunday_plan_assignments",
                columns: table => new
                {
                    plan_date = table.Column<DateOnly>(type: "date", nullable: false),
                    instrument = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    musician_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sunday_plan_assignments", x => new { x.plan_date, x.instrument });
                    table.ForeignKey(
                        name: "fk_sunday_plan_assignments_musicians_musician_id",
                        column: x => x.musician_id,
                        principalTable: "musicians",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sunday_plan_assignments_sunday_plans_plan_date",
                        column: x => x.plan_date,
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
                column: "musician_id");

            migrationBuilder.CreateIndex(
                name: "ix_sunday_plans_first_hymn_id",
                table: "sunday_plans",
                column: "first_hymn_id");

            migrationBuilder.CreateIndex(
                name: "ix_sunday_plans_second_hymn_id",
                table: "sunday_plans",
                column: "second_hymn_id");

            migrationBuilder.CreateIndex(
                name: "ix_volunteer_responses_date_musician_id_instrument",
                table: "volunteer_responses",
                columns: new[] { "date", "musician_id", "instrument" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_volunteer_responses_musician_id",
                table: "volunteer_responses",
                column: "musician_id");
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
