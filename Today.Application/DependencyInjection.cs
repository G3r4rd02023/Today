using Microsoft.Extensions.DependencyInjection;
using Today.Application.Auth.IniciarSesion;
using Today.Application.Auth.RegistrarUsuario;
using Today.Application.Auth.RestablecerContrasena;
using Today.Application.Auth.SolicitarRecuperacion;

namespace Today.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RegistrarUsuarioCasoDeUso>();
        services.AddScoped<IniciarSesionCasoDeUso>();
        services.AddScoped<SolicitarRecuperacionCasoDeUso>();
        services.AddScoped<RestablecerContrasenaCasoDeUso>();

        return services;
    }
}
