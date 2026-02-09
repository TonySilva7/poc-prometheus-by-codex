using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Mantemos o OpenAPI para facilitar testes manuais da API durante a POC.
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Coleta automática de métricas HTTP (latência, requests em andamento, total por código, etc.).
// Isso evita instrumentar endpoint por endpoint para telemetria básica de API.
app.UseHttpMetrics(options =>
{
    // Reduz cardinalidade de labels (200 em vez de 200,201,202...), evitando séries excessivas.
    options.ReduceStatusCodeCardinality();
});

// Métrica de negócio: total de pedidos criados, com status como label.
var ordersCreatedCounter = Metrics
    .CreateCounter(
        "orders_created_total",
        "Total de pedidos criados pela API.",
        new CounterConfiguration
        {
            LabelNames = new[] { "status" }
        });

// Métrica de negócio: tempo de processamento para simular operação crítica.
var orderProcessingHistogram = Metrics
    .CreateHistogram(
        "order_processing_seconds",
        "Tempo gasto para processar pedidos em segundos.",
        new HistogramConfiguration
        {
            // Buckets definidos manualmente para ficar didático no dashboard.
            Buckets = Histogram.ExponentialBuckets(start: 0.01, factor: 2, count: 10)
        });

app.MapGet("/", () => Results.Ok(new
{
    service = "ObservabilityDemo.Api",
    message = "API online. Consulte /metrics para o Prometheus."
}));

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapPost("/orders", async () =>
{
    // Medimos a duração manualmente para representar uma transação de negócio.
    using var timer = orderProcessingHistogram.NewTimer();

    // Simulação de trabalho para gerar variação temporal nas métricas.
    var simulatedDelayMs = Random.Shared.Next(50, 800);
    await Task.Delay(simulatedDelayMs);

    var status = simulatedDelayMs > 500 ? "slow" : "ok";
    ordersCreatedCounter.WithLabels(status).Inc();

    return Results.Created($"/orders/{Guid.NewGuid()}", new
    {
        status,
        processingTimeMs = simulatedDelayMs
    });
});

// Endpoint que expõe métricas no formato texto esperado pelo Prometheus.
app.MapMetrics("/metrics");

app.Run();
