namespace ActionOrange.Domain.Enums;

public enum TipoContratoParceiro
{
    CltPj8Horas = 1,
    Estagiario6Horas = 2,
    Estagiario4Horas = 3,
    ConsultorPontual = 4,
}

public static class TipoContratoParceiroExtensions
{
    public static int? CargaHorariaDiaria(this TipoContratoParceiro tipo) => tipo switch
    {
        TipoContratoParceiro.CltPj8Horas => 8,
        TipoContratoParceiro.Estagiario6Horas => 6,
        TipoContratoParceiro.Estagiario4Horas => 4,
        TipoContratoParceiro.ConsultorPontual => null,
        _ => null,
    };
}
