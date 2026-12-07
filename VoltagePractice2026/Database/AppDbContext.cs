using System;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VoltagePractice2026.Models;

namespace VoltagePractice2026.Database
{
    public class AppDbContext : DbContext
    {
        public DbSet<Measurement> Measurements { get; set; }

        protected override void OnConfiguring(
            DbContextOptionsBuilder optionsBuilder)
        {
            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Port = 5432,
                Database = "voltage_db",
                Username = "postgres",
                Password = Environment.GetEnvironmentVariable(
                    "VOLTAGE_DB_PASSWORD")
            }.ConnectionString;

            optionsBuilder.UseNpgsql(connectionString);
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Measurement>(entity =>
            {
                entity.ToTable("measurements");

                entity.HasKey(m => m.Id);

                entity.Property(m => m.Id)
                    .HasColumnName("id");

                entity.Property(m => m.DeviceName)
                    .HasColumnName("device_name");

                entity.Property(m => m.ParameterName)
                    .HasColumnName("parameter_name");

                entity.Property(m => m.Value)
                    .HasColumnName("value");

                entity.Property(m => m.RecordedAt)
                    .HasColumnName("recorded_at");
            });
        }
    }
}