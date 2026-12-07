using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SubastaYa.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class InicialModelo21 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "item",
                columns: table => new
                {
                    id_item = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    rareza = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "comun"),
                    nivel_requerido = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    precio_base = table.Column<decimal>(type: "numeric(10,2)", nullable: false, defaultValue: 0m),
                    wow_entry = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_item", x => x.id_item);
                });

            migrationBuilder.CreateTable(
                name: "jugador",
                columns: table => new
                {
                    id_jugador = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    email = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    wow_account_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_jugador", x => x.id_jugador);
                });

            migrationBuilder.CreateTable(
                name: "auth_credencial",
                columns: table => new
                {
                    id_credencial = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_jugador = table.Column<int>(type: "integer", nullable: false),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    fecha_actualizacion = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auth_credencial", x => x.id_credencial);
                    table.ForeignKey(
                        name: "FK_auth_credencial_jugador_id_jugador",
                        column: x => x.id_jugador,
                        principalTable: "jugador",
                        principalColumn: "id_jugador",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "personaje",
                columns: table => new
                {
                    id_personaje = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_jugador = table.Column<int>(type: "integer", nullable: false),
                    nombre = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    nivel = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    clase = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    oro = table.Column<decimal>(type: "numeric(12,2)", nullable: false, defaultValue: 0m),
                    wow_guid = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_personaje", x => x.id_personaje);
                    table.CheckConstraint("ck_personaje_nivel_oro", "nivel >= 1 AND oro >= 0");
                    table.ForeignKey(
                        name: "FK_personaje_jugador_id_jugador",
                        column: x => x.id_jugador,
                        principalTable: "jugador",
                        principalColumn: "id_jugador",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "correo",
                columns: table => new
                {
                    id_correo = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_destinatario = table.Column<int>(type: "integer", nullable: false),
                    id_item = table.Column<int>(type: "integer", nullable: true),
                    cantidad = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    oro = table.Column<decimal>(type: "numeric(12,2)", nullable: false, defaultValue: 0m),
                    asunto = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "pendiente"),
                    fecha = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_correo", x => x.id_correo);
                    table.CheckConstraint("ck_estado_correo", "estado IN ('pendiente', 'leido', 'cobrado', 'devuelto')");
                    table.ForeignKey(
                        name: "FK_correo_item_id_item",
                        column: x => x.id_item,
                        principalTable: "item",
                        principalColumn: "id_item",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_correo_personaje_id_destinatario",
                        column: x => x.id_destinatario,
                        principalTable: "personaje",
                        principalColumn: "id_personaje",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventario",
                columns: table => new
                {
                    id_inventario = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_personaje = table.Column<int>(type: "integer", nullable: false),
                    id_item = table.Column<int>(type: "integer", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventario", x => x.id_inventario);
                    table.CheckConstraint("ck_inventario_cantidad", "cantidad > 0");
                    table.ForeignKey(
                        name: "FK_inventario_item_id_item",
                        column: x => x.id_item,
                        principalTable: "item",
                        principalColumn: "id_item",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_inventario_personaje_id_personaje",
                        column: x => x.id_personaje,
                        principalTable: "personaje",
                        principalColumn: "id_personaje",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "subasta",
                columns: table => new
                {
                    id_subasta = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_vendedor = table.Column<int>(type: "integer", nullable: false),
                    id_item = table.Column<int>(type: "integer", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    precio_salida = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    precio_compra_directa = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    duracion_horas = table.Column<int>(type: "integer", nullable: false, defaultValue: 24),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "activa"),
                    fecha_inicio = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    fecha_fin = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subasta", x => x.id_subasta);
                    table.CheckConstraint("ck_duracion_subasta", "duracion_horas IN (2, 8, 24)");
                    table.CheckConstraint("ck_estado_subasta", "estado IN ('activa', 'vendida', 'expirada', 'cancelada')");
                    table.ForeignKey(
                        name: "FK_subasta_item_id_item",
                        column: x => x.id_item,
                        principalTable: "item",
                        principalColumn: "id_item",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_subasta_personaje_id_vendedor",
                        column: x => x.id_vendedor,
                        principalTable: "personaje",
                        principalColumn: "id_personaje",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "comision",
                columns: table => new
                {
                    id_comision = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_subasta = table.Column<int>(type: "integer", nullable: false),
                    porcentaje = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    fecha = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_comision", x => x.id_comision);
                    table.ForeignKey(
                        name: "FK_comision_subasta_id_subasta",
                        column: x => x.id_subasta,
                        principalTable: "subasta",
                        principalColumn: "id_subasta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deposito",
                columns: table => new
                {
                    id_deposito = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_subasta = table.Column<int>(type: "integer", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    pagado = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    fecha = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposito", x => x.id_deposito);
                    table.ForeignKey(
                        name: "FK_deposito_subasta_id_subasta",
                        column: x => x.id_subasta,
                        principalTable: "subasta",
                        principalColumn: "id_subasta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "puja",
                columns: table => new
                {
                    id_puja = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_subasta = table.Column<int>(type: "integer", nullable: false),
                    id_comprador = table.Column<int>(type: "integer", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "activa"),
                    fecha = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_puja", x => x.id_puja);
                    table.CheckConstraint("ck_estado_puja", "estado IN ('activa', 'superada', 'ganadora')");
                    table.ForeignKey(
                        name: "FK_puja_personaje_id_comprador",
                        column: x => x.id_comprador,
                        principalTable: "personaje",
                        principalColumn: "id_personaje",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_puja_subasta_id_subasta",
                        column: x => x.id_subasta,
                        principalTable: "subasta",
                        principalColumn: "id_subasta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "transaccion",
                columns: table => new
                {
                    id_transaccion = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    id_subasta = table.Column<int>(type: "integer", nullable: false),
                    id_comprador = table.Column<int>(type: "integer", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    fecha = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transaccion", x => x.id_transaccion);
                    table.CheckConstraint("ck_tipo_transaccion", "tipo IN ('puja_ganadora', 'compra_directa')");
                    table.ForeignKey(
                        name: "FK_transaccion_personaje_id_comprador",
                        column: x => x.id_comprador,
                        principalTable: "personaje",
                        principalColumn: "id_personaje",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_transaccion_subasta_id_subasta",
                        column: x => x.id_subasta,
                        principalTable: "subasta",
                        principalColumn: "id_subasta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auth_credencial_id_jugador",
                table: "auth_credencial",
                column: "id_jugador",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_comision_id_subasta",
                table: "comision",
                column: "id_subasta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_correo_id_destinatario",
                table: "correo",
                column: "id_destinatario");

            migrationBuilder.CreateIndex(
                name: "IX_correo_id_item",
                table: "correo",
                column: "id_item");

            migrationBuilder.CreateIndex(
                name: "IX_deposito_id_subasta",
                table: "deposito",
                column: "id_subasta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventario_id_item",
                table: "inventario",
                column: "id_item");

            migrationBuilder.CreateIndex(
                name: "IX_inventario_id_personaje",
                table: "inventario",
                column: "id_personaje");

            migrationBuilder.CreateIndex(
                name: "IX_inventario_id_personaje_id_item",
                table: "inventario",
                columns: new[] { "id_personaje", "id_item" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_item_wow_entry",
                table: "item",
                column: "wow_entry",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_jugador_email",
                table: "jugador",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_jugador_wow_account_id",
                table: "jugador",
                column: "wow_account_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_personaje_id_jugador",
                table: "personaje",
                column: "id_jugador");

            migrationBuilder.CreateIndex(
                name: "IX_personaje_nombre",
                table: "personaje",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_personaje_wow_guid",
                table: "personaje",
                column: "wow_guid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_puja_id_comprador",
                table: "puja",
                column: "id_comprador");

            migrationBuilder.CreateIndex(
                name: "IX_puja_id_subasta",
                table: "puja",
                column: "id_subasta");

            migrationBuilder.CreateIndex(
                name: "IX_subasta_estado",
                table: "subasta",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "IX_subasta_fecha_fin",
                table: "subasta",
                column: "fecha_fin");

            migrationBuilder.CreateIndex(
                name: "IX_subasta_id_item",
                table: "subasta",
                column: "id_item");

            migrationBuilder.CreateIndex(
                name: "IX_subasta_id_vendedor",
                table: "subasta",
                column: "id_vendedor");

            migrationBuilder.CreateIndex(
                name: "IX_transaccion_id_comprador",
                table: "transaccion",
                column: "id_comprador");

            migrationBuilder.CreateIndex(
                name: "IX_transaccion_id_subasta",
                table: "transaccion",
                column: "id_subasta",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "auth_credencial");

            migrationBuilder.DropTable(
                name: "comision");

            migrationBuilder.DropTable(
                name: "correo");

            migrationBuilder.DropTable(
                name: "deposito");

            migrationBuilder.DropTable(
                name: "inventario");

            migrationBuilder.DropTable(
                name: "puja");

            migrationBuilder.DropTable(
                name: "transaccion");

            migrationBuilder.DropTable(
                name: "subasta");

            migrationBuilder.DropTable(
                name: "item");

            migrationBuilder.DropTable(
                name: "personaje");

            migrationBuilder.DropTable(
                name: "jugador");
        }
    }
}
