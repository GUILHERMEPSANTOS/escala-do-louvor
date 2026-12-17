using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class RespostaVoluntarioConfiguration
    : IEntityTypeConfiguration<RespostaVoluntario>
{
    public void Configure(EntityTypeBuilder<RespostaVoluntario> builder)
    {
        builder.ToTable("volunteer_responses");
        builder.HasKey(response => response.Id);
        builder.Property(response => response.Id).ValueGeneratedOnAdd();

        var instrumentConverter = new ValueConverter<Instrumento, string>(
            instrumento => Instrumentos.ParaNome(instrumento),
            name => Instrumentos.Parse(name));
        builder.Property(response => response.Instrumento)
            .HasConversion(instrumentConverter)
            .HasMaxLength(20)
            .IsRequired();

        var statusConverter = new ValueConverter<StatusResposta, string>(
            status => status == StatusResposta.Can ? "can" : "cannot",
            value => value == "can" ? StatusResposta.Can : StatusResposta.Cannot);
        builder.Property(response => response.Status)
            .HasConversion(statusConverter)
            .HasMaxLength(10)
            .IsRequired();

        // Sem FK para músicos de propósito: como na API original, excluir
        // um músico mantém as respostas já registradas dele.
        builder.HasIndex(response =>
                new { response.Date, response.MusicoId, response.Instrumento })
            .IsUnique();
        builder.HasIndex(response => response.MusicoId);
    }
}
