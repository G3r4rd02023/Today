namespace Today.Infrastructure.Seguridad;

public sealed class JwtOpciones
{
    public const string Seccion = "Jwt";

    public string Emisor { get; set; } = "today-api";

    public string Audiencia { get; set; } = "today-web";

    public string Clave { get; set; } = string.Empty;

    public int DuracionDias { get; set; } = 7;
}
