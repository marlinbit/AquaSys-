namespace AquaSys.Domain.Enums;

/// <summary>
/// Estados operativos de los 5 estanques circulares de geomembrana de Granja Santana (HU-01).
/// </summary>
public enum EstadoEstanque
{
    Disponible = 1,
    EnCria = 2,
    Mantenimiento = 3
}

/// <summary>
/// Estados del ciclo biológico de un lote de alevines de tilapia roja (HU-02, HU-08).
/// </summary>
public enum EstadoLote
{
    EnCria = 1,
    EnCosechaParcial = 2,
    CosechadoCerrado = 3
}

/// <summary>
/// Modalidades comerciales autorizadas para el despacho de tilapia (HU-11 / RN-08).
/// </summary>
public enum ModalidadComercialVenta
{
    Viva = 1,
    ProcesadaFresca = 2
}

/// <summary>
/// Tipos de cosecha aplicables a un estanque activo (HU-08 / RN-07).
/// </summary>
public enum TipoCosecha
{
    Parcial = 1,
    Total = 2
}

/// <summary>
/// Clasificación de anomalías visuales registradas en aplicaciones sanitarias (HU-06 / RN-06).
/// </summary>
public enum TipoAnomaliaSanitaria
{
    SignosDeEstres = 1,
    AnomaliaViral = 2,
    AnomaliaBacteriana = 3,
    ParasitariaHongos = 4
}
