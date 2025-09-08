using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using System.Net.Http;
using System.Web;
using DotNetEnv;

const string connectionString = "UseDevelopmentStorage=true";
const string queueName = "jobs";

// Carga .env si existe (no falla si no está)
try { Env.TraversePath().Load(); } catch { /* ignora */ }

// Lee ENDPOINT_URL de entorno
string? endpoint = Environment.GetEnvironmentVariable("ENDPOINT_URL");
if (string.IsNullOrWhiteSpace(endpoint))
{
    Console.WriteLine("ERROR: ENDPOINT_URL no está configurado. Usa un .env o export ENDPOINT_URL=...");
    return;
}

// Cliente de la cola (mismo encoding que Receiver)
var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
var queue = new QueueClient(connectionString, queueName, options);
await queue.CreateIfNotExistsAsync();

if (!await queue.ExistsAsync())
{
    Console.WriteLine("ERROR: La cola 'jobs' no existe y no se pudo crear. ¿Azurite está corriendo?");
    return;
}

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

// Función para construir la URL con ?text=...
string BuildUrl(string baseUrl, string param)
{
    var uri = new Uri(baseUrl);
    var query = HttpUtility.ParseQueryString(uri.Query);
    query["text"] = param; // usar el parámetro recibido
    var ub = new UriBuilder(uri) { Query = query.ToString()! };
    return ub.Uri.ToString();
}

// Procesa hasta vaciar la cola
while (true)
{
    // VisibilityTimeout evita que otros lectores vean el mismo mensaje durante el procesamiento
    QueueMessage? msg = (await queue.ReceiveMessageAsync(visibilityTimeout: TimeSpan.FromSeconds(90))).Value;

    if (msg is null)
    {
        Console.WriteLine("[Processor] Cola vacía. Saliendo.");
        break;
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

            // Si el servidor respondió 5xx, leemos cuerpo para diagnosticar
            if ((int)response.StatusCode >= 500)
            {
                var errBody = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase} - Body: {errBody}");
            }

            if (response.IsSuccessStatusCode) break;

            // 4xx/otros no exitosos
            lastError = new HttpRequestException($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
        }
        catch (Exception ex)
        {
            lastError = ex;
        }

        var backoffSeconds = Math.Pow(2, attempt); // 2,4,8,16,32
        var jitterMs = rng.Next(0, 500);           // + hasta 0.5s de jitter
        var delay = TimeSpan.FromSeconds(backoffSeconds) + TimeSpan.FromMilliseconds(jitterMs);
        Console.WriteLine($"[Processor] Intento {attempt} falló: {lastError?.Message}. Reintentando en {delay.TotalSeconds:F1}s...");
        await Task.Delay(delay);
    }

    if (response is null || !response.IsSuccessStatusCode)
    {
        Console.WriteLine($"[Processor] ERROR: No fue posible obtener respuesta del endpoint después de {maxRetries} intentos.");
        // Importante: NO borrar el mensaje si no se procesó exitosamente (permite reintentos posteriores)
        continue;
    }

    string body = await response.Content.ReadAsStringAsync();
    Console.WriteLine("[Processor] Respuesta HTTP:");
    Console.WriteLine(body);

    // Si todo OK, borra el mensaje de la cola
    await queue.DeleteMessageAsync(msg.MessageId, msg.PopReceipt);
    Console.WriteLine("[Processor] Mensaje procesado y eliminado.");
}
