using StackExchange.Redis;
using System;
using System.Threading.Tasks;

public class RedisService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;

    public RedisService(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _db = redis.GetDatabase();
    }

    // Normaliza número: remove "@c.us" e espaços
    private string NormalizeNumber(string number)
    {
        return number?.Replace("@c.us", "")
                      .Replace("@lid", "")
                      .Trim();
    }

    // ======================================
    // 🔵 GET STRING
    // ======================================
    public async Task<string> GetStringAsync(string key)
    {
        var redisValue = await _db.StringGetAsync(key);
        return redisValue.HasValue ? redisValue.ToString() : null;
    }

    // ======================================
    // 🔵 SET STRING COM EXPIRAÇÃO OPCIONAL
    // ======================================
    public async Task SetStringAsync(string key, string value, TimeSpan? expiry = null)
    {
        if (expiry.HasValue)
            await _db.StringSetAsync(key, value, expiry.Value);
        else
            await _db.StringSetAsync(key, value);
    }

    // ======================================
    // 🔵 OBTER TTL (tempo restante) DE UMA CHAVE
    // ======================================
    public async Task<TimeSpan?> GetTTLAsync(string key)
    {
        return await _db.KeyTimeToLiveAsync(key);
    }

    // ======================================
    // 🔵 BLOQUEAR NÚMERO
    // ======================================
    public async Task BlockNumberAsync(string number, int days)
    {
        var cleanNumber = NormalizeNumber(number);
        var key = $"blocked:{NormalizeNumber(number)}";
        var expiration = TimeSpan.FromDays(days);
        await _db.StringSetAsync(key, "blocked", expiration);
    }

    // ======================================
    // 🔵 DESBLOQUEAR NÚMERO
    // ======================================
    public async Task UnblockNumberAsync(string number)
    {
        var cleanNumber = NormalizeNumber(number);
        var key = $"blocked:{cleanNumber}";  // Usando o formato bloqueado
        await _db.KeyDeleteAsync(key);
    }

    // ======================================
    // 🔵 VERIFICAR SE ESTÁ BLOQUEADO COM TTL (COM DEBUG)
    // ======================================
    public async Task<(bool IsBlocked, int DaysLeft)> IsNumberBlockedAsync(string number)
    {
        var cleanNumber = NormalizeNumber(number);
        var key = $"blocked:{NormalizeNumber(number)}";

        Console.WriteLine($"Verificando chave no Redis: '{key}'");

        bool exists = await _db.KeyExistsAsync(key);
        if (!exists)
        {
            Console.WriteLine("Chave não encontrada.");
            return (false, 0);
        }

        var ttl = await _db.KeyTimeToLiveAsync(key);
        int daysLeft = ttl.HasValue ? (int)Math.Ceiling(ttl.Value.TotalDays) : -1;

        Console.WriteLine($"Chave encontrada. TTL: {(ttl.HasValue ? ttl.Value.ToString() : "sem expiração")}");

        return (true, daysLeft);
    }
}