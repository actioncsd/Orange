using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ActionOrange.Application.Abstractions;
using ActionOrange.Application.Ports.Outbound;
using ActionOrange.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ActionOrange.Infrastructure.Adapters.Security;

public class JwtTokenGenerator(IConfiguration configuration) : ITokenGenerator
{
    public const string ClaimOrganizacaoId = "organizacaoId";
    public const string ClaimParceiroId = "parceiroId";

    public TokenGerado Generate(Usuario usuario, Parceiro? membroAtivo)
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
        };

        // O perfil da organização ativa vem primeiro: é o que o HttpTenantContext lê como perfil do usuário.
        if (membroAtivo is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, membroAtivo.Perfil.ToString()));
            claims.Add(new Claim(ClaimOrganizacaoId, membroAtivo.OrganizacaoId.ToString()));
            claims.Add(new Claim(ClaimParceiroId, membroAtivo.Id.ToString()));
        }

        if (usuario.EhAdminPlataforma)
            claims.Add(new Claim(ClaimTypes.Role, Papeis.AdminPlataforma));

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(issuer, audience, claims, expires: expiraEm, signingCredentials: credentials);

        return new TokenGerado(new JwtSecurityTokenHandler().WriteToken(token), expiraEm);
    }
}
