namespace AnimalClassifier.Infrastructure.Data.Configurations
{
    using AnimalClassifier.Core.Data.Entities;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    public class RecognitionConfiguration : IEntityTypeConfiguration<Recognition>
    {
        public void Configure(EntityTypeBuilder<Recognition> builder)
        {
            // The table and the cleared column keep the names they were made
            // with, so the schema stays the one every earlier version of the
            // app runs against, and going back to one undoes no migration.
            builder.ToTable("AnimalRecognitionLogs");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.FileName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(r => r.DateRecognized)
                .IsRequired();

            // The statistics read the recognitions made since a date, which
            // would otherwise mean reading every one ever made to find them.
            builder.HasIndex(r => r.DateRecognized);

            builder.Property(r => r.IsCleared)
                .HasColumnName("IsDeleted")
                .HasDefaultValue(false);

            builder.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
