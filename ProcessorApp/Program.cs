using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using System.Net.Http;
using System.Web;            // Para HttpUtility
using DotNetEnv;            // Para .env

// --- Carga configuración (soporta .env) ---
try { Env.TraversePath().Load(); } catch { /* ignora si no hay .env */ }

string connectionString = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING") ?? "UseDevelopmentStorage=true";
string queueName        = Environment.GetEnvironmentVariable("QUEUE_NAME") ?? "jobs";
string? endpoint        = Environment.GetEnvironmentVariable("ENDPOINT_URL");

if (string.IsNullOrWhiteSpace(endpoint))
{
    Console.WriteLine("ERROR: ENDPOINT_URL no está configurado. Usa un .env o export ENDPOINT_URL=...");
    return;
}

// --- Clientes de cola (encoding Base64 para compatibilidad) ---
var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
var queue = new QueueClient(connectionString, queueName, options);

// Espera resiliente a que Azurite/cola estén listos
if (!await WaitForQueueReadyAsync(queue))
{
    Console.WriteLine($"ERROR: No pude verificar la cola '{queueName}'. ¿Azurite está corriendo en 10001?");
    return;
}

// Dead-Letter Queue (DLQ) para poison messages
string dlqName = $"{queueName}-deadletter";
var dlq = new QueueClient(connectionString, dlqName, options);
await dlq.CreateIfNotExistsAsync();

// HTTP client con timeout razonable
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

// Construye URL agregando ?text=...
string BuildUrl(string baseUrl, string param)
{
    var uri = new Uri(baseUrl);
    var query = HttpUtility.ParseQueryString(uri.Query);
    query["text"] = param;
    var ub = new UriBuilder(uri) { Query = query.ToString()! };
    return ub.Uri.ToString();
}

// Umbral de poison configurable (default 5)
int poisonThreshold = int.TryParse(Environment.GetEnvironmentVariable("POISON_THRESHOLD"), out var t) ? t : 5;

// Procesa hasta vaciar la cola
while (true)
{
    // Visibilidad amplia para cubrir reintentos HTTP
    QueueMessage? msg = (await queue.ReceiveMessageAsync(visibilityTimeout: TimeSpan.FromSeconds(90))).Value;

    if (msg is null)
    {
        Console.WriteLine("[Processor] Cola vacía. Saliendo.");
        break;
    }

    // Si el mensaje ya fue levantado muchas veces, muévelo a DLQ
    if (msg.DequeueCount >= poisonThreshold)
    {
        await dlq.SendMessageAsync(msg.MessageText);
        await queue.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
        Console.WriteLine($"[Processor] Movido a DLQ ({dlqName}) por DequeueCount={msg.DequeueCount}");
        continue;
    }

    string text = msg.MessageText;
    Console.WriteLine($"[Processor] Procesando: \"{text}\"");

    const int maxRetries = 5;
    int attempt = 0;
    HttpResponseMessage? response = null;
    Exception? lastError = null;
    var rng = new Random();

    while (attempt < maxRetries)
    {
        attempt++;
        try
        {
            var url = BuildUrl(endpoint!, text);
            Console.WriteLine($"[Processor] Llamando: {url}");
            response = await http.GetAsync(url);

            // Si el server devuelve 5xx, lee el cuerpo para diagnóstico y fuerza retry
            if ((int)response.StatusCode >= 500)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase} - Body: {errBody}");
            }

            if (response.IsSuccessStatusCode) break;

            // 4xx u otros no exitosos
            lastError = new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
        }
        catch (Exception ex)
        {
            lastError = ex;
        }

        var backoffSeconds = Math.Pow(2, attempt); // 2,4,8,16,32
        var jitterMs = rng.Next(0, 500);           // + hasta 0.5s
        var delay = TimeSpan.FromSeconds(backoffSeconds) + TimeSpan.FromMilliseconds(jitterMs);
        Console.WriteLine($"[Processor] Intento {attempt} falló: {lastError?.Message}. Reintentando en {delay.TotalSeconds:F1}s...");
        await Task.Delay(delay);
    }

    if (response is null || !response.IsSuccessStatusCode)
    {
        Console.WriteLine($"[Processor] ERROR: No fue posible obtener respuesta del endpoint después de {maxRetries} intentos.");
        // No borrar: el mensaje volverá a ser visible y aumentará DequeueCount; eventualmente irá a DLQ
        continue;
    }

    string body = await response.Content.ReadAsStringAsync();
    Console.WriteLine("[Processor] Respuesta HTTP:");
    Console.WriteLine(body);

    await queue.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
    Console.WriteLine("[Processor] Mensaje procesado y eliminado.");
}

// -------- Helper local: espera resiliente de la cola ----------
static async Task<bool> WaitForQueueReadyAsync(QueueClient queue, int attempts = 5)
{
    for (int i = 1; i <= attempts; i++)
    {
        try
        {
            await queue.CreateIfNotExistsAsync();
            if (await queue.ExistsAsync()) return true;
        }
        catch (Azure.RequestFailedException ex)
        {
            Console.WriteLine($"[Startup] Azurite/Queue no disponible (intento {i}/{attempts}): {ex.Message}");
        }
        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, i))); // 2,4,8,16,32
    }
    return false;
}
