using System.Data;
using Microsoft.Data.SqlClient;

namespace Tramite;

public record Area(int Id, string Nombre);
public record Expediente(int Id, string Numero, string Solicitante, string Documento, string Asunto, int Folios, string Estado, int IdArea, string Area, DateTime Ingreso, string? Adjunto);
public record Movimiento(string Tipo, string? Origen, string? Destino, string Estado, string? Observacion, DateTime Fecha);
public record Archivo(string Nombre, byte[] Contenido);

/// <summary>Acceso a BD_TRAMITE. Reintenta cuando SQLMUNI se está trasladando de nodo.</summary>
public class Repositorio(IConfiguration cfg, ILogger<Repositorio> log)
{
    public static readonly string[] Estados = ["Registrado", "Derivado", "En evaluación", "Observado", "Atendido", "Archivado"];
    readonly string cadena = cfg.GetConnectionString("Tramite")!;

    // escribe: si la conexión se corta después de enviar un cambio, no se repite (podría duplicarlo).
    async Task<T> Ejecutar<T>(Func<SqlConnection, Task<T>> accion, bool escribe = false)
    {
        var limite = DateTime.UtcNow.AddSeconds(25);
        for (var intento = 1; ; intento++)
        {
            var enviado = false;
            try
            {
                await using var cn = new SqlConnection(cadena);
                await cn.OpenAsync();
                enviado = escribe;
                return await accion(cn);
            }
            catch (SqlException ex) when (!enviado && EsTemporal(ex) && DateTime.UtcNow < limite)
            {
                log.LogWarning("SQLMUNI no responde (error {Numero}), intento {Intento}", ex.Number, intento);
                SqlConnection.ClearAllPools();
                await Task.Delay(Math.Min(500 * intento, 3000));
            }
        }
    }

    // Solo errores de conexión: un error de datos no se debe repetir.
    // Clase 20 o mayor: SQL Server o la red cerraron la conexión, incluidos los cortes del canal cifrado.
    static bool EsTemporal(SqlException ex) => ex.Class >= 20 || ex.InnerException is System.ComponentModel.Win32Exception || ex.Number is -2 or -1 or 2 or 53 or 64 or 121 or 233 or 596 or 921 or 922 or 924 or 927 or 4060 or 6005 or 10053 or 10054 or 10060 or 10061 or 11001 or 17142 or 18401 or 18456;

    static SqlCommand Cmd(SqlConnection cn, string sql, params (string, object?)[] p)
    {
        var c = new SqlCommand(sql, cn) { CommandTimeout = 10 };
        foreach (var (n, v) in p) c.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return c;
    }

    const string Base = @"SELECT e.IdExpediente, e.Numero, e.Solicitante, e.Documento, e.Asunto, e.Folios, e.Estado, e.IdAreaActual, a.Nombre, e.FechaIngreso, d.Nombre
        FROM dbo.Expedientes e JOIN dbo.Areas a ON a.IdArea = e.IdAreaActual LEFT JOIN dbo.Adjuntos d ON d.IdExpediente = e.IdExpediente ";

    static Expediente Leer(SqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetInt32(5),
        r.GetString(6), r.GetInt32(7), r.GetString(8), r.GetDateTime(9), r.IsDBNull(10) ? null : r.GetString(10));

    public Task<(string Nodo, int Total)> Estado() => Ejecutar(async cn =>
    {
        await using var r = await Cmd(cn, "SELECT CAST(SERVERPROPERTY('ComputerNamePhysicalNetBIOS') AS NVARCHAR(60)), (SELECT COUNT(*) FROM dbo.Expedientes)").ExecuteReaderAsync();
        await r.ReadAsync();
        return (r.GetString(0), r.GetInt32(1));
    });

    public Task<List<Area>> Areas() => Ejecutar(async cn =>
    {
        var l = new List<Area>();
        await using var r = await Cmd(cn, "SELECT IdArea, Nombre FROM dbo.Areas WHERE Activa = 1 ORDER BY IdArea").ExecuteReaderAsync();
        while (await r.ReadAsync()) l.Add(new(r.GetInt32(0), r.GetString(1)));
        return l;
    });

    public Task<List<Expediente>> Buscar(string? texto, int? area, string? estado) => Ejecutar(async cn =>
    {
        var l = new List<Expediente>();
        var t = string.IsNullOrWhiteSpace(texto) ? null : "%" + texto.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        await using var r = await Cmd(cn, "SELECT TOP 100 * FROM (" + Base + @") x (Id,Numero,Solicitante,Documento,Asunto,Folios,Estado,IdArea,Area,Ingreso,Adjunto)
            WHERE (@t IS NULL OR Numero LIKE @t OR Solicitante LIKE @t OR Documento LIKE @t OR Asunto LIKE @t)
              AND (@a IS NULL OR IdArea = @a) AND (@e IS NULL OR Estado = @e) ORDER BY Id DESC",
            ("@t", t), ("@a", area), ("@e", string.IsNullOrEmpty(estado) ? null : estado)).ExecuteReaderAsync();
        while (await r.ReadAsync()) l.Add(Leer(r));
        return l;
    });

