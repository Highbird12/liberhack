using BookLibrary.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BookLibrary.Data.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261128215600_AddBulgarianPdf")]
    partial class AddBulgarianPdf
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("BookLibrary.Models.Book", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("integer");
                NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("Id"));
                b.Property<string>("Author").IsRequired().HasColumnType("text");
                b.Property<string>("BulgarianPdf").HasColumnType("text");
                b.Property<string>("CoverUrl").HasColumnType("text");
                b.Property<string>("EnglishPdf").HasColumnType("text");
                b.Property<bool>("Hidden").HasColumnType("boolean");
                b.Property<string>("Language").HasColumnType("text");
                b.Property<string>("Nationality").IsRequired().HasColumnType("text");
                b.Property<string>("Summary").IsRequired().HasColumnType("text");
                b.Property<string>("Title").IsRequired().HasColumnType("text");
                b.Property<int?>("Year").HasColumnType("integer");
                b.HasKey("Id");
                b.ToTable("Books");
            });
#pragma warning restore 612, 618
        }
    }
}
