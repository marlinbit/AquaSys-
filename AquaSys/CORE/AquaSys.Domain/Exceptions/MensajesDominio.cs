namespace AquaSys.Domain.Exceptions;

/// <summary>
/// Catálogo centralizado de mensajes homogéneos y reutilizables de la capa de Dominio en AquaSys.
/// Garantiza consistencia en toda la aplicación y facilita la emisión de excepciones y respuestas estructuradas.
/// </summary>
public static class MensajesDominio
{
    // RN-01: Capacidad de Estanques
    public static string EstanqueCapacidadExcedida(int cantidad, int maximo = 10000) =>
        $"La cantidad ingresada ({cantidad:N0}) supera la capacidad física máxima instalada de {maximo:N0} tilapias por estanque (RN-01).";

    public static string EstanqueSobredensidadAdvertencia(int cantidad) =>
        $"La cantidad ingresada ({cantidad:N0}) supera la densidad estándar recomendada de 3,000 alevines. Requiere confirmación explícita (RN-01).";

    // RN-02: Verificaciones previas
    public static string EstanqueNoDisponibleParaSiembra(string codigo, string estadoActual) =>
        $"El estanque {codigo} no está disponible para siembra. Su estado actual es '{estadoActual}' (RN-02).";

    public static string VerificacionPreviaFaltante(bool faltaAgua, bool faltaOxigeno)
    {
        if (faltaAgua && faltaOxigeno)
            return "Debe confirmar obligatoriamente la verificación de llenado de agua y el chequeo previo de oxigenación antes de sembrar (RN-02).";
        if (faltaAgua)
            return "Debe confirmar obligatoriamente la verificación previa de llenado de agua en el estanque (RN-02).";
        return "Debe confirmar obligatoriamente el chequeo previo de oxigenación óptima antes de sembrar (RN-02).";
    }

    // RN-03: Costo de alevines
    public static string CostoAlevinFueraDeRango(decimal costo, decimal min = 5.0m, decimal max = 8.0m) =>
        $"El costo unitario por alevín (RD${costo:N2}) debe ubicarse estrictamente en el rango oficial de RD${min:N2} a RD${max:N2} (RN-03).";

    // RN-04: Dosificación y Oxigenación
    public static string OxigenoCritico(decimal nivel, decimal umbral = 4.0m) =>
        $"Nivel crítico de oxígeno detectado: {nivel:N2} mg/L (umbral de seguridad: {umbral:N2} mg/L). Alerta roja activada obligatoriamente (RN-04).";

    public static string DosificacionInvalida(int diasEdad, string razon) =>
        $"La dosificación para el lote con {diasEdad} días de edad no es válida: {razon} (RN-04).";

    public static string PautaSugeridaDetalle(string etapa, decimal racion, string alimento) =>
        $"Pauta sugerida ({etapa}): {racion:N2} lb de alimento {alimento} suministradas cada 2 horas (RN-04).";

    public static string AlertaCambioEtapaDia22 =>
        "¡Notificación de cambio de pauta (Día 22)! El lote inicia la etapa de transición a alimento Crecimiento: 5.00 lb por toma cada 2 horas (RN-04).";

    public static string AlertaCambioEtapaDia60 =>
        "¡Notificación de cambio de pauta (Día 60)! El lote entra en régimen intensivo de Engorde: 20.00 a 25.00 lb por toma cada 2 horas (RN-04).";

    // RN-05: Inventario y Conversión
    public static string StockInsuficiente(string insumo, decimal solicitado, decimal disponible) =>
        $"Existencias insuficientes en almacén para '{insumo}'. Solicitado: {solicitado:N2} lb; Disponible: {disponible:N2} lb. Debe registrar primero la entrada de quintales (RN-05).";

    public static string FactorConversionQuintales =>
        "Factor de conversión oficial: 1 quintal (qq) equivale exactamente a 100 libras (lb) (RN-05).";

    // RN-06: Aplicaciones Sanitarias y Desparasitantes
    public static string SintomaObservadoObligatorio =>
        "Debe indicar obligatoriamente la descripción del síntoma o signo de estrés observado en los peces (RN-06).";

    public static string EstanqueAfectadoObligatorio =>
        "Debe seleccionar obligatoriamente el estanque afectado para registrar la aplicación sanitaria (RN-06).";

