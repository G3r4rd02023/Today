namespace Today.Infrastructure.Correo;

public sealed class SmtpOpciones
{
    public const string Seccion = "Smtp";

    public string Host { get; set; } = string.Empty;

    public int Puerto { get; set; } = 587;

    public string Usuario { get; set; } = string.Empty;

    public string Contrasena { get; set; } = string.Empty;

    public string RemitenteEmail { get; set; } = string.Empty;

    public string RemitenteNombre { get; set; } = "Today";
}

public sealed class RecuperacionOpciones
{
    public const string Seccion = "Recuperacion";

    public string UrlRestablecer { get; set; } = string.Empty;
}
