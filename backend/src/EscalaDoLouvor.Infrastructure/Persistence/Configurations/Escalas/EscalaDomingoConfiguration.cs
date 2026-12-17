using System.Text.Json;
using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class EscalaDomingoConfiguration : IEntityTypeConfiguration<EscalaDomingo>
{
    public void Configure(EntityTypeBuilder<EscalaDomingo> builder)
    {
        builder.ToTable("sunday_plans");

        // A data do domingo é a chave natural do plano.
        builder.HasKey(escala => escala.Date);
        builder.Property(escala => escala.Date).ValueGeneratedNever();

        builder.Property(escala => escala.PalavraDoLider).HasMaxLength(200).IsRequired();
        builder.Property(escala => escala.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Hino>()
            .WithMany()
            .HasForeignKey(escala => escala.PrimeiroHinoId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Hino>()
            .WithMany()
            .HasForeignKey(escala => escala.SegundoHinoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(escala => escala.Alocacoes)
            .WithOne()
            .HasForeignKey(assignment => assignment.DataEscala)
            .OnDelete(DeleteBehavior.Cascade);

        // Snapshot da confirmação como colunas do próprio plano
        // (todas nulas enquanto o domingo é rascunho).
        builder.OwnsOne(escala => escala.Confirmacao, snapshot =>
        {
            snapshot.Property(item => item.ConfirmadoEmUtc)
                .HasColumnName("confirmation_confirmed_at_utc");
            snapshot.Property(item => item.PalavraDoLider)
                .HasColumnName("confirmation_leader_words")
                .HasMaxLength(200);
            snapshot.PrimitiveCollection(item => item.HinosIds)
                .HasColumnName("confirmation_hymn_ids");

            var assignmentsConverter =
                new ValueConverter<IReadOnlyDictionary<string, int>, string>(
                    alocacoes => JsonSerializer.Serialize(alocacoes, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, int>>(json, (JsonSerializerOptions?)null)
                        ?? new Dictionary<string, int>());
            var assignmentsComparer = new ValueComparer<IReadOnlyDictionary<string, int>>(
                (left, right) => left!.Count == right!.Count
                    && left.All(pair => right.ContainsKey(pair.Key)
                        && right[pair.Key] == pair.Value),
                alocacoes => alocacoes.Aggregate(
                    0,
                    (hash, pair) => HashCode.Combine(
                        hash, pair.Key.GetHashCode(), pair.Value.GetHashCode())),
                alocacoes => new Dictionary<string, int>(alocacoes));
            snapshot.Property(item => item.Alocacoes)
                .HasConversion(assignmentsConverter, assignmentsComparer)
                .HasColumnName("confirmation_assignments")
                .HasColumnType("jsonb");
        });
    }
}

public sealed class AlocacaoEscalaDomingoConfiguration
    : IEntityTypeConfiguration<AlocacaoEscalaDomingo>
{
    public void Configure(EntityTypeBuilder<AlocacaoEscalaDomingo> builder)
    {
        builder.ToTable("sunday_plan_assignments");
        builder.HasKey(assignment => new { assignment.DataEscala, assignment.Instrumento });

        var instrumentConverter = new ValueConverter<Instrumento, string>(
            instrumento => Instrumentos.ParaNome(instrumento),
            nome => Instrumentos.Parse(nome));
        builder.Property(assignment => assignment.Instrumento)
            .HasConversion(instrumentConverter)
            .HasMaxLength(20);

        builder.HasOne<Musico>()
            .WithMany()
            .HasForeignKey(assignment => assignment.MusicoId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(assignment => assignment.MusicoId);
    }
}