    public static string DosisSanitariaInvalida =>
        "La dosis del desparasitante o insumo sanitario debe ser una cantidad positiva mayor a cero (RN-06).";

    public static string InsumoNoSanitario(string nombre) =>
        $"El producto '{nombre}' no pertenece a la categoría de insumos sanitarios o desparasitantes (RN-06).";

    public static string EstanqueSinLoteEnCria(string codigo) =>
        $"No se puede aplicar tratamiento sanitario en el estanque {codigo} porque no tiene un lote activo en cría (RN-06).";

    // RN-07: Muestreo Biométrico y Peso Promedio (HU-07)
    public static string AvisoPesoInsuficiente =>
        "ADVERTENCIA: El lote aún está por debajo del peso comercial mínimo (0.50 lb). Se clasificaría como rechazo si se cosecha hoy (RN-07).";

    public static string AvisoPesoOptimo =>
        "El peso promedio calculado está dentro del rango comercial óptimo (0.50 a 1.25 lb) para cosecha y venta (RN-07).";

    public static string AvisoPesoSuperior =>
        "AVISO: El lote supera el rango comercial óptimo (1.25 lb). Se encuentra en tamaño superior o jumbo (RN-07).";

    public static string MuestraPecesInvalida =>
        "La cantidad de peces pesados en la muestra debe ser un número entero mayor a cero (RN-07).";

    public static string PesoConjuntoInvalido =>
        "El peso conjunto de la muestra debe ser una cantidad en libras mayor a cero (RN-07).";

    public static string MuestraSuperaPoblacion(int muestra, int poblacion) =>
        $"La cantidad de peces en la muestra ({muestra:N0}) no puede superar la población viva estimada del lote ({poblacion:N0}) (RN-07).";

    public static string EstanqueSinLoteParaMuestreo(string codigo) =>
        $"No se puede registrar el muestreo biométrico en el estanque {codigo} porque no tiene un lote activo en cría (HU-07).";

    public static string PecesDevueltosVivosConfirmacion =>
        "Los peces de la muestra fueron devueltos vivos al agua. La población del lote se mantiene intacta (HU-07).";

    // HU-08: Cosecha final y clasificación de biomasa (RN-07)
    public static string EstanqueSinLoteParaCosecha(string codigo) =>
        $"No se puede registrar la cosecha en el estanque {codigo} porque no tiene un lote activo en ciclo de cría (HU-08).";

    public static string LoteYaCerradoParaCosecha(string codigoLote) =>
        $"El lote {codigoLote} ya se encuentra cerrado / cosechado en su totalidad (HU-08).";

    public static string EjemplaresCosechaExcedenPoblacion(int cosechados, int poblacionActual) =>
        $"El total de ejemplares cosechados ({cosechados}) excede la población viva estimada del lote ({poblacionActual} tilapias) (HU-08).";

    public static string EjemplaresAptosORechazoRequeridos =>
        "Debe registrar al menos un ejemplar comercial apto o de rechazo para procesar la cosecha (HU-08).";

    public static string LibrasBiomasaAptaInvalidas =>
        "Las libras de biomasa comercial apta deben ser mayores a cero cuando se cosechan ejemplares aptos (HU-08).";

    public static string LibrasBiomasaRechazoInvalidas =>
        "Las libras de biomasa de rechazo no pueden ser negativas (HU-08).";

    public static string TipoCosechaInvalido =>
        "El tipo de cosecha debe ser 'Parcial' o 'Total' (HU-08).";

    public static string NuevoEstadoEstanqueInvalido =>
        "Al confirmar el cierre de ciclo del lote, el nuevo estado del estanque debe ser 'Mantenimiento' o 'Disponible' (HU-08).";

    public static string CosechaSinLibrasAptasParaVenta =>
        "No se puede habilitar para venta una cosecha sin biomasa comercial apta registrada (HU-08).";

    // HU-11: Venta de tilapia por pesaje y modalidad (RN-08)
    public static string PesoVentaInvalido =>
        "Las libras pesadas para la venta deben ser estrictamente mayores a cero (HU-11, Escenario 3).";

    public static string TarifaVivaFueraDeBanda(decimal precio) =>
        $"La tarifa de RD${precio:N2} está fuera de la banda autorizada para tilapia viva (RD$110.00 a RD$130.00 por libra). Requiere autorización del Propietario (RN-08).";

