using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Representa el ciclo productivo de un lote de alevines de tilapia roja (de 6 a 7 meses)(HU-02, RN-01, RN-02, RN-03).
public class Lote : BaseEntity
{
    [Required, MaxLength(30)]
    public string CodigoLote { get; set; } = string.Empty;

    [Required]
    public int EstanqueId { get; set; }
    public virtual Estanque Estanque { get; set; } = null!;

    [Required, MaxLength(80)]
    public string Especie { get; set; } = "Tilapia Roja";

    /// Fecha de inicio de la siembra para calcular días transcurridos del ciclo</summary>
    [Required]
    public DateTime FechaSiembra { get; set; }

    public DateTime? FechaEstimadaCosecha { get; set; }
    public DateTime? FechaCierreCiclo { get; set; }

    /// <summary>Cantidad de alevines sembrados (estándar 3,000; alerta > 3,000; bloqueo > 10,000) .</summary>
    [Required]
    public int CantidadAlevinesSembrados { get; set; }

    /// <summary>Población viva actual descontando cosechas parciales o totales .</summary>
    public int PoblacionActualEstimada { get; set; }

    /// <summary>Indica si el usuario confirmó la alerta de sobrepoblación al sembrar entre 3,001 y 10,000 crías .</summary>
    public bool ConfirmacionAlertaDensidad { get; set; } = false;

    /// <summary>Costo unitario de compra por alevín entre RD$5.00 y RD$8.00 (RN-03, HU-02, RNF-05).</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoUnitarioAlevin { get; set; }

    /// <summary>Costo total inicial imputado al lote (RD$15,000 a RD$24,000 para 3,000 crías) .</summary>
    [Required, Column(TypeName = "decimal(12,2)")]
    public decimal CostoTotalInicialAlevines { get; set; }

    /// <summary>Verificación previa obligatoria de llenado de agua antes de sembrar  .</summary>
    [Required]
    public bool VerificacionLlenadoAgua { get; set; }

    /// <summary>Verificación previa obligatoria de nivel de oxigenación antes de sembrar .</summary>
    [Required]
    public bool VerificacionOxigenacionPrevia { get; set; }

    /// <summary>Estado del lote: "En cría", "En cosecha parcial", "Cosechado / Cerrado" .</summary>
    [Required, MaxLength(40)]
    public string EstadoLote { get; set; } = "En cría";

    // Acumulados operativos en tiempo real para reportes rápidos 
    [Column(TypeName = "decimal(12,2)")]
    public decimal ConsumoAcumuladoAlimentoLibras { get; set; } = 0.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoAcumuladoAlimento { get; set; } = 0.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal CostoAcumuladoSanitario { get; set; } = 0.00m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal BiomasaComercialDisponibleLibras { get; set; } = 0.00m;

    [Required]
    public int UsuarioSiembraId { get; set; }
    public virtual Usuario UsuarioSiembra { get; set; } = null!;

    // Propiedades de navegación
    public virtual ICollection<RegistroAlimentacion> RegistrosAlimentacion { get; set; } = new List<RegistroAlimentacion>();
    public virtual ICollection<AplicacionSanitaria> AplicacionesSanitarias { get; set; } = new List<AplicacionSanitaria>();
    public virtual ICollection<MuestreoBiometrico> MuestreosBiometricos { get; set; } = new List<MuestreoBiometrico>();
    public virtual ICollection<Cosecha> Cosechas { get; set; } = new List<Cosecha>();
    public virtual ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    public virtual ReporteRentabilidadCiclo? ReporteRentabilidad { get; set; }

    // Métodos de dominio (HU-03 / RN-04)
    public void AcumularConsumoAlimento(decimal librasServidas, decimal costoImputado)
    {
        if (librasServidas <= 0)
        {
            throw new InvalidOperationException("La cantidad de libras servidas debe ser mayor a cero.");
        }

        ConsumoAcumuladoAlimentoLibras = Math.Round(ConsumoAcumuladoAlimentoLibras + librasServidas, 2);
        CostoAcumuladoAlimento = Math.Round(CostoAcumuladoAlimento + (costoImputado > 0 ? costoImputado : 0.00m), 2);
        FechaUltimaModificacion = DateTime.Now;
        Sincronizado = false;
    }

    public int CalcularDiasEdad(DateTime fecha)
    {
        int dias = (int)(fecha.Date - FechaSiembra.Date).TotalDays;
        return dias < 0 ? 1 : dias + 1; // Día 1 es el día inicial de siembra
    }
}

