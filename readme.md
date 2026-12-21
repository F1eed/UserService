# UserService

Распределённая система на .NET 10 для управления профилями пользователей и ограничения частоты запросов к gRPC API. Лимит запросов в минуту (RPM) задаётся для каждого метода отдельно. При превышении лимита система временно блокирует доступ пользователя ко всем методам User API.

Например, если для чтения профиля задан лимит **20 RPM**, то 21-е событие за минуту приводит к блокировке на пять минут. Остальные пользователи продолжают работать с API.

## 🏗 Архитектура

Система состоит из трёх gRPC-сервисов и консольного генератора событий. В каждом сервисе обработка gRPC-вызовов, прикладная логика и доступ к данным разделены по слоям.

| Компонент | Назначение |
| --- | --- |
| [User API](src/service) | Управляет профилями в PostgreSQL, кэширует результаты чтения и проверяет блокировки в Redis. |
| [Rate Limiter Writer](src/writer) | Создаёт, читает, изменяет и удаляет правила в MongoDB. Уникальный индекс по маршруту исключает дублирование правил. |
| [Rate Limiter Reader](src/reader) | Загружает правила в память, обрабатывает события из Kafka и ведёт счётчики в Redis. |
| [User Requests Kafka Generator](src/UserRequestsKafkaGenerator) | Имитирует активность пользователей. Для каждого потока событий можно задать маршрут и частоту отправки. |

## 🚀 Технологии

- **Сервисы и API** — C#, .NET 10, ASP.NET Core, gRPC, Protocol Buffers, FluentValidation.
- **Хранение и кэширование** — PostgreSQL, Npgsql, FluentMigrator, MongoDB, Redis, IMemoryCache.
- **Обработка событий** — Apache Kafka, Confluent.Kafka, Lua-скрипты в Redis.
- **Инфраструктура и тестирование** — Docker Compose, GitHub Actions, k6.

## 🛠 Как работает система

### Управление профилями

User API поддерживает создание профиля, получение по ID, поиск по точному совпадению имени и фамилии, частичное обновление и удаление. При запуске сервис применяет миграции PostgreSQL через FluentMigrator.

Сервис кэширует отдельные профили и результаты поиска. При смене фамилии он обновляет профиль в памяти, удаляет его из сохранённой выборки по старой фамилии и добавляет в выборку по новой, если она есть в кэше.

### Ограничение частоты запросов

1. **Writer** сохраняет в MongoDB маршрут gRPC-метода и допустимое число запросов в минуту.
2. **Генератор** публикует в топик `RateLimiterTopic` события с полями `user_id` и `endpoint`.
3. **Reader** ищет правило по точному совпадению маршрута. Если правила нет, сервис пропускает событие.
4. **Lua-скрипт** в Redis атомарно проверяет и обновляет счётчик `rpm:{userId}:{route}`. Первое событие открывает минутное окно. При превышении лимита скрипт удаляет счётчик и создаёт ключ `ban:{userId}` на пять минут.
5. **Перехватчик User API** проверяет ключ блокировки перед вызовом метода. Пока ключ существует, сервис возвращает статус `ResourceExhausted`.

Длительность окна и блокировки задают параметры `Window` и `Ban` в разделе `RateLimitStatisticsOptions` [конфигурации Reader](src/reader/RateLimiter.Reader.Api/appsettings.Development.json).

> **Особенность учебного стенда.** События в Kafka отправляет отдельный генератор. Сами вызовы User API не увеличивают счётчик. Для проверки блокировки укажите один и тот же `user_id` в генераторе и в метаданных gRPC-запроса.

## 📖 gRPC API

Все три сервиса поддерживают **gRPC Reflection**. В профиле `http` к ним можно подключиться через Postman или grpcurl по HTTP/2 без TLS.

| Сервис | Адрес | Контракт |
| --- | --- | --- |
| `users.UserService` | `localhost:5104` | [users.proto](src/service/Presentation/UserService.Presentation.Grpc/Protos/users.proto) |
| `writer.Writer` | `localhost:5218` | [writer.proto](src/writer/RateLimiter.Writer.Presentation.Grpc/Protos/writer.proto) |
| `reader.Reader` | `localhost:5213` | [reader.proto](src/reader/RateLimiter.Reader.Presentation.Grpc/Protos/reader.proto) |

В метаданных User API передавайте `user_id` — положительное целое число, которое идентифицирует вызывающего пользователя. Поле `id` в теле запроса указывает на целевой профиль. Если `user_id` отсутствует или некорректен, сервис возвращает `Unauthenticated`.

Используйте только тестовые данные. В учебной версии клиент сам указывает `user_id`, а пароли сохраняются в PostgreSQL в открытом виде.

## ⚙️ Локальный запуск

Понадобятся .NET 10 SDK и Docker Compose. Выполняйте команды из корня репозитория. Для примера с ограничением запросов также понадобится k6.

**1. Запустите инфраструктуру и соберите решение.**

```bash
docker compose -f docker/compose.yaml up -d
dotnet build Itmo.HighLoad.slnx
```

[Docker Compose](docker/compose.yaml) запускает PostgreSQL, MongoDB, Redis, Kafka и ZooKeeper. Дождитесь их готовности. Каждый процесс `dotnet run` запускайте в отдельном терминале.

**2. Запустите User API и Writer.**

```bash
dotnet run --project src/service/UserService.UserApi --launch-profile http
dotnet run --project src/writer/Writer.Api --launch-profile http
```

**3. Установите лимит в 20 RPM для `GetUserController`, затем запустите Reader.**

```bash
k6 run tests/k6-rate-limit-setup.js
dotnet run --project src/reader/RateLimiter.Reader.Api --launch-profile http
```

Reader загружает правила при старте. В локальном Compose MongoDB работает без набора реплик, поэтому после изменения правил перезапустите Reader. При использовании MongoDB Change Streams сервис отслеживает только обновления существующих правил.

**4. Запустите генератор событий.**

```bash
dotnet run --project src/UserRequestsKafkaGenerator
```

В консоли генератора создайте два потока для одного маршрута.

```text
add 900001 /users.UserService/GetUserController 120
add 900002 /users.UserService/GetUserController 12
```

Первый поток отправляет два события в секунду, второй — одно в пять секунд. Через 15 секунд проверьте оставшееся время блокировки в Redis.

```bash
docker compose -f docker/compose.yaml exec redis redis-cli TTL ban:900001
docker compose -f docker/compose.yaml exec redis redis-cli TTL ban:900002
```

Для `900001` ожидается положительное число секунд до снятия блокировки. Для `900002` Redis вернёт `-2` — ключ блокировки отсутствует. Чтобы остановить оба потока, введите `exit` в консоли генератора.