    public Task<Dictionary<string, int>> Resumen() => Ejecutar(async cn =>
    {
        var d = Estados.ToDictionary(e => e, _ => 0);
        await using var r = await Cmd(cn, "SELECT Estado, COUNT(*) FROM dbo.Expedientes GROUP BY Estado").ExecuteReaderAsync();
        while (await r.ReadAsync()) d[r.GetString(0)] = r.GetInt32(1);
        return d;
    });

    public Task<(Expediente? Exp, List<Movimiento> Historial)> Detalle(int id) => Ejecutar(async cn =>
    {
        Expediente? e = null;
        var h = new List<Movimiento>();
        await using (var r = await Cmd(cn, Base + "WHERE e.IdExpediente = @id", ("@id", id)).ExecuteReaderAsync())
            if (await r.ReadAsync()) e = Leer(r);
        if (e is null) return (e, h);
        await using var m = await Cmd(cn, @"SELECT m.Tipo, o.Nombre, d.Nombre, m.Estado, m.Observacion, m.Fecha FROM dbo.Movimientos m
            LEFT JOIN dbo.Areas o ON o.IdArea = m.IdAreaOrigen LEFT JOIN dbo.Areas d ON d.IdArea = m.IdAreaDestino
            WHERE m.IdExpediente = @id ORDER BY m.IdMovimiento DESC", ("@id", id)).ExecuteReaderAsync();
        while (await m.ReadAsync())
            h.Add(new(m.GetString(0), m.IsDBNull(1) ? null : m.GetString(1), m.IsDBNull(2) ? null : m.GetString(2), m.GetString(3), m.IsDBNull(4) ? null : m.GetString(4), m.GetDateTime(5)));
        return (e, h);
    });

    public Task<Archivo?> Adjunto(int id) => Ejecutar(async cn =>
    {
        await using var r = await Cmd(cn, "SELECT Nombre, Contenido FROM dbo.Adjuntos WHERE IdExpediente = @id", ("@id", id)).ExecuteReaderAsync();
        return await r.ReadAsync() ? new Archivo(r.GetString(0), (byte[])r[1]) : null;
    });

    // Cada operación guarda expediente y movimiento juntos, o no guarda nada (XACT_ABORT + transacción).
    public Task<int> Registrar(string solicitante, string documento, string asunto, int folios, Archivo? pdf) => Ejecutar(async cn =>
    {
        var c = Cmd(cn, @"SET XACT_ABORT ON; BEGIN TRAN;
            DECLARE @mesa INT = (SELECT IdArea FROM dbo.Areas WHERE Nombre = N'Trámite Documentario');
            INSERT dbo.Expedientes(Solicitante, Documento, Asunto, Folios, IdAreaActual) VALUES (@s, @d, @a, @f, @mesa);
            DECLARE @id INT = SCOPE_IDENTITY();
            INSERT dbo.Movimientos(IdExpediente, Tipo, IdAreaDestino, Estado, Observacion) VALUES (@id, N'Registro', @mesa, N'Registrado', N'Ingreso por mesa de partes');
            IF @n IS NOT NULL INSERT dbo.Adjuntos(IdExpediente, Nombre, Tamano, Contenido) VALUES (@id, @n, DATALENGTH(@c), @c);
            COMMIT; SELECT @id;", ("@s", solicitante), ("@d", documento), ("@a", asunto), ("@f", folios), ("@n", pdf?.Nombre));
        c.Parameters.Add("@c", SqlDbType.VarBinary, -1).Value = (object?)pdf?.Contenido ?? DBNull.Value;
        return (int)(await c.ExecuteScalarAsync())!;
    }, escribe: true);

    public Task<int> Derivar(int id, int destino, string? obs) => Ejecutar(cn => Cmd(cn, @"SET XACT_ABORT ON; BEGIN TRAN;
        DECLARE @o INT = (SELECT IdAreaActual FROM dbo.Expedientes WITH (UPDLOCK) WHERE IdExpediente = @id);
        IF @o <> @x BEGIN
          UPDATE dbo.Expedientes SET IdAreaActual = @x, Estado = N'Derivado' WHERE IdExpediente = @id;
          INSERT dbo.Movimientos(IdExpediente, Tipo, IdAreaOrigen, IdAreaDestino, Estado, Observacion) VALUES (@id, N'Derivación', @o, @x, N'Derivado', @obs);
        END COMMIT;", ("@id", id), ("@x", destino), ("@obs", obs)).ExecuteNonQueryAsync(), escribe: true);

    public Task<int> CambiarEstado(int id, string estado, string? obs) => Ejecutar(cn => Cmd(cn, @"SET XACT_ABORT ON; BEGIN TRAN;
        DECLARE @o INT, @e NVARCHAR(15); SELECT @o = IdAreaActual, @e = Estado FROM dbo.Expedientes WITH (UPDLOCK) WHERE IdExpediente = @id;
        IF @e <> @n BEGIN
          UPDATE dbo.Expedientes SET Estado = @n WHERE IdExpediente = @id;
          INSERT dbo.Movimientos(IdExpediente, Tipo, IdAreaOrigen, IdAreaDestino, Estado, Observacion) VALUES (@id, N'Estado', @o, @o, @n, @obs);
        END COMMIT;", ("@id", id), ("@n", estado), ("@obs", obs)).ExecuteNonQueryAsync(), escribe: true);
}
