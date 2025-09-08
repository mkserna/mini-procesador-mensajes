using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

const string connectionString = "UseDevelopmentStorage=true";
const string queueName = "jobs";

// Usamos Base64 para evitar problemas de caracteres especiales
var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
var queue = new QueueClient(connectionString, queueName, options);

await queue.CreateIfNotExistsAsync();

if (!await queue.ExistsAsync())
{
    Console.WriteLine("No se pudo crear/verificar la cola 'jobs'. ¿Azurite está corriendo?");
    return;
}

// Mensaje por argumentos o por stdin
string? message = args.Length > 0
    ? string.Join(" ", args)
    : (Console.IsInputRedirected ? (await Console.In.ReadToEndAsync())?.Trim() : null);

if (string.IsNullOrWhiteSpace(message))
{
    Console.WriteLine("Uso: dotnet run -- \"Tu mensaje\"   (o pasa texto por stdin)");
    return;
}

await queue.SendMessageAsync(message);
Console.WriteLine($"[Receiver] Publicado en 'jobs': {message}");
