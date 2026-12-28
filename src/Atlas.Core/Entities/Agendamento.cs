namespace Atlas.Core.Entities;

public class Agendamento
{
    public string Id { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Solicitante { get; set; } = string.Empty;
    public string? LocalizacaoId { get; set; }
    public List<string> ItensIds { get; set; } = new();
    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }
    public string Status { get; set; } = "Confirmado";
}
