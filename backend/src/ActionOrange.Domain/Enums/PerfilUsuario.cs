namespace ActionOrange.Domain.Enums;

public enum PerfilUsuario
{
    /// <summary>Cross-tenant: enxerga e opera sobre todas as organizações. Não é criável via API pública.</summary>
    AdminGeral = 0,
    Administrador = 1,
    Gestor = 2,
    Colaborador = 3,
}
