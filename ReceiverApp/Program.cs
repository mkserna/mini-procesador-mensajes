using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using DotNetEnv;   // Para .env

try { Env.TraversePath().Load(); } catch { /* ignora */ }

string connectionString = Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING") ?? "UseDevelopmentStorage=true";
string queueName        = Environment.GetEnvironmentVariable("QUEUE_NAME") ?? "jobs";

var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
var queue = new QueueClient(connectionString, queueName, options);

// Espera resiliente a que Azurite/cola estén listos
if (!await WaitForQueueReadyAsync(queue))
{
    Console.WriteLine($"No se pudo crear/verificar la cola '{queueName}'. ¿Azurite está corriendo?");
    return;
}

// Mensaje por argumentos o stdin
string? message = args.Length > 0
    ? string.Join(" ", args)
    : (Console.IsInputRedirected ? (await Console.In.ReadToEndAsync())?.Trim() : null);

if (string.IsNullOrWhiteSpace(message))
{
    Console.WriteLine("Uso: dotnet run -- \"Tu mensaje\"   (o pasa texto por stdin)");
    return;
}

await queue.SendMessageAsync(message);
Console.WriteLine($"[Receiver] Publicado en '{queueName}': {message}");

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
