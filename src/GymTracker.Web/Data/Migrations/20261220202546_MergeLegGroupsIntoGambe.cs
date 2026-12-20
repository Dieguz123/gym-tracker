using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymTracker.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class MergeLegGroupsIntoGambe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Anche gli esercizi creati a mano, non solo quelli del seed: il gruppo è salvato come testo.
            migrationBuilder.Sql("UPDATE \"Exercises\" SET \"MuscleGroup\" = 'Gambe' WHERE \"MuscleGroup\" IN ('Quadricipiti', 'Femorali', 'Glutei', 'Polpacci');");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 14,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 15,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 16,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 17,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 18,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 19,
                column: "MuscleGroup",
                value: "Gambe");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 20,
                column: "MuscleGroup",
                value: "Gambe");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 14,
                column: "MuscleGroup",
                value: "Quadricipiti");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 15,
                column: "MuscleGroup",
                value: "Quadricipiti");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 16,
                column: "MuscleGroup",
                value: "Quadricipiti");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 17,
                column: "MuscleGroup",
                value: "Femorali");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 18,
                column: "MuscleGroup",
                value: "Femorali");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 19,
                column: "MuscleGroup",
                value: "Glutei");

            migrationBuilder.UpdateData(
                table: "Exercises",
                keyColumn: "Id",
                keyValue: 20,
                column: "MuscleGroup",
                value: "Polpacci");
        }
    }
}
