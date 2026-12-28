using Today.Domain.Usuarios;

namespace Today.Application.Abstracciones;

public interface IGeneradorTokenAcceso
{
    TokenAcceso Generar(Usuario usuario);
}

public sealed record TokenAcceso(string Valor, DateTimeOffset ExpiraEn);
