using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Today.Application.Abstracciones;
using Today.Infrastructure.Correo;
using Today.Infrastructure.Mensajes;
using Today.Infrastructure.Importacion;
using Today.Infrastructure.Persistence;
using Today.Infrastructure.Persistence.Repositorios;
using Today.Infrastructure.Seguridad;

namespace Today.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var cadenaConexion = configuration.GetConnectionString("TodayDb")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'TodayDb'.");

        services.AddDbContext<TodayDbContext>(opciones => opciones.UseSqlServer(cadenaConexion));

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<ITokenRecuperacionRepository, TokenRecuperacionRepository>();
        services.AddScoped<ITiendaRepository, TiendaRepository>();
        services.AddScoped<IPedidoRepository, PedidoRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IHasher, BcryptHasher>();
        services.AddSingleton<IGeneradorTokenRecuperacion, GeneradorTokenRecuperacion>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IMensajeCobroBuilder, MensajeCobroBuilder>();
        services.AddScoped<ILectorPedidosArchivo, LectorPedidosArchivo>();

        services.AddOptions<SmtpOpciones>()
            .Bind(configuration.GetSection(SmtpOpciones.Seccion));
        services.AddOptions<RecuperacionOpciones>()
            .Bind(configuration.GetSection(RecuperacionOpciones.Seccion));

        services.AddSingleton<IReloj, SistemaReloj>();
        services.AddSingleton<IGeneradorTokenAcceso, JwtGeneradorTokenAcceso>();

        services.AddOptions<JwtOpciones>()
            .Bind(configuration.GetSection(JwtOpciones.Seccion))
            .Validate(o => o.Clave.Length >= 32, "Jwt:Clave debe tener al menos 32 caracteres.")
            .ValidateOnStart();

        return services;
    }
}
