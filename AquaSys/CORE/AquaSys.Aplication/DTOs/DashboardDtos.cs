namespace AquaSys.Aplication.DTOs;

public class DashboardResumenDto
{
    public int EstanquesTotales { get; set; } = 5;
    public int EstanquesDisponibles { get; set; } = 5;
    public int EstanquesEnCria { get; set; } = 0;
    public int EstanquesEnMantenimiento { get; set; } = 0;

    public decimal AlimentoTotalQuintales { get; set; } = 9.50m;
    public decimal AlimentoTotalLibras { get; set; } = 950m;
    public bool AlertaAlimentoCritico { get; set; } = true;

    public string EstadoOxigenacion { get; set; } = "Óptimo";
    public string DetalleOxigenacion { get; set; } = "Flujo continuo";
    public bool AlertaOxigenacion { get; set; } = false;

    public decimal InsumoSanitarioLibras { get; set; } = 25.00m;
}

