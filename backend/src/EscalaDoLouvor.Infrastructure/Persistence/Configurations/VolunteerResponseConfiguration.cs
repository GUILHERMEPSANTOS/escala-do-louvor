using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class VolunteerResponseConfiguration
    : IEntityTypeConfiguration<VolunteerResponse>
{
    public void Configure(EntityTypeBuilder<VolunteerResponse> builder)
    {
        builder.ToTable("volunteer_responses");
        builder.HasKey(response => response.Id);
        builder.Property(response => response.Id).ValueGeneratedOnAdd();

        var instrumentConverter = new ValueConverter<Instrument, string>(
            instrument => Instruments.ToName(instrument),
            name => Instruments.Parse(name));
        builder.Property(response => response.Instrument)
            .HasConversion(instrumentConverter)
            .HasMaxLength(20)
            .IsRequired();

        var statusConverter = new ValueConverter<ResponseStatus, string>(
            status => status == ResponseStatus.Can ? "can" : "cannot",
            value => value == "can" ? ResponseStatus.Can : ResponseStatus.Cannot);
        builder.Property(response => response.Status)
            .HasConversion(statusConverter)
            .HasMaxLength(10)
            .IsRequired();

        // Sem FK para músicos de propósito: como na API original, excluir
        // um músico mantém as respostas já registradas dele.
        builder.HasIndex(response =>
                new { response.Date, response.MusicianId, response.Instrument })
            .IsUnique();
        builder.HasIndex(response => response.MusicianId);
    }
}
