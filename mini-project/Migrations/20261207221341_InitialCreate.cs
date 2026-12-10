using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mini_project.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "CATEGORY",
                columns: table => new
                {
                    category_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    category_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CATEGORY", x => x.category_id);
                });

            migrationBuilder.CreateTable(
                name: "DRIVER",
                columns: table => new
                {
                    driver_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    driver_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    vehicle_number = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DRIVER", x => x.driver_id);
                });

            migrationBuilder.CreateTable(
                name: "OTP_VERIFICATION",
                columns: table => new
                {
                    otp_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    otp_code = table.Column<string>(type: "TEXT", nullable: false),
                    expiry_time = table.Column<DateTime>(type: "TEXT", nullable: false),
                    is_verified = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OTP_VERIFICATION", x => x.otp_id);
                });

            migrationBuilder.CreateTable(
                name: "SampleEntities",
                columns: table => new
                {
                    code = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    value = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SampleEntities", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "ADDRESS",
                columns: table => new
                {
                    address_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    recipient_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    address_line = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    city = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    postcode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    state = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    latitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    longitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    is_default = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ADDRESS", x => x.address_id);
                    table.ForeignKey(
                        name: "FK_ADDRESS_AppUsers_user_id",
                        column: x => x.user_id,
                        principalTable: "AppUsers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CART",
                columns: table => new
                {
                    cart_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false),
                    updated_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CART", x => x.cart_id);
                    table.ForeignKey(
                        name: "FK_CART_AppUsers_user_id",
                        column: x => x.user_id,
                        principalTable: "AppUsers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PRODUCT",
                columns: table => new
                {
                    product_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    category_id = table.Column<int>(type: "INTEGER", nullable: false),
                    product_name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    price = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    stock_quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    low_stock_threshold = table.Column<int>(type: "INTEGER", nullable: false),
                    product_image = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    availability = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PRODUCT", x => x.product_id);
                    table.ForeignKey(
                        name: "FK_PRODUCT_CATEGORY_category_id",
                        column: x => x.category_id,
                        principalTable: "CATEGORY",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ORDERS",
                columns: table => new
                {
                    order_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    address_id = table.Column<int>(type: "INTEGER", nullable: false),
                    order_date = table.Column<DateTime>(type: "TEXT", nullable: false),
                    total_amount = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    order_status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDERS", x => x.order_id);
                    table.ForeignKey(
                        name: "FK_ORDERS_ADDRESS_address_id",
                        column: x => x.address_id,
                        principalTable: "ADDRESS",
                        principalColumn: "address_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ORDERS_AppUsers_user_id",
                        column: x => x.user_id,
                        principalTable: "AppUsers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CART_ITEM",
                columns: table => new
                {
                    cart_item_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    cart_id = table.Column<int>(type: "INTEGER", nullable: false),
                    product_id = table.Column<int>(type: "INTEGER", nullable: false),
                    quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    subtotal = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CART_ITEM", x => x.cart_item_id);
                    table.ForeignKey(
                        name: "FK_CART_ITEM_CART_cart_id",
                        column: x => x.cart_id,
                        principalTable: "CART",
                        principalColumn: "cart_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CART_ITEM_PRODUCT_product_id",
                        column: x => x.product_id,
                        principalTable: "PRODUCT",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DELIVERY",
                columns: table => new
                {
                    delivery_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    driver_id = table.Column<int>(type: "INTEGER", nullable: false),
                    delivery_status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    pickup_time = table.Column<DateTime>(type: "TEXT", nullable: true),
                    delivered_time = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DELIVERY", x => x.delivery_id);
                    table.ForeignKey(
                        name: "FK_DELIVERY_DRIVER_driver_id",
                        column: x => x.driver_id,
                        principalTable: "DRIVER",
                        principalColumn: "driver_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DELIVERY_ORDERS_order_id",
                        column: x => x.order_id,
                        principalTable: "ORDERS",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ORDER_ITEM",
                columns: table => new
                {
                    order_item_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    product_id = table.Column<int>(type: "INTEGER", nullable: false),
                    quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    unit_price = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    subtotal = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDER_ITEM", x => x.order_item_id);
                    table.ForeignKey(
                        name: "FK_ORDER_ITEM_ORDERS_order_id",
                        column: x => x.order_id,
                        principalTable: "ORDERS",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ORDER_ITEM_PRODUCT_product_id",
                        column: x => x.product_id,
                        principalTable: "PRODUCT",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PAYMENT",
                columns: table => new
                {
                    payment_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    payment_method = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    amount = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    payment_status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    payment_date = table.Column<DateTime>(type: "TEXT", nullable: true),
                    transaction_id = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PAYMENT", x => x.payment_id);
                    table.ForeignKey(
                        name: "FK_PAYMENT_ORDERS_order_id",
                        column: x => x.order_id,
                        principalTable: "ORDERS",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "REVIEW",
                columns: table => new
                {
                    review_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    product_id = table.Column<int>(type: "INTEGER", nullable: false),
                    order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    rating = table.Column<int>(type: "INTEGER", nullable: false),
                    comment = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    review_date = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REVIEW", x => x.review_id);
                    table.ForeignKey(
                        name: "FK_REVIEW_AppUsers_user_id",
                        column: x => x.user_id,
                        principalTable: "AppUsers",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_REVIEW_ORDERS_order_id",
                        column: x => x.order_id,
                        principalTable: "ORDERS",
                        principalColumn: "order_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_REVIEW_PRODUCT_product_id",
                        column: x => x.product_id,
                        principalTable: "PRODUCT",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TRACKING_LOCATION",
                columns: table => new
                {
                    tracking_id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    delivery_id = table.Column<int>(type: "INTEGER", nullable: false),
                    latitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    longitude = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    recorded_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TRACKING_LOCATION", x => x.tracking_id);
                    table.ForeignKey(
                        name: "FK_TRACKING_LOCATION_DELIVERY_delivery_id",
                        column: x => x.delivery_id,
                        principalTable: "DELIVERY",
                        principalColumn: "delivery_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ADDRESS_user_id",
                table: "ADDRESS",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_CART_user_id",
                table: "CART",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_CART_ITEM_cart_id",
                table: "CART_ITEM",
                column: "cart_id");

            migrationBuilder.CreateIndex(
                name: "IX_CART_ITEM_product_id",
                table: "CART_ITEM",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERY_driver_id",
                table: "DELIVERY",
                column: "driver_id");

            migrationBuilder.CreateIndex(
                name: "IX_DELIVERY_order_id",
                table: "DELIVERY",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ORDER_ITEM_order_id",
                table: "ORDER_ITEM",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_ORDER_ITEM_product_id",
                table: "ORDER_ITEM",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_ORDERS_address_id",
                table: "ORDERS",
                column: "address_id");

            migrationBuilder.CreateIndex(
                name: "IX_ORDERS_user_id",
                table: "ORDERS",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_PAYMENT_order_id",
                table: "PAYMENT",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_PRODUCT_category_id",
                table: "PRODUCT",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_REVIEW_order_id",
                table: "REVIEW",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_REVIEW_product_id",
                table: "REVIEW",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_REVIEW_user_id",
                table: "REVIEW",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_TRACKING_LOCATION_delivery_id",
                table: "TRACKING_LOCATION",
                column: "delivery_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CART_ITEM");

            migrationBuilder.DropTable(
                name: "ORDER_ITEM");

            migrationBuilder.DropTable(
                name: "OTP_VERIFICATION");

            migrationBuilder.DropTable(
                name: "PAYMENT");

            migrationBuilder.DropTable(
                name: "REVIEW");

            migrationBuilder.DropTable(
                name: "SampleEntities");

            migrationBuilder.DropTable(
                name: "TRACKING_LOCATION");

            migrationBuilder.DropTable(
                name: "CART");

            migrationBuilder.DropTable(
                name: "PRODUCT");

            migrationBuilder.DropTable(
                name: "DELIVERY");

            migrationBuilder.DropTable(
                name: "CATEGORY");

            migrationBuilder.DropTable(
                name: "DRIVER");

            migrationBuilder.DropTable(
                name: "ORDERS");

            migrationBuilder.DropTable(
                name: "ADDRESS");

            migrationBuilder.DropTable(
                name: "AppUsers");
        }
    }
}
