using Microsoft.Extensions.DependencyInjection;
using Today.Application.Auth.IniciarSesion;
using Today.Application.Auth.RegistrarUsuario;
using Today.Application.Auth.RestablecerContrasena;
using Today.Application.Auth.SolicitarRecuperacion;
using Today.Application.Tiendas.ActualizarTienda;
using Today.Application.Tiendas.CrearTienda;
using Today.Application.Tiendas.ObtenerTienda;

namespace Today.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RegistrarUsuarioCasoDeUso>();
        services.AddScoped<IniciarSesionCasoDeUso>();
        services.AddScoped<SolicitarRecuperacionCasoDeUso>();
        services.AddScoped<RestablecerContrasenaCasoDeUso>();
        services.AddScoped<CrearTiendaCasoDeUso>();
        services.AddScoped<ObtenerTiendaCasoDeUso>();
        services.AddScoped<ActualizarTiendaCasoDeUso>();

        return services;
    }
}
