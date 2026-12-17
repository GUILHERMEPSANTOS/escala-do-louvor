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

        services.AddScoped<IValidator<HinoRequestDto>, HinoRequestValidator>();
        services.AddScoped<IValidator<MusicoRequestDto>, MusicoRequestValidator>();
        services.AddScoped<IValidator<GerarEscalasRequestDto>, GerarEscalasRequestValidator>();
        services.AddScoped<IValidator<AtualizarEscalaRequestDto>, AtualizarEscalaRequestValidator>();
        services.AddScoped<IValidator<DefinirIndisponibilidadeRequestDto>, DefinirIndisponibilidadeRequestValidator>();
        services.AddScoped<IValidator<RegistrarRespostaRequestDto>, RegistrarRespostaRequestValidator>();
        services.AddScoped<IValidator<AplicarSubstitutoRequestDto>, AplicarSubstitutoRequestValidator>();
        services.AddScoped<IValidator<AssistenteRequestDto>, AssistenteRequestValidator>();
        services.AddScoped<IValidator<ExportarRequestDto>, ExportarRequestValidator>();

        services.AddScoped<AlocacaoEscalaValidator>();
        services.AddScoped<ObterEstadoUseCase>();
        services.AddScoped<GerarEscalasUseCase>();
        services.AddScoped<AtualizarEscalaUseCase>();
        services.AddScoped<CriarHinoUseCase>();
        services.AddScoped<AtualizarHinoUseCase>();
        services.AddScoped<RemoverHinoUseCase>();
        services.AddScoped<CriarMusicoUseCase>();
        services.AddScoped<AtualizarMusicoUseCase>();
        services.AddScoped<RemoverMusicoUseCase>();
        services.AddScoped<DefinirIndisponibilidadeUseCase>();
        services.AddScoped<RegistrarRespostaUseCase>();
        services.AddScoped<AplicarSubstitutoUseCase>();
        services.AddScoped<AssistenteUseCase>();
        services.AddScoped<ExportarExcelUseCase>();

        return services;
    }
}
