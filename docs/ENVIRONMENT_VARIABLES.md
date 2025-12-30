# Environment Variables Documentation

Este documento descreve todas as variáveis de ambiente utilizadas pelo Integration Gateway.

## 📋 Índice

- [Configuração de Banco de Dados](#configuração-de-banco-de-dados)
- [Cache e Armazenamento](#cache-e-armazenamento)
- [Autenticação e Autorização](#autenticação-e-autorização)
- [Configuração de Providers](#configuração-de-providers)
- [Configuração do Gateway](#configuração-do-gateway)
- [Logging e Monitoramento](#logging-e-monitoramento)
- [Configuração de Segurança](#configuração-de-segurança)
- [Feature Flags](#feature-flags)
- [Configuração Docker](#configuração-docker)

## 🗄️ Configuração de Banco de Dados

### PostgreSQL

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `POSTGRES_CONNECTION_STRING` | String de conexão completa do PostgreSQL | - | ✅ |
| `POSTGRES_HOST` | Host do PostgreSQL | `localhost` | ❌ |
| `POSTGRES_DB` | Nome do banco de dados | `integration_gateway` | ❌ |
| `POSTGRES_USER` | Usuário do PostgreSQL | `postgres` | ❌ |
| `POSTGRES_PASSWORD` | Senha do PostgreSQL | - | ✅ |
| `POSTGRES_PORT` | Porta do PostgreSQL | `5432` | ❌ |

**Exemplo:**
```bash
POSTGRES_CONNECTION_STRING=Host=localhost;Database=integration_gateway;Username=postgres;Password=mypassword;Port=5432
```

## 🚀 Cache e Armazenamento

### Redis

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `REDIS_CONNECTION_STRING` | String de conexão do Redis | `localhost:6379` | ❌ |
| `REDIS_HOST` | Host do Redis | `localhost` | ❌ |
| `REDIS_PORT` | Porta do Redis | `6379` | ❌ |
| `REDIS_PASSWORD` | Senha do Redis | - | ❌ |
| `REDIS_DATABASE` | Número do database Redis | `0` | ❌ |

**Exemplo:**
```bash
REDIS_CONNECTION_STRING=localhost:6379,password=mypassword,abortConnect=false
```

## 🔐 Autenticação e Autorização

### JWT Configuration

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `JWT_AUTHORITY` | URL do servidor de autorização | - | ✅ |
| `JWT_AUDIENCE` | Audience do JWT | `integration-gateway-api` | ✅ |
| `JWT_ISSUER` | Issuer do JWT | - | ✅ |
| `JWT_SECRET_KEY` | Chave secreta para assinatura JWT | - | ✅ |

### OAuth2 Configuration

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `OAUTH2_CLIENT_ID` | Client ID OAuth2 | - | ❌ |
| `OAUTH2_CLIENT_SECRET` | Client Secret OAuth2 | - | ❌ |

**Exemplo:**
```bash
JWT_AUTHORITY=https://auth.mycompany.com
JWT_AUDIENCE=integration-gateway-api
JWT_SECRET_KEY=my-super-secret-key-32-characters-minimum
```

## 🔌 Configuração de Providers

### Payment Provider

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `PAYMENT_PROVIDER_BASE_URL` | URL base do provider de pagamento | - | ✅ |
| `PAYMENT_PROVIDER_SANDBOX_URL` | URL sandbox do provider | - | ❌ |
| `PAYMENT_PROVIDER_CLIENT_ID` | Client ID do provider | - | ✅ |
| `PAYMENT_PROVIDER_CLIENT_SECRET` | Client Secret do provider | - | ✅ |
| `PAYMENT_PROVIDER_TOKEN_ENDPOINT` | Endpoint para obter token | - | ✅ |
| `PAYMENT_PROVIDER_API_KEY` | API Key do provider | - | ❌ |

### Anti-Fraud Provider

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `ANTIFRAUD_PROVIDER_BASE_URL` | URL base do provider antifraude | - | ✅ |
| `ANTIFRAUD_PROVIDER_SANDBOX_URL` | URL sandbox do provider | - | ❌ |
| `ANTIFRAUD_PROVIDER_CLIENT_ID` | Client ID do provider | - | ❌ |
| `ANTIFRAUD_PROVIDER_CLIENT_SECRET` | Client Secret do provider | - | ❌ |
| `ANTIFRAUD_PROVIDER_API_KEY` | API Key do provider | - | ✅ |

### Credit Bureau Provider

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `CREDIT_BUREAU_BASE_URL` | URL base do bureau de crédito | - | ✅ |
| `CREDIT_BUREAU_SANDBOX_URL` | URL sandbox do provider | - | ❌ |
| `CREDIT_BUREAU_CLIENT_ID` | Client ID do provider | - | ✅ |
| `CREDIT_BUREAU_CLIENT_SECRET` | Client Secret do provider | - | ✅ |
| `CREDIT_BUREAU_API_KEY` | API Key do provider | - | ❌ |

## ⚙️ Configuração do Gateway

### Application Settings

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `ASPNETCORE_ENVIRONMENT` | Ambiente da aplicação | `Development` | ❌ |
| `ASPNETCORE_URLS` | URLs de bind da aplicação | `http://+:5000` | ❌ |
| `GATEWAY_BASE_URL` | URL base do gateway | - | ❌ |

### Rate Limiting

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `RATE_LIMIT_REQUESTS_PER_MINUTE` | Limite de requests por minuto | `100` | ❌ |
| `RATE_LIMIT_REQUESTS_PER_HOUR` | Limite de requests por hora | `1000` | ❌ |
| `RATE_LIMIT_REQUESTS_PER_DAY` | Limite de requests por dia | `10000` | ❌ |

### Circuit Breaker

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `CIRCUIT_BREAKER_FAILURE_THRESHOLD` | Limite de falhas para abrir circuito | `5` | ❌ |
| `CIRCUIT_BREAKER_OPEN_TIMEOUT_MINUTES` | Tempo em minutos para tentar fechar | `1` | ❌ |
| `CIRCUIT_BREAKER_SAMPLING_DURATION_SECONDS` | Duração da amostragem em segundos | `60` | ❌ |

### Retry Policy

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `RETRY_MAX_ATTEMPTS` | Número máximo de tentativas | `3` | ❌ |
| `RETRY_INITIAL_DELAY_SECONDS` | Delay inicial em segundos | `1` | ❌ |
| `RETRY_MAX_DELAY_SECONDS` | Delay máximo em segundos | `30` | ❌ |
| `RETRY_BACKOFF_MULTIPLIER` | Multiplicador do backoff | `2.0` | ❌ |

## 📊 Logging e Monitoramento

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `LOG_LEVEL` | Nível de log | `Information` | ❌ |
| `LOG_FILE_PATH` | Caminho dos arquivos de log | `logs/integration-gateway-.txt` | ❌ |
| `LOG_CONSOLE_ENABLED` | Habilitar log no console | `true` | ❌ |
| `LOG_FILE_ENABLED` | Habilitar log em arquivo | `true` | ❌ |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Connection string do Application Insights | - | ❌ |
| `HEALTH_CHECK_TIMEOUT_SECONDS` | Timeout dos health checks | `30` | ❌ |
| `HEALTH_CHECK_INTERVAL_SECONDS` | Intervalo dos health checks | `60` | ❌ |

## 🔒 Configuração de Segurança

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `CORS_ALLOWED_ORIGINS` | Origins permitidas para CORS | - | ❌ |
| `CORS_ALLOWED_METHODS` | Métodos HTTP permitidos | `GET,POST,PUT,DELETE,OPTIONS` | ❌ |
| `CORS_ALLOWED_HEADERS` | Headers permitidos | `Content-Type,Authorization` | ❌ |
| `INTERNAL_API_KEY` | API Key para serviços internos | - | ❌ |
| `DATA_PROTECTION_KEY` | Chave para proteção de dados | - | ❌ |
| `ENCRYPTION_KEY` | Chave para criptografia | - | ❌ |

## 🚩 Feature Flags

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `SANDBOX_MODE_ENABLED` | Habilitar modo sandbox | `true` | ❌ |
| `AUDIT_LOGGING_ENABLED` | Habilitar logs de auditoria | `true` | ❌ |
| `METRICS_COLLECTION_ENABLED` | Habilitar coleta de métricas | `true` | ❌ |
| `DISTRIBUTED_TRACING_ENABLED` | Habilitar tracing distribuído | `false` | ❌ |
| `PAYMENT_PROVIDER_ENABLED` | Habilitar provider de pagamento | `true` | ❌ |
| `ANTIFRAUD_PROVIDER_ENABLED` | Habilitar provider antifraude | `true` | ❌ |
| `CREDIT_BUREAU_PROVIDER_ENABLED` | Habilitar bureau de crédito | `true` | ❌ |
| `SWAGGER_ENABLED` | Habilitar Swagger UI | `true` | ❌ |
| `DETAILED_ERRORS_ENABLED` | Habilitar erros detalhados | `true` | ❌ |
| `USE_MOCK_PROVIDERS` | Usar providers mock para testes | `false` | ❌ |

## 🐳 Configuração Docker

| Variável | Descrição | Padrão | Obrigatória |
|----------|-----------|---------|-------------|
| `DOCKER_NETWORK` | Nome da rede Docker | `integration-gateway-network` | ❌ |
| `POSTGRES_VOLUME` | Nome do volume PostgreSQL | `integration_gateway_postgres_data` | ❌ |
| `REDIS_VOLUME` | Nome do volume Redis | `integration_gateway_redis_data` | ❌ |
| `HEALTH_CHECK_URL` | URL para health check | `http://localhost:5000/health` | ❌ |
| `HEALTH_CHECK_INTERVAL` | Intervalo do health check | `30s` | ❌ |
| `HEALTH_CHECK_TIMEOUT` | Timeout do health check | `10s` | ❌ |
| `HEALTH_CHECK_RETRIES` | Tentativas do health check | `3` | ❌ |

## 🔧 Configuração por Ambiente

### Development
```bash
ASPNETCORE_ENVIRONMENT=Development
SWAGGER_ENABLED=true
DETAILED_ERRORS_ENABLED=true
USE_MOCK_PROVIDERS=true
SANDBOX_MODE_ENABLED=true
LOG_LEVEL=Debug
```

### Staging
```bash
ASPNETCORE_ENVIRONMENT=Staging
SWAGGER_ENABLED=true
DETAILED_ERRORS_ENABLED=false
USE_MOCK_PROVIDERS=false
SANDBOX_MODE_ENABLED=true
LOG_LEVEL=Information
```

### Production
```bash
ASPNETCORE_ENVIRONMENT=Production
SWAGGER_ENABLED=false
DETAILED_ERRORS_ENABLED=false
USE_MOCK_PROVIDERS=false
SANDBOX_MODE_ENABLED=false
LOG_LEVEL=Information
```

## 📝 Notas Importantes

1. **Segurança**: Nunca commite arquivos `.env` com credenciais reais no controle de versão.

2. **Validação**: O sistema valida as variáveis obrigatórias na inicialização.

3. **Precedência**: As variáveis de ambiente têm precedência sobre os valores do `appsettings.json`.

4. **Formato**: Use aspas duplas para valores que contenham espaços ou caracteres especiais.

5. **Booleanos**: Use `true`/`false` (case-insensitive) para valores booleanos.

6. **Timeouts**: Valores de timeout podem ser especificados em formato TimeSpan (`HH:mm:ss`) ou em segundos.

## 🆘 Troubleshooting

### Problemas Comuns

**Erro de conexão com PostgreSQL:**
- Verifique se `POSTGRES_CONNECTION_STRING` está correta
- Confirme se o PostgreSQL está rodando na porta especificada
- Teste a conexão manualmente

**Erro de conexão com Redis:**
- Verifique `REDIS_CONNECTION_STRING`
- Confirme se o Redis está acessível
- Teste com `redis-cli ping`

**Problemas de autenticação:**
- Verifique `JWT_AUTHORITY` e `JWT_AUDIENCE`
- Confirme se o servidor de autorização está acessível
- Valide o formato do token JWT

**Providers não funcionando:**
- Verifique as credenciais dos providers
- Confirme se as URLs estão corretas
- Teste os endpoints manualmente