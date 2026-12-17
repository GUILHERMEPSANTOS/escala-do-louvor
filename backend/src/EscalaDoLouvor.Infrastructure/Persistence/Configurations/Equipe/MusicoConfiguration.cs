using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class MusicoConfiguration : IEntityTypeConfiguration<Musico>
{
    public void Configure(EntityTypeBuilder<Musico> builder)
    {
        builder.ToTable("musicos");
        builder.HasKey(musico => musico.Id);
        builder.Property(musico => musico.Id).ValueGeneratedOnAdd();
        builder.Property(musico => musico.Name).HasMaxLength(120).IsRequired();

        // Funções como texto[] com os nomes exibidos ("Violão", "Teclado"...),
        // preservando a ordem cadastrada.
        var instrumentsConverter =
            new ValueConverter<IReadOnlyList<Instrumento>, List<string>>(
                instruments => instruments.Select(Instrumentos.ParaNome).ToList(),
                names => names.Select(Instrumentos.Parse).ToList());
        var instrumentsComparer = new ValueComparer<IReadOnlyList<Instrumento>>(
            (left, right) => left!.SequenceEqual(right!),
            instruments => instruments.Aggregate(
                0, (hash, instrumento) => HashCode.Combine(hash, instrumento.GetHashCode())),
            instruments => instruments.ToList());
        builder.Property(musico => musico.Instrumentos)
            .HasField("_instruments")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(instrumentsConverter, instrumentsComparer)
            .HasColumnType("texto[]")
            .IsRequired();

        builder.HasMany(musico => musico.Indisponibilidades)
            .WithOne()
            .HasForeignKey(unavailability => unavailability.MusicoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class IndisponibilidadeMusicoConfiguration
    : IEntityTypeConfiguration<IndisponibilidadeMusico>
{
    public void Configure(EntityTypeBuilder<IndisponibilidadeMusico> builder)
    {
        builder.ToTable("musician_unavailabilities");
        builder.HasKey(unavailability =>
            new { unavailability.MusicoId, unavailability.Date });
        builder.HasIndex(unavailability => unavailability.Date);
    }
}
