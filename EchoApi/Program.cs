var app = WebApplication.Create(args);

// Endpoint de prueba: GET /say?text=algo
app.MapGet("/say", (string text) =>
{
    return Results.Json(new { ok = true, echo = text, at = DateTime.UtcNow });
});

app.Run();
