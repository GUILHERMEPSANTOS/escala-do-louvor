using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class HymnConfiguration : IEntityTypeConfiguration<Hymn>
{
    public void Configure(EntityTypeBuilder<Hymn> builder)
    {
        builder.ToTable("hymns");
        builder.HasKey(hymn => hymn.Id);
        builder.Property(hymn => hymn.Id).ValueGeneratedOnAdd();

        builder.Property(hymn => hymn.Title).HasMaxLength(160).IsRequired();
        builder.Property(hymn => hymn.MusicalKey).HasMaxLength(20).IsRequired();
        builder.Property(hymn => hymn.ReferenceKey).HasMaxLength(20).IsRequired();
        builder.Property(hymn => hymn.Lyrics).IsRequired();

        // Coleção primitiva de textos (text[] no PostgreSQL), na ordem cadastrada.
        builder.PrimitiveCollection(hymn => hymn.Keywords)
            .ElementType()
            .HasMaxLength(120);
    }
}
