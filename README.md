# API Gateway с агрегацией данных (Backend for Frontend)

Полнофункциональный API Gateway (BFF), который объединяет данные из нескольких микросервисов и предоставляет клиентам единое REST API с поддержкой агрегации ответов, кэширования данных и маршрутизации запросов.

## Описание проекта

Проект реализует архитектуру микросервисов с API Gateway в качестве единой точки входа. Gateway объединяет данные из трех независимых микросервисов (User, Order, Product) и предоставляет клиентам агрегированный REST API с дополнительной поддержкой GraphQL.

## Архитектура системы

```
┌─────────────┐
│   Client    │
└──────┬──────┘
       │
       ▼
┌─────────────────────────────────────┐
│         API Gateway (BFF) : 5000    │
│  - Profile Aggregation Service      │
│  - Redis caching (30s)              │
│  - Retry & Fallback (Polly)         │
│  - Ocelot Gateway                   │
│  - GraphQL (HotChocolate)           │
└──────┬──────────────────────────────┘
       │
       ├──────────────┬──────────────┐
       ▼              ▼              ▼
┌──────────┐  ┌──────────┐  ┌──────────┐
│  User    │  │  Order   │  │ Product  │
│ Service  │  │ Service  │  │ Service  │
│  :5001   │  │  :5002   │  │  :5003   │
└──────────┘  └──────────┘  └──────────┘
```


## Функциональные возможности

### Основные функции

- **REST API с агрегацией данных**: `GET /api/profile/{userId}` - объединяет данные из трех микросервисов
- **Кэширование (Redis)**: Время жизни 30 секунд, ключ `profile:{userId}`
- **Retry и Fallback**: 3 попытки с экспоненциальной задержкой, fallback при недоступности сервисов
- **Rate Limiting**: 100 запросов в минуту на пользователя/IP
- **JWT Авторизация**: Эндпоинт `/api/auth/login` для получения токена
- **GraphQL**: Поддержка через HotChocolate (`/graphql`)
- **Circuit Breaker**: Открывается после 5 последовательных ошибок, остается открытым 30 секунд
- **gRPC**: Опциональный транспорт для внутренних вызовов

## Быстрый старт

### Развертывание через Docker Compose

```bash
# Клонирование репозитория
git clone https://github.com/1vanRybin/store_microservice_api
cd store_microservice_api

# Запуск всех сервисов
docker-compose up -d

# Проверка статуса
docker-compose ps

# Проверка доступности
curl http://localhost:5000/health
```

Команда запустит:
- 3 PostgreSQL базы данных (для каждого микросервиса)
- Redis для кэширования
- RabbitMQ для обмена сообщениями
- Prometheus для мониторинга
- Grafana для визуализации
- 4 микросервиса (User, Order, Product, API Gateway)

## Использование API

### 1. Получение JWT токена

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username": "admin", "password": "password"}'
```

### 2. Получение профиля пользователя (агрегация данных)

```bash
curl -X GET http://localhost:5000/api/profile/1 \
  -H "Authorization: Bearer YOUR_TOKEN_HERE"
```

**Особенности:**
- Данные кэшируются на 30 секунд
- Объединяет данные из трех микросервисов
- Обогащает заказы информацией о товарах

### 3. GraphQL запросы

**Эндпоинт**: `POST /graphql`

```bash
curl -X POST http://localhost:5000/graphql \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN_HERE" \
  -d '{
    "query": "query { getProfile(userId: 1) { user { id name email } orders { id productName quantity totalPrice } totalOrders totalSpent } }"
  }'
```

### 4. Прямые эндпоинты микросервисов (через Gateway)

Все запросы к микросервисам проходят через Gateway с применением rate limiting и circuit breaker.

**User Service:**
- `GET /api/users` - получить всех пользователей
- `GET /api/users/{id}` - получить пользователя

**Order Service:**
- `GET /api/orders/user/{userId}` - получить заказы пользователя
- `GET /api/orders/{id}` - получить заказ
- `POST /api/orders` - создать заказ

**Product Service:**
- `GET /api/products` - получить все товары
- `GET /api/products/{id}` - получить товар
- `GET /api/products/batch?ids=1&ids=2` - получить товары по списку ID

## Конфигурация

### API Gateway

**Файл**: `ApiGateway/ApiGateway.API/appsettings.json`

```json
{
  "ConnectionStrings": {
    "Redis": "redis:6379"
  },
  "Services": {
    "UserService": "http://userservice:80",
    "OrderService": "http://orderservice:80",
    "ProductService": "http://productservice:80"
  },
  "Jwt": {
    "Key": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "ApiGateway",
    "Audience": "ApiGateway"
  }
}
```

### Ocelot Configuration

**Файл**: `ApiGateway/ApiGateway.API/ocelot.json`

- **Rate Limiting**: 100 запросов в минуту
- **Circuit Breaker**: 5 ошибок → открытие на 30 секунд
- **Timeout**: 10 секунд

## Мониторинг

### Prometheus

**URL**: `http://localhost:9090`

Собирает метрики со всех сервисов: HTTP запросы, ошибки, производительность.

### Grafana

**URL**: `http://localhost:3000`  
**Логин**: `admin` / **Пароль**: `admin`

Prometheus уже настроен как источник данных.

### Health Checks и Метрики

```bash
# Health checks
curl http://localhost:5000/health

# Метрики
curl http://localhost:5000/metrics
```

## Детали реализации

### Кэширование
- **Реализация**: Redis через `IDistributedCache`
- **Стратегия**: Проверка кэша перед запросом, ключ `profile:{userId}`, TTL 30 секунд

### Retry Policy
- **Настройки**: 3 попытки с экспоненциальной задержкой
- **Обрабатывает**: Transient HTTP ошибки и ServiceUnavailable

### Circuit Breaker
- **Настройки**: Открывается после 5 последовательных ошибок, остается открытым 30 секунд

### Fallback Policy
- **Стратегия**: 
  - Order Service недоступен → пустой список заказов
  - Product Service недоступен → продолжает без деталей товаров
  - User Service недоступен → возвращает 404

### Rate Limiting
- **Настройки**: 100 запросов/минуту на пользователя/IP, HTTP 429 при превышении

## Технологии

### Основной стек
- **.NET 8** - основной фреймворк
- **ASP.NET Core** - веб-фреймворк
- **Entity Framework Core** - ORM
- **PostgreSQL 16** - база данных
- **Redis 7** - кэширование
- **RabbitMQ 3** - обмен сообщениями

### Gateway и устойчивость
- **Ocelot 23.1.0** - API Gateway
- **Polly 8.2.0** - retry, circuit breaker, fallback
- **HotChocolate 13.9.0** - GraphQL сервер
- **Grpc.Net.Client 2.59.0** - gRPC клиент

### Мониторинг и логирование
- **prometheus-net.AspNetCore 8.2.1** - экспорт метрик
- **Serilog.AspNetCore 8.0.0** - структурированное логирование


## Безопасность

- **JWT Токены**: HMAC SHA256, время жизни 1 час
- **Rate Limiting**: 100 запросов/минуту, HTTP 429 при превышении
- **Авторизация**: Все эндпоинты (кроме `/api/auth/login`) требуют Bearer токен
