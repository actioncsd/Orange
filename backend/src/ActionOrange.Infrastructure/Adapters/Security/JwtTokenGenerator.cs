using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ActionOrange.Infrastructure.Adapters.Security;

public class JwtTokenGenerator(IConfiguration configuration) : ITokenGenerator
{
    public const string ClaimOrganizacaoId = "organizacaoId";
    public const string ClaimParceiroId = "parceiroId";

    public TokenGerado Generate(Usuario usuario)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Configuração 'Jwt:Key' não definida.");
        var issuer = configuration["Jwt:Issuer"];
        var audience = configuration["Jwt:Audience"];
        var expiryMinutes = int.TryParse(configuration["Jwt:ExpiryMinutes"], out var minutos) ? minutos : 480;

        var expiraEm = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email.Value),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Role, usuario.Perfil.ToString()),
            new(ClaimOrganizacaoId, usuario.OrganizacaoId.ToString()),
        };

        if (usuario.ParceiroId is not null)
            claims.Add(new Claim(ClaimParceiroId, usuario.ParceiroId.Value.ToString()));

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(issuer, audience, claims, expires: expiraEm, signingCredentials: credentials);

        return new TokenGerado(new JwtSecurityTokenHandler().WriteToken(token), expiraEm);
    }
}
