namespace Today.Application.Excepciones;

public class NoEncontradoException(string mensaje = "No se encontró el recurso solicitado.")
    : Exception(mensaje);
