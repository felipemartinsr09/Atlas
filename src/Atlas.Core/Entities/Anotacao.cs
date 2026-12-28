namespace Atlas.Core.Entities;

public class Anotacao
{
    public string Id { get; set; } = string.Empty;
    public string? AmbienteId { get; set; }
    public string? LocalizacaoId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Conteudo { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}
