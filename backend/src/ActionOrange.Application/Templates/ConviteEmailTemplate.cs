using System.Net;

namespace ActionOrange.Application.Templates;

public static class ConviteEmailTemplate
{
    public static string MontarAssunto(string organizacaoNome, string? projetoNome) => projetoNome is null
        ? $"Convite para participar de {organizacaoNome} — Action Orange"
        : $"Convite para colaborar no projeto {projetoNome} ({organizacaoNome}) — Action Orange";

    public static string MontarCorpoHtml(
        string organizacaoNome, string? projetoNome, string? codigoProjeto, string perfil, string link, int validadeHoras)
    {
        // Nomes de organização e projeto são digitados por usuários: sempre codificados antes de entrar no HTML.
        var organizacao = WebUtility.HtmlEncode(organizacaoNome);
        var linkSeguro = WebUtility.HtmlEncode(link);
        var destino = projetoNome is null
            ? $"para participar da organização <strong>{organizacao}</strong>"
            : $"para colaborar no projeto <strong>{WebUtility.HtmlEncode(projetoNome)}</strong> <span style=\"color:#8a8fa3;\">({WebUtility.HtmlEncode(codigoProjeto ?? string.Empty)})</span> da organização <strong>{organizacao}</strong>";

        return $"""
            <!doctype html>
            <html lang="pt-BR">
              <body style="margin:0;padding:0;background-color:#f4f6fa;font-family:'Segoe UI',system-ui,-apple-system,Roboto,sans-serif;">
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#f4f6fa;padding:32px 16px;">
                  <tr>
                    <td align="center">
                      <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:480px;background-color:#ffffff;border-radius:10px;overflow:hidden;box-shadow:0 1px 3px rgba(28,32,51,0.08);">
                        <tr>
                          <td style="background-color:#1c2033;padding:20px 28px;">
                            <table role="presentation" cellpadding="0" cellspacing="0">
                              <tr>
                                <td style="background-color:#4262ff;border-radius:6px;width:36px;height:36px;text-align:center;vertical-align:middle;">
                                  <span style="color:#ffffff;font-weight:700;font-size:14px;line-height:36px;">AO</span>
                                </td>
                                <td style="padding-left:10px;">
                                  <span style="color:#ffffff;font-weight:600;font-size:16px;">Action Orange</span>
                                </td>
                              </tr>
                            </table>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:32px 28px 8px 28px;">
                            <p style="margin:0 0 4px 0;color:#8a8fa3;font-size:12px;font-weight:600;letter-spacing:.04em;text-transform:uppercase;">Convite</p>
                            <h1 style="margin:0 0 16px 0;color:#1c1f2b;font-size:20px;font-weight:700;">Você foi convidado</h1>
                            <p style="margin:0 0 20px 0;color:#1c1f2b;font-size:14px;line-height:1.6;">
                              Você foi convidado {destino} na Action Orange, com o perfil <strong>{WebUtility.HtmlEncode(perfil)}</strong>.
                              Se você já tem conta, basta confirmar sua senha; se não, crie seu acesso pelo botão abaixo.
                            </p>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:0 28px 28px 28px;" align="center">
                            <table role="presentation" cellpadding="0" cellspacing="0">
                              <tr>
                                <td style="background-color:#4262ff;border-radius:8px;">
                                  <a href="{linkSeguro}" style="display:inline-block;padding:12px 28px;color:#ffffff;font-size:14px;font-weight:600;text-decoration:none;">Aceitar convite</a>
                                </td>
                              </tr>
                            </table>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:0 28px 28px 28px;">
                            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#fff8e6;border-radius:8px;">
                              <tr>
                                <td style="padding:12px 16px;">
                                  <span style="display:inline-block;background-color:#ffc107;color:#3d2f00;font-size:11px;font-weight:700;padding:2px 8px;border-radius:999px;text-transform:uppercase;letter-spacing:.03em;">Atenção</span>
                                  <p style="margin:8px 0 0 0;color:#5c5335;font-size:13px;line-height:1.5;">
                                    Este link expira em {validadeHoras} horas. Após esse prazo, peça a quem convidou para reenviar o convite.
                                  </p>
                                </td>
                              </tr>
                            </table>
                          </td>
                        </tr>
                        <tr>
                          <td style="padding:0 28px 28px 28px;border-top:1px solid #eef0f5;">
                            <p style="margin:20px 0 0 0;color:#8a8fa3;font-size:12px;line-height:1.6;">
                              Se o botão não funcionar, copie e cole o link abaixo no seu navegador:<br/>
                              <a href="{linkSeguro}" style="color:#4262ff;word-break:break-all;">{linkSeguro}</a>
                            </p>
                          </td>
                        </tr>
                      </table>
                      <p style="margin:20px 0 0 0;color:#a3a7ba;font-size:11px;">
                        Este é um e-mail automático da Action Orange. Se você não esperava este convite, pode ignorá-lo com segurança.
                      </p>
                    </td>
                  </tr>
                </table>
              </body>
            </html>
            """;
    }
}
