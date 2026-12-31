using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LearningPortal.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "EnrollmentIds",
                incrementBy: 10);

            migrationBuilder.CreateTable(
                name: "CourseFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    BlobName = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseFiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IdempotencyRecords",
                columns: table => new
                {
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: true),
                    ResponseBody = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecords", x => new { x.StudentId, x.Key });
                });

            migrationBuilder.CreateTable(
                name: "Instructors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instructors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutboxMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TraceParent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Students",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ObjectId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Students", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Courses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    InstructorId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Seats = table.Column<int>(type: "int", nullable: false),
                    PriceCents = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Courses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Courses_Instructors_InstructorId",
                        column: x => x.InstructorId,
                        principalTable: "Instructors",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Enrollments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConfirmationSentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enrollments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Enrollments_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Enrollments_Students_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Students",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lessons_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Courses",
                columns: new[] { "Id", "InstructorId", "PriceCents", "Seats", "Status", "Summary", "Title" },
                values: new object[] { 5, null, 0, 200, "Draft", "What the cloud is, and how its main services fit together.", "Cloud Basics" });

            migrationBuilder.InsertData(
                table: "Instructors",
                columns: new[] { "Id", "Name" },
                values: new object[] { 1, "Dr. Laura Thompson" });

            migrationBuilder.InsertData(
                table: "Courses",
                columns: new[] { "Id", "InstructorId", "PriceCents", "Seats", "Status", "Summary", "Title" },
                values: new object[,]
                {
                    { 1, 1, 0, 200, "Published", "Types, methods, classes and collections, from your first program to clean, testable code.", "C# Fundamentals" },
                    { 2, 1, 0, 200, "Published", "Build, validate and document REST APIs with minimal APIs and Swagger.", "ASP.NET Core Web APIs" },
                    { 3, 1, 4900, 200, "Published", "Components, state and data fetching in a typed React app built with Vite.", "React with TypeScript" },
                    { 4, 1, 3900, 200, "Published", "Queries, joins and indexes that every application developer needs.", "SQL for Developers" },
                    { 6, 1, 7900, 200, "Published", "Structure a .NET solution so that its business rules stay independent of frameworks.", "Clean Architecture" }
                });

            migrationBuilder.InsertData(
                table: "Lessons",
                columns: new[] { "Id", "CourseId", "Minutes", "Number", "Title" },
                values: new object[,]
                {
                    { 59, 5, 18, 1, "What the cloud is" },
                    { 60, 5, 12, 2, "Regions and zones" },
                    { 61, 5, 19, 3, "Compute" },
                    { 62, 5, 13, 4, "Storage" },
                    { 63, 5, 20, 5, "Networking" },
                    { 64, 5, 14, 6, "Costs" },
                    { 1, 1, 15, 1, "Your first C# program" },
                    { 2, 1, 9, 2, "Variables and types" },
                    { 3, 1, 16, 3, "Strings and formatting" },
                    { 4, 1, 10, 4, "Conditions" },
                    { 5, 1, 17, 5, "Loops" },
                    { 6, 1, 11, 6, "Methods" },
                    { 7, 1, 18, 7, "Classes and objects" },
                    { 8, 1, 12, 8, "Properties" },
                    { 9, 1, 19, 9, "Records" },
                    { 10, 1, 13, 10, "Interfaces" },
                    { 11, 1, 20, 11, "Collections" },
                    { 12, 1, 14, 12, "LINQ basics" },
                    { 13, 1, 8, 13, "Exceptions" },
                    { 14, 1, 15, 14, "Async and await" },
                    { 15, 1, 9, 15, "Unit tests" },
                    { 16, 1, 16, 16, "Course project" },
                    { 17, 2, 10, 1, "How a web API works" },
                    { 18, 2, 17, 2, "Your first minimal API" },
                    { 19, 2, 11, 3, "Routes and parameters" },
                    { 20, 2, 18, 4, "Request bodies" },
                    { 21, 2, 12, 5, "Validation" },
                    { 22, 2, 19, 6, "Status codes and results" },
                    { 23, 2, 13, 7, "Dependency injection" },
                    { 24, 2, 20, 8, "Configuration" },
                    { 25, 2, 14, 9, "Logging" },
                    { 26, 2, 8, 10, "EF Core with an API" },
                    { 27, 2, 15, 11, "Swagger and OpenAPI" },
                    { 28, 2, 9, 12, "CORS" },
                    { 29, 2, 16, 13, "Authentication basics" },
                    { 30, 2, 10, 14, "Authorization policies" },
                    { 31, 2, 17, 15, "Middleware" },
                    { 32, 2, 11, 16, "Health checks" },
                    { 33, 2, 18, 17, "Testing an API" },
                    { 34, 2, 12, 18, "Course project" },
                    { 35, 3, 19, 1, "Why React and TypeScript" },
                    { 36, 3, 13, 2, "Your first component" },
                    { 37, 3, 20, 3, "Props and types" },
                    { 38, 3, 14, 4, "State" },
                    { 39, 3, 8, 5, "Events and forms" },
                    { 40, 3, 15, 6, "Lists and keys" },
                    { 41, 3, 9, 7, "Effects" },
                    { 42, 3, 16, 8, "Fetching data" },
                    { 43, 3, 10, 9, "Loading and error states" },
                    { 44, 3, 17, 10, "Routing" },
                    { 45, 3, 11, 11, "Custom hooks" },
                    { 46, 3, 18, 12, "Context" },
                    { 47, 3, 12, 13, "Styling" },
                    { 48, 3, 19, 14, "Building for production" },
                    { 49, 3, 13, 15, "Testing components" },
                    { 50, 3, 20, 16, "Course project" },
                    { 51, 4, 14, 1, "Tables and rows" },
                    { 52, 4, 8, 2, "SELECT and WHERE" },
                    { 53, 4, 15, 3, "Joins" },
                    { 54, 4, 9, 4, "Grouping" },
                    { 55, 4, 16, 5, "INSERT, UPDATE and DELETE" },
                    { 56, 4, 10, 6, "Transactions" },
                    { 57, 4, 17, 7, "Indexes" },
                    { 58, 4, 11, 8, "SQL from C#" },
                    { 65, 6, 8, 1, "Layers and dependencies: Why it matters" },
                    { 66, 6, 15, 2, "Layers and dependencies: The building blocks" },
                    { 67, 6, 9, 3, "Layers and dependencies: A worked example" },
                    { 68, 6, 16, 4, "Layers and dependencies: Common mistakes" },
                    { 69, 6, 10, 5, "Layers and dependencies: Exercise review" },
                    { 70, 6, 17, 6, "The domain model: Why it matters" },
                    { 71, 6, 11, 7, "The domain model: The building blocks" },
                    { 72, 6, 18, 8, "The domain model: A worked example" },
                    { 73, 6, 12, 9, "The domain model: Common mistakes" },
                    { 74, 6, 19, 10, "The domain model: Exercise review" },
                    { 75, 6, 13, 11, "Entities and value objects: Why it matters" },
                    { 76, 6, 20, 12, "Entities and value objects: The building blocks" },
                    { 77, 6, 14, 13, "Entities and value objects: A worked example" },
                    { 78, 6, 8, 14, "Entities and value objects: Common mistakes" },
                    { 79, 6, 15, 15, "Entities and value objects: Exercise review" },
                    { 80, 6, 9, 16, "Use cases: Why it matters" },
                    { 81, 6, 16, 17, "Use cases: The building blocks" },
                    { 82, 6, 10, 18, "Use cases: A worked example" },
                    { 83, 6, 17, 19, "Use cases: Common mistakes" },
                    { 84, 6, 11, 20, "Use cases: Exercise review" },
                    { 85, 6, 18, 21, "Ports and adapters: Why it matters" },
                    { 86, 6, 12, 22, "Ports and adapters: The building blocks" },
                    { 87, 6, 19, 23, "Ports and adapters: A worked example" },
                    { 88, 6, 13, 24, "Ports and adapters: Common mistakes" },
                    { 89, 6, 20, 25, "Ports and adapters: Exercise review" },
                    { 90, 6, 14, 26, "Persistence: Why it matters" },
                    { 91, 6, 8, 27, "Persistence: The building blocks" },
                    { 92, 6, 15, 28, "Persistence: A worked example" },
                    { 93, 6, 9, 29, "Persistence: Common mistakes" },
                    { 94, 6, 16, 30, "Persistence: Exercise review" },
                    { 95, 6, 10, 31, "The web layer: Why it matters" },
                    { 96, 6, 17, 32, "The web layer: The building blocks" },
                    { 97, 6, 11, 33, "The web layer: A worked example" },
                    { 98, 6, 18, 34, "The web layer: Common mistakes" },
                    { 99, 6, 12, 35, "The web layer: Exercise review" },
                    { 100, 6, 19, 36, "Validation: Why it matters" },
                    { 101, 6, 13, 37, "Validation: The building blocks" },
                    { 102, 6, 20, 38, "Validation: A worked example" },
                    { 103, 6, 14, 39, "Validation: Common mistakes" },
                    { 104, 6, 8, 40, "Validation: Exercise review" },
                    { 105, 6, 15, 41, "Cross-cutting concerns: Why it matters" },
                    { 106, 6, 9, 42, "Cross-cutting concerns: The building blocks" },
                    { 107, 6, 16, 43, "Cross-cutting concerns: A worked example" },
                    { 108, 6, 10, 44, "Cross-cutting concerns: Common mistakes" },
                    { 109, 6, 17, 45, "Cross-cutting concerns: Exercise review" },
                    { 110, 6, 11, 46, "Testing each layer: Why it matters" },
                    { 111, 6, 18, 47, "Testing each layer: The building blocks" },
                    { 112, 6, 12, 48, "Testing each layer: A worked example" },
                    { 113, 6, 19, 49, "Testing each layer: Common mistakes" },
                    { 114, 6, 13, 50, "Testing each layer: Exercise review" },
                    { 115, 6, 20, 51, "Modular monoliths: Why it matters" },
                    { 116, 6, 14, 52, "Modular monoliths: The building blocks" },
                    { 117, 6, 8, 53, "Modular monoliths: A worked example" },
                    { 118, 6, 15, 54, "Modular monoliths: Common mistakes" },
                    { 119, 6, 9, 55, "Modular monoliths: Exercise review" },
                    { 120, 6, 16, 56, "Evolving the architecture: Why it matters" },
                    { 121, 6, 10, 57, "Evolving the architecture: The building blocks" },
                    { 122, 6, 17, 58, "Evolving the architecture: A worked example" },
                    { 123, 6, 11, 59, "Evolving the architecture: Common mistakes" },
                    { 124, 6, 18, 60, "Evolving the architecture: Exercise review" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseFiles_BlobName",
                table: "CourseFiles",
                column: "BlobName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseFiles_CourseId",
                table: "CourseFiles",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_InstructorId",
                table: "Courses",
                column: "InstructorId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId",
                table: "Enrollments",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId",
                table: "Enrollments",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseId",
                table: "Lessons",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_SentAt_CreatedAt",
                table: "OutboxMessages",
                columns: new[] { "SentAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Students_ObjectId",
                table: "Students",
                column: "ObjectId",
                unique: true,
                filter: "[ObjectId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseFiles");

            migrationBuilder.DropTable(
                name: "Enrollments");

            migrationBuilder.DropTable(
                name: "IdempotencyRecords");

            migrationBuilder.DropTable(
                name: "Lessons");

            migrationBuilder.DropTable(
                name: "OutboxMessages");

            migrationBuilder.DropTable(
                name: "Students");

            migrationBuilder.DropTable(
                name: "Courses");

            migrationBuilder.DropTable(
                name: "Instructors");

            migrationBuilder.DropSequence(
                name: "EnrollmentIds");
        }
    }
}
