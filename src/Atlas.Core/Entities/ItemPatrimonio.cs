namespace Atlas.Core.Entities;

public class EmprestimoInfo
{
    public bool Ativo { get; set; }
    public string? ParaQuem { get; set; }
    public string? Contato { get; set; }
    public DateTime? DataSaida { get; set; }
    public DateTime? PrevisaoDevolucao { get; set; }
}

public class EspecificacoesItem
{
    public string? DataLancamento { get; set; }
    public string? Descricao { get; set; }
    public string? Movimentacoes { get; set; }
    public decimal? ValorEstimado { get; set; }
    public DateTime? DataCompra { get; set; }
    public DateTime? FimGarantia { get; set; }
    public int? ManutencaoMeses { get; set; }
    public string? AnexoUrl { get; set; }
}

public class ItemPatrimonio
{
    public string Id { get; set; } = string.Empty;
    public string? LocalizacaoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string CodigoTombamento { get; set; } = string.Empty;
    public string Categoria { get; set; } = "Geral";
    public string Status { get; set; } = "Disponivel"; // Disponivel | Emprestado | Manutencao | Baixado
    public bool Excluido { get; set; } = false;
    public DateTime? DataExclusao { get; set; }
    public EspecificacoesItem Especificacoes { get; set; } = new();
    public EmprestimoInfo Emprestimo { get; set; } = new();
    public List<string> Historico { get; set; } = new();
}