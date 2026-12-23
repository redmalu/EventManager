using EventManager.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManager.Data.DataAccess.Configurations
{
    public class EventConfiguration : IEntityTypeConfiguration<Event>
    {
        public void Configure(EntityTypeBuilder<Event> builder)
        {
            builder.ToTable("events");

            builder.HasKey(e => e.Id);
            
            builder.Property(e => e.Id)
                   .ValueGeneratedNever();

            builder.Property(a => a.Title)
                .IsRequired();

            builder.Property(a => a.StartAt)
                .IsRequired();
            
            builder.Property(a => a.EndAt)
                .IsRequired();

            builder.HasMany(a => a.Bookings)
                   .WithOne(a => a.Event)
                   .HasForeignKey(a => a.EventId)
                   .OnDelete(DeleteBehavior.Cascade);

        }
    }
}
