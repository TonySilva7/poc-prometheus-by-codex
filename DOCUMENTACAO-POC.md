# POC didática: Web API .NET 9 + Prometheus + Grafana

Este projeto demonstra como instrumentar uma API .NET 9 para observabilidade com Prometheus e Grafana, incluindo execução local via Docker Compose.

## 1) Estrutura criada

```text
poc-codex/
├─ ObservabilityDemo.Api/
│  ├─ Dockerfile
│  ├─ ObservabilityDemo.Api.csproj
│  └─ Program.cs
├─ prometheus/
│  └─ prometheus.yml
├─ grafana/
│  ├─ provisioning/
│  │  ├─ datasources/
│  │  │  └─ datasource.yml
│  │  └─ dashboards/
│  │     └─ dashboards.yml
│  └─ dashboards/
│     └─ dotnet-observability.json
├─ docker-compose.yml
└─ DOCUMENTACAO-POC.md
```

## 2) Passo a passo para configurar Prometheus em uma Web API .NET 9

1. Criar a API:

```bash
dotnet new webapi -n ObservabilityDemo.Api
```

2. Adicionar pacote de instrumentação Prometheus:

```bash
cd ObservabilityDemo.Api
dotnet add package prometheus-net.AspNetCore
```

3. No `Program.cs`, adicionar:
- `app.UseHttpMetrics()` para coletar métricas HTTP automaticamente.
- `app.MapMetrics("/metrics")` para expor o endpoint de scrape.
- Métricas de negócio com `Counter` e `Histogram`.

Trecho principal:

```csharp
app.UseHttpMetrics(options =>
{
    options.ReduceStatusCodeCardinality();
});

var ordersCreatedCounter = Metrics.CreateCounter(
    "orders_created_total",
    "Total de pedidos criados pela API.",
    new CounterConfiguration { LabelNames = new[] { "status" } });

var orderProcessingHistogram = Metrics.CreateHistogram(
    "order_processing_seconds",
    "Tempo gasto para processar pedidos em segundos.",
    new HistogramConfiguration
    {
        Buckets = Histogram.ExponentialBuckets(start: 0.01, factor: 2, count: 10)
    });

app.MapMetrics("/metrics");
```

4. Testar localmente:

```bash
dotnet run
curl http://localhost:5000/metrics
```

Observação: a porta local pode variar conforme perfil de execução.

## 3) Passo a passo para configurar o Dockerfile da API .NET

1. Criar `ObservabilityDemo.Api/Dockerfile` em modo multi-stage:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["ObservabilityDemo.Api.csproj", "./"]
RUN dotnet restore "ObservabilityDemo.Api.csproj"
COPY . .
RUN dotnet publish "ObservabilityDemo.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ObservabilityDemo.Api.dll"]
```

2. Build manual (opcional):

```bash
docker build -t observability-demo-api ./ObservabilityDemo.Api
```

## 4) Passo a passo para configurar `docker-compose` (API, Prometheus, Grafana)

1. Criar `docker-compose.yml` com os 3 serviços.
2. Montar o arquivo `prometheus.yml` no container Prometheus.
3. Montar os arquivos de provisionamento do Grafana para subir com datasource/dashboard prontos.

Subir stack:

```bash
docker compose up --build -d
```

Verificar:
- API: [http://localhost:8080](http://localhost:8080)
- Métricas: [http://localhost:8080/metrics](http://localhost:8080/metrics)
- Prometheus: [http://localhost:9090](http://localhost:9090)
- Grafana: [http://localhost:3000](http://localhost:3000) (admin/admin123)

Gerar tráfego de teste:

```bash
for i in {1..30}; do curl -X POST http://localhost:8080/orders; done
```

## 5) Sessão com YAMLs de configuração do Grafana

### 5.1 Datasource (`grafana/provisioning/datasources/datasource.yml`)

```yaml
apiVersion: 1

datasources:
  - name: Prometheus
    uid: prometheus
    type: prometheus
    access: proxy
    url: http://prometheus:9090
    isDefault: true
    editable: false
```

### 5.2 Provider de dashboards (`grafana/provisioning/dashboards/dashboards.yml`)

```yaml
apiVersion: 1

providers:
  - name: "DotNet Observability"
    orgId: 1
    folder: "POC .NET"
    type: file
    disableDeletion: false
    editable: true
    options:
      path: /var/lib/grafana/dashboards
```

## 6) Configuração do Prometheus (`prometheus/prometheus.yml`)

```yaml
global:
  scrape_interval: 5s
  evaluation_interval: 5s

scrape_configs:
  - job_name: "dotnet-api"
    metrics_path: /metrics
    static_configs:
      - targets: ["api:8080"]
```

## 7) O que foi instrumentado na API

- Métricas HTTP automáticas:
  - `http_requests_received_total`
  - `http_request_duration_seconds`
  - `http_requests_in_progress`
- Métricas de negócio:
  - `orders_created_total{status="ok|slow"}`
  - `order_processing_seconds`

## 8) Troubleshooting rápido

- Se o Grafana subir sem dashboard, confira volume de `./grafana/dashboards` e o caminho do provider.
- Se Prometheus não coletar métricas, valide se `targets` aponta para `api:8080` (nome do serviço no compose, não `localhost`).
- Se faltar pacote NuGet, rode `dotnet restore` com internet liberada.
