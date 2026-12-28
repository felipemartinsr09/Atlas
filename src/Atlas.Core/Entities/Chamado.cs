namespace Atlas.Core.Entities;

public class Chamado
{
    public string Id { get; set; } = string.Empty;
    public string Solicitante { get; set; } = string.Empty;
    public string Assunto { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;
    public string Status { get; set; } = "Aberto";
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
}
