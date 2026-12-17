using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.UseCases;
using EscalaDoLouvor.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EscalaDoLouvor.Application;

/// <summary>Registro dos casos de uso e validadores da camada de aplicação.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddScoped<IValidator<HymnRequestDto>, HymnRequestValidator>();
        services.AddScoped<IValidator<MusicianRequestDto>, MusicianRequestValidator>();
        services.AddScoped<IValidator<GenerateRequestDto>, GenerateRequestValidator>();
        services.AddScoped<IValidator<UpdatePlanRequestDto>, UpdatePlanRequestValidator>();
        services.AddScoped<IValidator<SetUnavailableRequestDto>, SetUnavailableRequestValidator>();
        services.AddScoped<IValidator<SetResponseRequestDto>, SetResponseRequestValidator>();
        services.AddScoped<IValidator<ApplySubstituteRequestDto>, ApplySubstituteRequestValidator>();
        services.AddScoped<IValidator<AssistantRequestDto>, AssistantRequestValidator>();
        services.AddScoped<IValidator<ExportRequestDto>, ExportRequestValidator>();

        services.AddScoped<PlanAssignmentValidator>();
        services.AddScoped<GetStateUseCase>();
        services.AddScoped<GeneratePlansUseCase>();
        services.AddScoped<UpdatePlanUseCase>();
        services.AddScoped<CreateHymnUseCase>();
        services.AddScoped<UpdateHymnUseCase>();
        services.AddScoped<DeleteHymnUseCase>();
        services.AddScoped<CreateMusicianUseCase>();
        services.AddScoped<UpdateMusicianUseCase>();
        services.AddScoped<DeleteMusicianUseCase>();
        services.AddScoped<SetUnavailableUseCase>();
        services.AddScoped<SetResponseUseCase>();
        services.AddScoped<ApplySubstituteUseCase>();
        services.AddScoped<AssistantUseCase>();
        services.AddScoped<ExportExcelUseCase>();

        return services;
    }
}