    public static string TarifaProcesadaFueraDeBanda(decimal precio) =>
        $"La tarifa de RD${precio:N2} no coincide con el precio oficial de tilapia procesada / fresca (RD$170.00 por libra). Requiere autorización del Propietario (RN-08).";

    public static string ModalidadComercialInvalida =>
        "La modalidad comercial debe ser 'Viva' o 'Procesada / Fresca' (HU-11).";

    public static string BiomasaInsuficienteParaVenta(decimal solicitadas, decimal disponibles) =>
        $"No hay suficiente biomasa comercial cosechada para despachar {solicitadas:N2} lb. Biomasa disponible actual: {disponibles:N2} lb (HU-11).";

    public static string EstanqueSinBiomasaCosechada(string estanque) =>
        $"El estanque {estanque} no tiene biomasa comercial cosechada disponible para despacho. Debe registrar primero la cosecha (HU-08).";

    // HU-12: Generación e impresión de comprobante de venta y resumen de cierre diario
    public static string VentaNoEncontrada(int ventaId) =>
        $"No se encontró la venta #{ventaId} en los registros de despacho.";

    public static string VentaPorFolioNoEncontrada(string folio) =>
        $"No se encontró ninguna venta asociada al folio de comprobante '{folio}'.";

    public static string VentaNoConfirmadaParaComprobante(int ventaId) =>
        $"La venta #{ventaId} no se encuentra confirmada o tiene datos incompletos para emitir o reimprimir comprobante (HU-12).";

    public static string AccesoDenegadoVentasYCierre(string rol) =>
        $"Acceso denegado: El rol '{rol}' no tiene permisos para emitir comprobantes ni gestionar el cierre diario. Requiere rol 'Encargado de Ventas / Despacho' o 'Propietario / Administrador' (RNF-03 / RN-10).";

    public static string SinVentasParaCierreDiario(DateTime fecha) =>
        $"No se registraron ventas confirmadas para la fecha {fecha:dd/MM/yyyy}. No es posible generar un cierre diario vacío (HU-12).";

    public static string CierreDiarioYaRegistrado(DateTime fecha, string codigoCierre) =>
        $"Ya existe un cierre diario oficial registrado para la fecha {fecha:dd/MM/yyyy} con el código '{codigoCierre}'. No se permiten cierres duplicados (HU-12).";

    // HU-13: Reporte gerencial de rentabilidad neta y conversión alimenticia FCA (RN-09)
    public static string LoteNoEncontrado(int loteId) =>
        $"El lote #{loteId} no existe en los registros de la piscigranja.";

    public static string LoteSinBiomasaCosechadaParaFCA(string codigoLote) =>
        $"No se puede calcular el Factor de Conversión Alimenticia (FCA) para el lote '{codigoLote}' porque aún no tiene libras de biomasa cosechada registradas (RN-09).";

    public static string AccesoExclusivoPropietarioRentabilidad(string rol) =>
        $"Acceso denegado: El rol '{rol}' no tiene permisos para consultar ni generar reportes de rentabilidad neta. Módulo exclusivo para 'Propietario / Administrador' (HU-13).";

    public static string ReporteRentabilidadNoEncontrado(int loteId) =>
        $"No existe un reporte de rentabilidad consolidado generado todavía para el lote #{loteId}.";

    // HU-10: Monitoreo de existencias en almacén y alertas preventivas de stock mínimo (RN-05)
    public static string UmbralMinimoInvalido =>
        "El umbral mínimo de stock debe ser estrictamente mayor a cero quintales/libras (HU-10, RN-05).";

    public static string AccesoExclusivoPropietarioUmbral(string rol) =>
        $"Acceso denegado: El rol '{rol}' no tiene permisos para modificar umbrales mínimos de almacén. Operación exclusiva de 'Propietario / Administrador' (HU-10).";

    // Entidades no encontradas
    public static string EstanqueNoEncontrado(int id) =>
        $"El estanque #{id} no existe en los registros de la piscigranja.";

    public static string LoteNoActivo(string estanque) =>
        $"El estanque {estanque} no tiene un lote activo en ciclo de cría actualmente.";

    public static string InsumoNoEncontrado(int id) =>
        $"El insumo #{id} no existe en el catálogo de almacén.";
}
