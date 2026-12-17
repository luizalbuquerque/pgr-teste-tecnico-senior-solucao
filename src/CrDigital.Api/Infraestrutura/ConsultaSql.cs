using Npgsql;

namespace CrDigital.Api.Infraestrutura;

public sealed class ConsultaSql
{
    private readonly List<string> _condicoes = [];
    private readonly List<(string Nome, object Valor)> _parametros = [];

    public ConsultaSql Filtrar(string condicao, string nome, object valor)
    {
        _condicoes.Add(condicao);
        _parametros.Add((nome, valor));
        return this;
    }

    public ConsultaSql Parametro(string nome, object valor)
    {
        _parametros.Add((nome, valor));
        return this;
    }

    public string Where => _condicoes.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", _condicoes);

    public NpgsqlBatchCommand Comando(string sql)
    {
        var comando = new NpgsqlBatchCommand(sql.Replace("{where}", Where, StringComparison.Ordinal));
        foreach (var (nome, valor) in _parametros)
        {
            comando.Parameters.AddWithValue(nome, valor);
        }

        return comando;
    }

    public static NpgsqlBatchCommand Comando(string sql, params (string Nome, object Valor)[] parametros)
    {
        var consulta = new ConsultaSql();
        foreach (var (nome, valor) in parametros)
        {
            consulta.Parametro(nome, valor);
        }

        return consulta.Comando(sql);
    }
}
