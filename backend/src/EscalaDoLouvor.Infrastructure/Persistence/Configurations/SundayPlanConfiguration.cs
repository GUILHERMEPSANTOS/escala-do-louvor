using System.Text.Json;
using EscalaDoLouvor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EscalaDoLouvor.Infrastructure.Persistence.Configurations;

public sealed class SundayPlanConfiguration : IEntityTypeConfiguration<SundayPlan>
{
    public void Configure(EntityTypeBuilder<SundayPlan> builder)
    {
        builder.ToTable("sunday_plans");

        // A data do domingo é a chave natural do plano.
        builder.HasKey(plan => plan.Date);
        builder.Property(plan => plan.Date).ValueGeneratedNever();

        builder.Property(plan => plan.LeaderWords).HasMaxLength(200).IsRequired();
        builder.Property(plan => plan.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Hymn>()
            .WithMany()
            .HasForeignKey(plan => plan.FirstHymnId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Hymn>()
            .WithMany()
            .HasForeignKey(plan => plan.SecondHymnId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(plan => plan.Assignments)
            .WithOne()
            .HasForeignKey(assignment => assignment.PlanDate)
            .OnDelete(DeleteBehavior.Cascade);

        // Snapshot da confirmação como colunas do próprio plano
        // (todas nulas enquanto o domingo é rascunho).
        builder.OwnsOne(plan => plan.Confirmation, snapshot =>
        {
            snapshot.Property(item => item.ConfirmedAtUtc)
                .HasColumnName("confirmation_confirmed_at_utc");
            snapshot.Property(item => item.LeaderWords)
                .HasColumnName("confirmation_leader_words")
                .HasMaxLength(200);
            snapshot.PrimitiveCollection(item => item.HymnIds)
                .HasColumnName("confirmation_hymn_ids");

            var assignmentsConverter =
                new ValueConverter<IReadOnlyDictionary<string, int>, string>(
                    assignments => JsonSerializer.Serialize(assignments, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, int>>(json, (JsonSerializerOptions?)null)
                        ?? new Dictionary<string, int>());
            var assignmentsComparer = new ValueComparer<IReadOnlyDictionary<string, int>>(
                (left, right) => left!.Count == right!.Count
                    && left.All(pair => right.ContainsKey(pair.Key)
                        && right[pair.Key] == pair.Value),
                assignments => assignments.Aggregate(
                    0,
                    (hash, pair) => HashCode.Combine(
                        hash, pair.Key.GetHashCode(), pair.Value.GetHashCode())),
                assignments => new Dictionary<string, int>(assignments));
            snapshot.Property(item => item.Assignments)
                .HasConversion(assignmentsConverter, assignmentsComparer)
                .HasColumnName("confirmation_assignments")
                .HasColumnType("jsonb");
        });
    }
}

public sealed class SundayPlanAssignmentConfiguration
    : IEntityTypeConfiguration<SundayPlanAssignment>
{
    public void Configure(EntityTypeBuilder<SundayPlanAssignment> builder)
    {
        builder.ToTable("sunday_plan_assignments");
        builder.HasKey(assignment => new { assignment.PlanDate, assignment.Instrument });

        var instrumentConverter = new ValueConverter<Instrument, string>(
            instrument => Instruments.ToName(instrument),
            name => Instruments.Parse(name));
        builder.Property(assignment => assignment.Instrument)
            .HasConversion(instrumentConverter)
            .HasMaxLength(20);

        builder.HasOne<Musician>()
            .WithMany()
            .HasForeignKey(assignment => assignment.MusicianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(assignment => assignment.MusicianId);
    }
}
