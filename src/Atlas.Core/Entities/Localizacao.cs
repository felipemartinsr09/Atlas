namespace Atlas.Core.Entities;

public class Localizacao
{
    public string Id { get; set; } = string.Empty;
    public string? AmbienteId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Bloco { get; set; } = string.Empty;
    public string Responsavel { get; set; } = string.Empty;
    public string? FotoUrl { get; set; }
    public string? PlantaUrl { get; set; }
    public double PosX { get; set; } = 10;
    public double PosY { get; set; } = 10;
    public double Largura { get; set; } = 22;
    public double Altura { get; set; } = 22;
}
