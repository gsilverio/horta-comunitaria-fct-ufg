using System;
using HortaComunitaria.Api.Domain.Composting;
using HortaComunitaria.Api.Domain.History;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HortaComunitaria.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCompostDeliveries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:audit_operation", "corrected,created,invalidated")
                .Annotation("Npgsql:Enum:compost_origin", "drying_discard,garden_residue,harvest_loss,other")
                .Annotation("Npgsql:Enum:cultivation_status", "closed,in_progress")
                .Annotation("Npgsql:Enum:drying_status", "completed,in_progress")
                .Annotation("Npgsql:Enum:financial_nature", "actual,planned")
                .Annotation("Npgsql:Enum:irrigation_status", "completed,interrupted")
                .Annotation("Npgsql:Enum:material_type", "cutting,other,seed,seedling")
                .Annotation("Npgsql:Enum:measurement_quality", "normal,questionable")
                .Annotation("Npgsql:Enum:occurrence_status", "in_progress,open,resolved")
                .Annotation("Npgsql:Enum:planting_kind", "initial,replacement")
                .Annotation("Npgsql:Enum:record_validity", "invalid,valid")
                .Annotation("Npgsql:Enum:user_profile", "administrator,operator")
                .Annotation("Npgsql:Enum:volume_source", "estimated,measured")
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,")
                .OldAnnotation("Npgsql:Enum:audit_operation", "corrected,created,invalidated")
                .OldAnnotation("Npgsql:Enum:cultivation_status", "closed,in_progress")
                .OldAnnotation("Npgsql:Enum:drying_status", "completed,in_progress")
                .OldAnnotation("Npgsql:Enum:financial_nature", "actual,planned")
                .OldAnnotation("Npgsql:Enum:irrigation_status", "completed,interrupted")
                .OldAnnotation("Npgsql:Enum:material_type", "cutting,other,seed,seedling")
                .OldAnnotation("Npgsql:Enum:measurement_quality", "normal,questionable")
                .OldAnnotation("Npgsql:Enum:occurrence_status", "in_progress,open,resolved")
                .OldAnnotation("Npgsql:Enum:planting_kind", "initial,replacement")
                .OldAnnotation("Npgsql:Enum:record_validity", "invalid,valid")
                .OldAnnotation("Npgsql:Enum:user_profile", "administrator,operator")
                .OldAnnotation("Npgsql:Enum:volume_source", "estimated,measured")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "compost_deliveries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GardenId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeliveredOn = table.Column<DateOnly>(type: "date", nullable: false),
                    MassKg = table.Column<decimal>(type: "numeric(14,3)", precision: 14, scale: 3, nullable: false),
                    Origin = table.Column<CompostOrigin>(type: "compost_origin", nullable: false),
                    HarvestId = table.Column<Guid>(type: "uuid", nullable: true),
                    DryingLotId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResponsibleParticipantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Validity = table.Column<RecordValidity>(type: "record_validity", nullable: false),
                    CreationPayload = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compost_deliveries", x => x.Id);
                    table.UniqueConstraint("AK_compost_deliveries_GardenId_Id", x => new { x.GardenId, x.Id });
                    table.CheckConstraint("ck_compost_deliveries_mass", "\"MassKg\" > 0");
                    table.CheckConstraint("ck_compost_deliveries_origin", "(\"Origin\" = 'harvest_loss' AND \"HarvestId\" IS NOT NULL AND \"DryingLotId\" IS NULL) OR (\"Origin\" = 'drying_discard' AND \"DryingLotId\" IS NOT NULL AND \"HarvestId\" IS NULL) OR (\"Origin\" IN ('garden_residue', 'other') AND \"HarvestId\" IS NULL AND \"DryingLotId\" IS NULL)");
                    table.CheckConstraint("ck_compost_deliveries_version", "\"Version\" > 0");
                    table.ForeignKey(
                        name: "FK_compost_deliveries_drying_lots_GardenId_DryingLotId",
                        columns: x => new { x.GardenId, x.DryingLotId },
                        principalTable: "drying_lots",
                        principalColumns: new[] { "GardenId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compost_deliveries_gardens_GardenId",
                        column: x => x.GardenId,
                        principalTable: "gardens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compost_deliveries_harvests_GardenId_HarvestId",
                        columns: x => new { x.GardenId, x.HarvestId },
                        principalTable: "harvests",
                        principalColumns: new[] { "GardenId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compost_deliveries_participants_GardenId_ResponsiblePartici~",
                        columns: x => new { x.GardenId, x.ResponsibleParticipantId },
                        principalTable: "participants",
                        principalColumns: new[] { "GardenId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compost_deliveries_users_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compost_deliveries_GardenId_DeliveredOn_Id",
                table: "compost_deliveries",
                columns: new[] { "GardenId", "DeliveredOn", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_compost_deliveries_GardenId_DryingLotId",
                table: "compost_deliveries",
                columns: new[] { "GardenId", "DryingLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_compost_deliveries_GardenId_HarvestId",
                table: "compost_deliveries",
                columns: new[] { "GardenId", "HarvestId" });

            migrationBuilder.CreateIndex(
                name: "IX_compost_deliveries_GardenId_ResponsibleParticipantId",
                table: "compost_deliveries",
                columns: new[] { "GardenId", "ResponsibleParticipantId" });

            migrationBuilder.CreateIndex(
                name: "IX_compost_deliveries_RecordedByUserId",
                table: "compost_deliveries",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "ux_compost_deliveries_garden_operation",
                table: "compost_deliveries",
                columns: new[] { "GardenId", "OperationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compost_deliveries");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:audit_operation", "corrected,created,invalidated")
                .Annotation("Npgsql:Enum:cultivation_status", "closed,in_progress")
                .Annotation("Npgsql:Enum:drying_status", "completed,in_progress")
                .Annotation("Npgsql:Enum:financial_nature", "actual,planned")
                .Annotation("Npgsql:Enum:irrigation_status", "completed,interrupted")
                .Annotation("Npgsql:Enum:material_type", "cutting,other,seed,seedling")
                .Annotation("Npgsql:Enum:measurement_quality", "normal,questionable")
                .Annotation("Npgsql:Enum:occurrence_status", "in_progress,open,resolved")
                .Annotation("Npgsql:Enum:planting_kind", "initial,replacement")
                .Annotation("Npgsql:Enum:record_validity", "invalid,valid")
                .Annotation("Npgsql:Enum:user_profile", "administrator,operator")
                .Annotation("Npgsql:Enum:volume_source", "estimated,measured")
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,")
                .OldAnnotation("Npgsql:Enum:audit_operation", "corrected,created,invalidated")
                .OldAnnotation("Npgsql:Enum:compost_origin", "drying_discard,garden_residue,harvest_loss,other")
                .OldAnnotation("Npgsql:Enum:cultivation_status", "closed,in_progress")
                .OldAnnotation("Npgsql:Enum:drying_status", "completed,in_progress")
                .OldAnnotation("Npgsql:Enum:financial_nature", "actual,planned")
                .OldAnnotation("Npgsql:Enum:irrigation_status", "completed,interrupted")
                .OldAnnotation("Npgsql:Enum:material_type", "cutting,other,seed,seedling")
                .OldAnnotation("Npgsql:Enum:measurement_quality", "normal,questionable")
                .OldAnnotation("Npgsql:Enum:occurrence_status", "in_progress,open,resolved")
                .OldAnnotation("Npgsql:Enum:planting_kind", "initial,replacement")
                .OldAnnotation("Npgsql:Enum:record_validity", "invalid,valid")
                .OldAnnotation("Npgsql:Enum:user_profile", "administrator,operator")
                .OldAnnotation("Npgsql:Enum:volume_source", "estimated,measured")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");
        }
    }
}
