using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class HinoConfiguration : IEntityTypeConfiguration<Hino>
{
    public void Configure(EntityTypeBuilder<Hino> builder)
    {
        builder.ToTable("hinos");
        builder.HasKey(hino => hino.Id);
        builder.Property(hino => hino.Id).ValueGeneratedOnAdd();

        builder.Property(hino => hino.Titulo).HasMaxLength(160).IsRequired();
        builder.Property(hino => hino.TomMusical).HasMaxLength(20).IsRequired();
        builder.Property(hino => hino.TomReferencia).HasMaxLength(20).IsRequired();
        builder.Property(hino => hino.Letra).IsRequired();

        // Coleção primitiva de textos (texto[] no PostgreSQL), na ordem cadastrada.
        builder.PrimitiveCollection(hino => hino.PalavrasChave)
            .ElementType()
            .HasMaxLength(120);
    }
}
