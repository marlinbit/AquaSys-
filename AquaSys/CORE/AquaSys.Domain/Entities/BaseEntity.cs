using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AquaSys.Domain.Entities;
/// Clase base abstracta para todas las entidades del dominio AquaSys.
/// Incluye soporte nativo para operación local sin conexión (Offline) y sincronización

public  class BaseEntity
    {
    [Key]
    public int Id { get; set; }

    /// <summary>Identificador único universal para evitar duplicar transacciones al sincronizar .</summary>
    public Guid RegistroGuid { get; set; } = Guid.NewGuid();

    public DateTime FechaCreacion { get; set; } = DateTime.Now;
    public DateTime? FechaUltimaModificacion { get; set; }

    /// <summary>Indica si el registro local ya fue enviado al respaldo externo en línea o USB .</summary>
    public bool Sincronizado { get; set; } = false;
    public DateTime? FechaSincronizacion { get; set; }
}

