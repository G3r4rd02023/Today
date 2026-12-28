namespace Today.Application.Excepciones;

public class CredencialesInvalidasException(string mensaje = "Correo o contraseña incorrectos.")
    : Exception(mensaje);
