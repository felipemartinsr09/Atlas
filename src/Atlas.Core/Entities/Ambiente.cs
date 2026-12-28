namespace Atlas.Core.Entities;

public class Ambiente
{
    public string Id { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = "Geral";
    public string? PlantaUrl { get; set; }
}
