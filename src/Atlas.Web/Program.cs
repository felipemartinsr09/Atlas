using Atlas.Core.Entities;
using LiteDB;
using Photino.NET;
using System.Net;
using System.Net.Sockets;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Escuta na porta 5122 em todas as interfaces (localhost + LAN / Wi-Fi)
const int porta = 5122;
builder.WebHost.UseUrls($"http://0.0.0.0:{porta}");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Banco local em %LocalAppData%\Atlas\atlas.db (seguro para instalação em Program Files)
var appDataDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "Atlas");
Directory.CreateDirectory(appDataDir);
var dbPath = Path.Combine(appDataDir, "atlas.db");

builder.Services.AddSingleton(_ => new LiteDatabase($"Filename={dbPath};Connection=shared"));

var app = builder.Build();

// Tratamento global de erros sem expor stack trace interno
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { erro = "Não foi possível concluir a operação." });
    });
});

// Cabeçalhos básicos de segurança HTTP
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(c => c.SerializeAsV2 = true);
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

// 1. Health check (sem expor caminho local do usuário)
app.MapGet("/health", () => Results.Ok(new
{
    status = "online",
    mongodb = "litedb-local",
    redis = "desativado (modo local)"
}));

// 2. Informações de rede para Acesso Remoto (LAN / Wi-Fi / Mobile)
app.MapGet("/api/info-rede", () =>
{
    var ipLocal = ObterIpLocal();
    return Results.Ok(new
    {
        ip = ipLocal,
        porta,
        urlLocal = $"http://localhost:{porta}",
        urlRede = ipLocal is not null ? $"http://{ipLocal}:{porta}" : null
    });
});

// ==================== AMBIENTES ====================
app.MapGet("/api/ambientes", (LiteDatabase db) =>
    Results.Ok(new { fonte = "litedb", dados = db.GetCollection<Ambiente>("ambientes").FindAll().ToList() }));

app.MapPost("/api/ambientes", (Ambiente amb, LiteDatabase db) =>
{
    amb.Id = string.IsNullOrWhiteSpace(amb.Id) ? Guid.NewGuid().ToString() : amb.Id;
    db.GetCollection<Ambiente>("ambientes").Insert(amb);
    return Results.Created($"/api/ambientes/{amb.Id}", amb);
});

app.MapPut("/api/ambientes/{id}", (string id, Ambiente amb, LiteDatabase db) =>
{
    amb.Id = id;
    var ok = db.GetCollection<Ambiente>("ambientes").Update(amb);
    return ok ? Results.Ok(amb) : Results.NotFound();
});

app.MapDelete("/api/ambientes/{id}", (string id, LiteDatabase db) =>
{
    var ok = db.GetCollection<Ambiente>("ambientes").Delete(id);
    return ok ? Results.NoContent() : Results.NotFound();
});

// ==================== LOCALIZAÇÕES ====================
app.MapGet("/api/localizacoes", (LiteDatabase db) =>
    Results.Ok(new { fonte = "litedb", dados = db.GetCollection<Localizacao>("localizacoes").FindAll().ToList() }));

app.MapPost("/api/localizacoes", (Localizacao loc, LiteDatabase db) =>
{
    loc.Id = string.IsNullOrWhiteSpace(loc.Id) ? Guid.NewGuid().ToString() : loc.Id;
    db.GetCollection<Localizacao>("localizacoes").Insert(loc);
    return Results.Created($"/api/localizacoes/{loc.Id}", loc);
});

app.MapPut("/api/localizacoes/{id}", (string id, Localizacao loc, LiteDatabase db) =>
{
    loc.Id = id;
    var ok = db.GetCollection<Localizacao>("localizacoes").Update(loc);
    return ok ? Results.Ok(loc) : Results.NotFound();
});

app.MapDelete("/api/localizacoes/{id}", (string id, LiteDatabase db) =>
{
    var ok = db.GetCollection<Localizacao>("localizacoes").Delete(id);
    return ok ? Results.NoContent() : Results.NotFound();
});

// ==================== PATRIMÔNIO ====================
app.MapGet("/api/patrimonio", (LiteDatabase db) =>
{
    var itens = db.GetCollection<ItemPatrimonio>("itens_patrimonio").Find(x => !x.Excluido).ToList();
    return Results.Ok(new { fonte = "litedb", dados = itens });
});

app.MapGet("/api/patrimonio/lixeira", (LiteDatabase db) =>
    Results.Ok(db.GetCollection<ItemPatrimonio>("itens_patrimonio").Find(x => x.Excluido).ToList()));

