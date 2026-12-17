using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class MusicianConfiguration : IEntityTypeConfiguration<Musician>
{
    public void Configure(EntityTypeBuilder<Musician> builder)
    {
        builder.ToTable("musicians");
        builder.HasKey(musician => musician.Id);
        builder.Property(musician => musician.Id).ValueGeneratedOnAdd();
        builder.Property(musician => musician.Name).HasMaxLength(120).IsRequired();

        // Funções como text[] com os nomes exibidos ("Violão", "Teclado"...),
        // preservando a ordem cadastrada.
        var instrumentsConverter =
            new ValueConverter<IReadOnlyList<Instrument>, List<string>>(
                instruments => instruments.Select(Instruments.ToName).ToList(),
                names => names.Select(Instruments.Parse).ToList());
        var instrumentsComparer = new ValueComparer<IReadOnlyList<Instrument>>(
            (left, right) => left!.SequenceEqual(right!),
            instruments => instruments.Aggregate(
                0, (hash, instrument) => HashCode.Combine(hash, instrument.GetHashCode())),
            instruments => instruments.ToList());
        builder.Property(musician => musician.Instruments)
            .HasField("_instruments")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .HasConversion(instrumentsConverter, instrumentsComparer)
            .HasColumnType("text[]")
            .IsRequired();

        builder.HasMany(musician => musician.Unavailabilities)
            .WithOne()
            .HasForeignKey(unavailability => unavailability.MusicianId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MusicianUnavailabilityConfiguration
    : IEntityTypeConfiguration<MusicianUnavailability>
{
    public void Configure(EntityTypeBuilder<MusicianUnavailability> builder)
    {
        builder.ToTable("musician_unavailabilities");
        builder.HasKey(unavailability =>
            new { unavailability.MusicianId, unavailability.Date });
        builder.HasIndex(unavailability => unavailability.Date);
    }
}
