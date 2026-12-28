using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Today.Application.Abstracciones;
using Today.Infrastructure.Persistence;

namespace Today.API.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ClaveJwt = "clave-de-pruebas-de-al-menos-32-caracteres-x";

    public FakeEmailSender Correos { get; } = new();

    // SQLite en memoria: es relacional, como SQL Server, y traduce los complex types de Email.
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");

    private readonly IServiceProvider _proveedorInterno = new ServiceCollection()
        .AddEntityFrameworkSqlite()
        .BuildServiceProvider();

    public ApiFactory()
    {
        _conexion.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Clave", ClaveJwt);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<TodayDbContext>>();
            services.RemoveAll<DbContextOptions<TodayDbContext>>();
            services.AddDbContext<TodayDbContext>(opciones => opciones
                .UseSqlite(_conexion)
                .UseInternalServiceProvider(_proveedorInterno));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Correos);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<TodayDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _conexion.Dispose();
        }
    }
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<string> Tokens { get; } = [];

    public Task EnviarRecuperacionContrasenaAsync(string destinatario, string nombre, string token, CancellationToken ct)
    {
        Tokens.Add(token);
        return Task.CompletedTask;
    }
}
