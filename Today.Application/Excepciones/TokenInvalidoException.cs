namespace Today.Application.Excepciones;

public class TokenInvalidoException(string mensaje = "El enlace no es válido o ha caducado.")
    : Exception(mensaje);