app.MapGet("/api/patrimonio/exportar-csv", (LiteDatabase db) =>
{
    var itens = db.GetCollection<ItemPatrimonio>("itens_patrimonio").Find(x => !x.Excluido).ToList();
    var sb = new StringBuilder();
    sb.AppendLine("Tombamento;Nome;Categoria;Status;ValorEstimado;LocalizacaoId");
    foreach (var i in itens)
        sb.AppendLine($"{EscCsv(i.CodigoTombamento)};{EscCsv(i.Nome)};{EscCsv(i.Categoria)};{EscCsv(i.Status)};{EscCsv(i.Especificacoes?.ValorEstimado?.ToString("F2") ?? "")};{EscCsv(i.LocalizacaoId)}");

    var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    return Results.File(bytes, "text/csv; charset=utf-8", "atlas_patrimonio.csv");
});

app.MapGet("/api/patrimonio/{id}", (string id, LiteDatabase db) =>
{
    var item = db.GetCollection<ItemPatrimonio>("itens_patrimonio").FindById(id);
    return item is not null ? Results.Ok(item) : Results.NotFound();
});

app.MapPost("/api/patrimonio", (ItemPatrimonio item, LiteDatabase db) =>
{
    item.Id = string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString() : item.Id;
    item.Excluido = false;
    item.Historico ??= new List<string>();
    item.Historico.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} — Item cadastrado");
    db.GetCollection<ItemPatrimonio>("itens_patrimonio").Insert(item);
    return Results.Created($"/api/patrimonio/{item.Id}", item);
});

app.MapPut("/api/patrimonio/{id}", (string id, ItemPatrimonio item, LiteDatabase db) =>
{
    item.Id = id;
    var ok = db.GetCollection<ItemPatrimonio>("itens_patrimonio").Update(item);
    return ok ? Results.Ok(item) : Results.NotFound();
});

app.MapDelete("/api/patrimonio/{id}", (string id, LiteDatabase db) =>
{
    var col = db.GetCollection<ItemPatrimonio>("itens_patrimonio");
    var item = col.FindById(id);
    if (item is null) return Results.NotFound();
    item.Excluido = true;
    item.DataExclusao = DateTime.UtcNow;
    item.Historico.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} — Movido para a lixeira");
    col.Update(item);
    return Results.NoContent();
});

app.MapPost("/api/patrimonio/{id}/restaurar", (string id, LiteDatabase db) =>
{
    var col = db.GetCollection<ItemPatrimonio>("itens_patrimonio");
    var item = col.FindById(id);
    if (item is null) return Results.NotFound();
    item.Excluido = false;
    item.DataExclusao = null;
    item.Historico.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} — Restaurado da lixeira");
    col.Update(item);
    return Results.Ok(item);
});

app.MapPost("/api/patrimonio/{id}/emprestar", (string id, EmprestimoInfo emp, LiteDatabase db) =>
{
    var col = db.GetCollection<ItemPatrimonio>("itens_patrimonio");
    var item = col.FindById(id);
    if (item is null) return Results.NotFound();
    item.Status = "Emprestado";
    item.Emprestimo = new EmprestimoInfo
    {
        Ativo = true,
        ParaQuem = emp.ParaQuem,
        Contato = emp.Contato,
        DataSaida = emp.DataSaida ?? DateTime.UtcNow,
        PrevisaoDevolucao = emp.PrevisaoDevolucao
    };
    item.Historico.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} — Emprestado para {emp.ParaQuem}");
    col.Update(item);
    return Results.Ok(item);
});

app.MapPost("/api/patrimonio/{id}/devolver", (string id, LiteDatabase db) =>
{
    var col = db.GetCollection<ItemPatrimonio>("itens_patrimonio");
    var item = col.FindById(id);
    if (item is null) return Results.NotFound();
    var quem = item.Emprestimo?.ParaQuem ?? "responsável";
    item.Status = "Disponivel";
    item.Emprestimo = new EmprestimoInfo { Ativo = false };
    item.Historico.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} — Devolvido por {quem}");
    col.Update(item);
    return Results.Ok(item);
});

// ==================== AGENDAMENTOS ====================
app.MapGet("/api/agendamentos", (LiteDatabase db) =>
    Results.Ok(new { fonte = "litedb", dados = db.GetCollection<Agendamento>("agendamentos").FindAll().ToList() }));

app.MapPost("/api/agendamentos", (Agendamento ag, LiteDatabase db) =>
{
    if (ag.DataFim <= ag.DataInicio)
        return Results.BadRequest(new { erro = "A data de término deve ser posterior à data de início." });

    var col = db.GetCollection<Agendamento>("agendamentos");
    if (!string.IsNullOrWhiteSpace(ag.LocalizacaoId))
    {
        var conflito = col.Find(x =>
            x.LocalizacaoId == ag.LocalizacaoId &&
            x.DataInicio < ag.DataFim &&
            x.DataFim > ag.DataInicio).FirstOrDefault();

        if (conflito is not null)
            return Results.Conflict(new { erro = $"Conflito de horário com '{conflito.Titulo}' ({conflito.DataInicio:dd/MM HH:mm} - {conflito.DataFim:HH:mm})." });
    }

    ag.Id = string.IsNullOrWhiteSpace(ag.Id) ? Guid.NewGuid().ToString() : ag.Id;
    col.Insert(ag);
    return Results.Created($"/api/agendamentos/{ag.Id}", ag);
});

