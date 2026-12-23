using EventManager.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManager.Data.DataAccess.Configurations
{
    public class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("bookings");
            builder.HasKey(b  => b.Id);
            
            builder.Property(b => b.Id)
                .IsRequired()
                .ValueGeneratedNever();

            builder.Property(b => b.Status)
                .HasConversion<string>();

            builder.HasOne(a => a.Event)
                .WithMany(a => a.Bookings)
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
