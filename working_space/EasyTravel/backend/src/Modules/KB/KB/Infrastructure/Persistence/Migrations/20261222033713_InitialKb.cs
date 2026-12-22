using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KB.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialKb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kb");

            migrationBuilder.CreateTable(
                name: "places",
                schema: "kb",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    aliases = table.Column<string[]>(type: "text[]", nullable: false),
                    category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    area = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ward = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    lat = table.Column<double>(type: "double precision", nullable: false),
                    lng = table.Column<double>(type: "double precision", nullable: false),
                    location_source = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    opening_hours = table.Column<string>(type: "jsonb", nullable: true),
                    opening_hours_note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    price_min_vnd = table.Column<int>(type: "integer", nullable: true),
                    price_max_vnd = table.Column<int>(type: "integer", nullable: true),
                    price_note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    typical_visit_minutes = table.Column<short>(type: "smallint", nullable: true),
                    indoor = table.Column<bool>(type: "boolean", nullable: true),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    tags = table.Column<string[]>(type: "text[]", nullable: false),
                    sources = table.Column<string>(type: "jsonb", nullable: false),
                    verification_status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    verified_at = table.Column<DateOnly>(type: "date", nullable: true),
                    verified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    content_hash = table.Column<string>(type: "char(64)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_places", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "narrations",
                schema: "kb",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    place_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    content = table.Column<string>(type: "character varying(3000)", maxLength: 3000, nullable: false),
                    word_count = table.Column<short>(type: "smallint", nullable: false),
                    sources = table.Column<string>(type: "jsonb", nullable: false),
                    verification_status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    verified_at = table.Column<DateOnly>(type: "date", nullable: true),
                    verified_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    content_hash = table.Column<string>(type: "char(64)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_narrations", x => x.id);
                    table.ForeignKey(
                        name: "FK_narrations_places_place_id",
                        column: x => x.place_id,
                        principalSchema: "kb",
                        principalTable: "places",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_narrations_place_id",
                schema: "kb",
                table: "narrations",
                column: "place_id");

            migrationBuilder.CreateIndex(
                name: "IX_narrations_slug",
                schema: "kb",
                table: "narrations",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_places_category_active",
                schema: "kb",
                table: "places",
                columns: new[] { "category", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_places_slug",
                schema: "kb",
                table: "places",
                column: "slug",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "narrations",
                schema: "kb");

            migrationBuilder.DropTable(
                name: "places",
                schema: "kb");
        }
    }
}