app.MapDelete("/api/agendamentos/{id}", (string id, LiteDatabase db) =>
    db.GetCollection<Agendamento>("agendamentos").Delete(id) ? Results.NoContent() : Results.NotFound());

// ==================== ANOTAÇÕES ====================
app.MapGet("/api/anotacoes", (LiteDatabase db) =>
    Results.Ok(db.GetCollection<Anotacao>("anotacoes").FindAll().OrderByDescending(x => x.DataCriacao).ToList()));

app.MapPost("/api/anotacoes", (Anotacao nota, LiteDatabase db) =>
{
    nota.Id = string.IsNullOrWhiteSpace(nota.Id) ? Guid.NewGuid().ToString() : nota.Id;
    nota.DataCriacao = DateTime.UtcNow;
    db.GetCollection<Anotacao>("anotacoes").Insert(nota);
    return Results.Created($"/api/anotacoes/{nota.Id}", nota);
});

app.MapDelete("/api/anotacoes/{id}", (string id, LiteDatabase db) =>
    db.GetCollection<Anotacao>("anotacoes").Delete(id) ? Results.NoContent() : Results.NotFound());

// ==================== CHAMADOS ====================
app.MapGet("/api/chamados", (LiteDatabase db) =>
    Results.Ok(db.GetCollection<Chamado>("chamados").FindAll().OrderByDescending(x => x.DataCriacao).ToList()));

app.MapPost("/api/chamados", (Chamado chamado, LiteDatabase db) =>
{
    chamado.Id = string.IsNullOrWhiteSpace(chamado.Id) ? Guid.NewGuid().ToString() : chamado.Id;
    chamado.Status = "Aberto";
    chamado.DataCriacao = DateTime.UtcNow;
    db.GetCollection<Chamado>("chamados").Insert(chamado);
    return Results.Created($"/api/chamados/{chamado.Id}", chamado);
});

app.MapPut("/api/chamados/{id}", (string id, Chamado chamado, LiteDatabase db) =>
{
    chamado.Id = id;
    var ok = db.GetCollection<Chamado>("chamados").Update(chamado);
    return ok ? Results.Ok(chamado) : Results.NotFound();
});

// Inicia o Kestrel e aguarda a porta 5122 estar pronta
await app.StartAsync();

var webRoot = app.Environment.WebRootPath ?? Path.Combine(AppContext.BaseDirectory, "wwwroot");
var iconCandidates = new[]
{
    Path.Combine(webRoot, "img", "atlas_icone.ico"),
    Path.Combine(webRoot, "img", "atlas_icone.png")
};
var iconPath = iconCandidates.FirstOrDefault(File.Exists);

// Executa o Photino em uma thread STA dedicada (evita tela preta no WebView2/Windows)
var uiThread = new Thread(() =>
{
    var window = new PhotinoWindow()
        .SetTitle("Atlas")
        .SetSize(1280, 820)
        .Center()
        .SetUseOsDefaultSize(false)
        .SetDevToolsEnabled(false);

    if (iconPath is not null)
        window.SetIconFile(iconPath);

    window.Load($"http://127.0.0.1:{porta}");
    window.WaitForClose();
});

if (OperatingSystem.IsWindows())
    uiThread.SetApartmentState(ApartmentState.STA);

uiThread.Start();
uiThread.Join();

// Encerra o Kestrel limpo ao fechar a janela
await app.StopAsync();

static string? ObterIpLocal()
{
    try
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0);
        socket.Connect("8.8.8.8", 65530);
        if (socket.LocalEndPoint is IPEndPoint endPoint)
            return endPoint.Address.ToString();
    }
    catch
    {
        // Fallback para DNS local caso esteja totalmente offline
    }

    return Dns.GetHostEntry(Dns.GetHostName())
        .AddressList
        .FirstOrDefault(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
        ?.ToString();
}

static string EscCsv(string? valor)
{
    if (string.IsNullOrEmpty(valor)) return "";
    var v = valor.Replace("\"", "\"\"");
    if (v.Length > 0 && (v[0] == '=' || v[0] == '+' || v[0] == '-' || v[0] == '@'))
        v = "'" + v;
    return (v.Contains(';') || v.Contains('"') || v.Contains('\n') || v.Contains('\r'))
        ? $"\"{v}\""
        : v;
}