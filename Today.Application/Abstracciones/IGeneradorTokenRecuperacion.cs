namespace Today.Application.Abstracciones;

public interface IGeneradorTokenRecuperacion
{
    string Generar();

    string CalcularHash(string token);
}
