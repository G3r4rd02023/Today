using Microsoft.Extensions.DependencyInjection;
using Today.Application.Cobros.ObtenerCobrosPendientes;
using Today.Application.Cobros.ObtenerResumenCobros;
using Today.Application.Importacion.DescargarPlantillaImportacion;
using Today.Application.Importacion.ConfirmarImportacion;
using Today.Application.Auth.IniciarSesion;
using Today.Application.Auth.RegistrarUsuario;
using Today.Application.Auth.RestablecerContrasena;
using Today.Application.Auth.SolicitarRecuperacion;
using Today.Application.Pedidos.ActualizarPedido;
using Today.Application.Pedidos.CambiarEstadoPedido;
using Today.Application.Pedidos.CrearPedido;
using Today.Application.Pedidos.EliminarPedido;
using Today.Application.Pedidos.ListarPedidos;
using Today.Application.Pedidos.ObtenerPedido;
using Today.Application.Panel.ObtenerResumenHoy;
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
        services.AddScoped<CrearPedidoCasoDeUso>();
        services.AddScoped<ObtenerPedidoCasoDeUso>();
        services.AddScoped<ListarPedidosCasoDeUso>();
        services.AddScoped<ActualizarPedidoCasoDeUso>();
        services.AddScoped<CambiarEstadoPedidoCasoDeUso>();
        services.AddScoped<EliminarPedidoCasoDeUso>();
        services.AddScoped<ObtenerResumenHoyCasoDeUso>();
        services.AddScoped<ObtenerCobrosPendientesCasoDeUso>();
        services.AddScoped<ObtenerResumenCobrosCasoDeUso>();
        services.AddSingleton<DescargarPlantillaImportacionCasoDeUso>();
        services.AddScoped<ConfirmarImportacionCasoDeUso>();

        return services;
    }
}
