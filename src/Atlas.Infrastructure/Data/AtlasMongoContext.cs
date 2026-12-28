using Atlas.Core.Entities;
using MongoDB.Driver;

namespace Atlas.Infrastructure.Data;

public class AtlasMongoContext
{
    private readonly IMongoDatabase _database;

    public AtlasMongoContext(string connectionString, string databaseName)
    {
        var client = new MongoClient(connectionString);
        _database = client.GetDatabase(databaseName);
    }

    public IMongoCollection<Ambiente> Ambientes =>
        _database.GetCollection<Ambiente>("ambientes");

    public IMongoCollection<Localizacao> Localizacoes =>
        _database.GetCollection<Localizacao>("localizacoes");

    public IMongoCollection<ItemPatrimonio> ItensPatrimonio =>
        _database.GetCollection<ItemPatrimonio>("itens_patrimonio");

    public IMongoCollection<Agendamento> Agendamentos =>
        _database.GetCollection<Agendamento>("agendamentos");

    public IMongoCollection<Anotacao> Anotacoes =>
        _database.GetCollection<Anotacao>("anotacoes");

    public IMongoCollection<Chamado> Chamados =>
        _database.GetCollection<Chamado>("chamados");
}
