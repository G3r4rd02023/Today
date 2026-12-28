namespace Today.Application.Abstracciones;

public interface IHasher
{
    string Hashear(string texto);

    bool Verificar(string texto, string hash);
}
