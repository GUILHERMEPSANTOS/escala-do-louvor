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
        builder.HasKey(resposta => resposta.Id);
        builder.Property(resposta => resposta.Id).ValueGeneratedOnAdd();

        var instrumentConverter = new ValueConverter<Instrumento, string>(
            instrumento => Instrumentos.ParaNome(instrumento),
            nome => Instrumentos.Parse(nome));
        builder.Property(resposta => resposta.Instrumento)
            .HasConversion(instrumentConverter)
            .HasMaxLength(20)
            .IsRequired();

        var statusConverter = new ValueConverter<StatusResposta, string>(
            status => status == StatusResposta.Can ? "can" : "cannot",
            valor => valor == "can" ? StatusResposta.Can : StatusResposta.Cannot);
        builder.Property(resposta => resposta.Status)
            .HasConversion(statusConverter)
            .HasMaxLength(10)
            .IsRequired();

        // Sem FK para músicos de propósito: como na API original, excluir
        // um músico mantém as respostas já registradas dele.
        builder.HasIndex(resposta =>
                new { resposta.Date, resposta.MusicoId, resposta.Instrumento })
            .IsUnique();
        builder.HasIndex(resposta => resposta.MusicoId);
    }
}
