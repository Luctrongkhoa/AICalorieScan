using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CalAI.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: false),
                    gender = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    height_cm = table.Column<float>(type: "real", nullable: false),
                    weight_kg = table.Column<float>(type: "real", nullable: false),
                    activity_level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    goal_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "daily_summaries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    total_calories = table.Column<float>(type: "real", nullable: false),
                    total_protein = table.Column<float>(type: "real", nullable: false),
                    total_carbs = table.Column<float>(type: "real", nullable: false),
                    total_fat = table.Column<float>(type: "real", nullable: false),
                    goal_calories = table.Column<float>(type: "real", nullable: false),
                    is_goal_met = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_daily_summaries", x => x.id);
                    table.ForeignKey(
                        name: "fk_daily_summaries_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "food_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    meal_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    food_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    calories_per100g = table.Column<float>(type: "real", nullable: false),
                    portion_grams = table.Column<float>(type: "real", nullable: false),
                    protein_g = table.Column<float>(type: "real", nullable: false),
                    carbs_g = table.Column<float>(type: "real", nullable: false),
                    fat_g = table.Column<float>(type: "real", nullable: false),
                    image_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    logged_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_food_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_food_logs_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "nutrition_goals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    daily_calorie_target = table.Column<float>(type: "real", nullable: false),
                    protein_target_g = table.Column<float>(type: "real", nullable: false),
                    carb_target_g = table.Column<float>(type: "real", nullable: false),
                    fat_target_g = table.Column<float>(type: "real", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_nutrition_goals", x => x.id);
                    table.ForeignKey(
                        name: "fk_nutrition_goals_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_daily_summaries_user_id_date",
                table: "daily_summaries",
                columns: new[] { "user_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_food_logs_user_id_date",
                table: "food_logs",
                columns: new[] { "user_id", "date" });

            migrationBuilder.CreateIndex(
                name: "ix_nutrition_goals_user_id",
                table: "nutrition_goals",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                table: "users",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "daily_summaries");

            migrationBuilder.DropTable(
                name: "food_logs");

            migrationBuilder.DropTable(
                name: "nutrition_goals");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
