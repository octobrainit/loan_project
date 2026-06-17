using Fundo.Applications.WebApi.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fundo.Applications.WebApi.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// EF Core mapping for the <see cref="Loan"/> aggregate.
    /// </summary>
    public sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
    {
        public void Configure(EntityTypeBuilder<Loan> builder)
        {
            builder.ToTable("Loans");

            builder.HasKey(loan => loan.Id);

            builder.Property(loan => loan.ApplicantName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(loan => loan.Amount)
                .HasColumnType("decimal(18,2)");

            builder.Property(loan => loan.CurrentBalance)
                .HasColumnType("decimal(18,2)");

            builder.Property(loan => loan.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.HasIndex(loan => loan.Status);
        }
    }
}
