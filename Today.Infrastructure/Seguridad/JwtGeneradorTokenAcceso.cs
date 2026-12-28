using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Today.Application.Abstracciones;
using Today.Domain.Usuarios;

namespace Today.Infrastructure.Seguridad;

public sealed class JwtGeneradorTokenAcceso(IOptions<JwtOpciones> opciones, IReloj reloj) : IGeneradorTokenAcceso
{
    public TokenAcceso Generar(Usuario usuario)
    {
        var jwt = opciones.Value;
        var ahora = reloj.Ahora;
        var expira = ahora.AddDays(jwt.DuracionDias);

        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Clave)),
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.Email.Valor),
            new Claim(JwtRegisteredClaimNames.Name, usuario.Nombre),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Emisor,
            audience: jwt.Audiencia,
            claims: claims,
            notBefore: ahora.UtcDateTime,
            expires: expira.UtcDateTime,
            signingCredentials: credenciales);

        return new TokenAcceso(new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
