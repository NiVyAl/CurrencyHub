# CurrencyHub

Набор микросервисов на .NET 8 с общей базой PostgreSQL. `DbMigrator` создает схему базы данных, `UserService.Api` отвечает за учетные записи, вход и избранные валюты, `FinanceService.Api` обновляет курсы ЦБ и возвращает курсы избранных валют пользователя, а `ApiGateway` перенаправляет запросы к обоим API. `UserService` и `FinanceService` используют общий `CurrencyHubDbContext` из проекта `CurrencyHub.Persistence` для работы с таблицами базы.

## Запуск всего стенда через Docker Compose

Из корня репозитория выполните:

```powershell
docker compose up --build
```

Compose поднимет PostgreSQL, дождется его готовности, выполнит миграцию и после ее успешного завершения запустит UserService и FinanceService, затем Gateway. API доступны через `http://localhost:5041`; PostgreSQL доступен на `localhost:5432` для DBeaver. По умолчанию для локальной разработки используются база `currencyhub`, пользователь `postgres` и пароль `dev-password`.

Остановить контейнеры можно командой `docker compose down`; данные базы сохраняются в Docker volume. Чтобы удалить и данные базы, используйте `docker compose down -v`. Пароль базы и ключ JWT можно задать переменными окружения `POSTGRES_PASSWORD` и `JWT_KEY` до запуска. Значения по умолчанию предназначены только для локальной разработки.

## Параметры локального запуска

Для запуска без Docker нужна база PostgreSQL `currencyhub`. Параметры подключения и ключ JWT для профилей отладки указаны в файлах `Properties/launchSettings.json`. Visual Studio передает их приложению автоматически при запуске соответствующего профиля. При запуске из PowerShell настройте переменные окружения в каждом окне терминала:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=currencyhub;Username=postgres;Password=<your-password>"
$env:Jwt__Key = "<at-least-32-character-shared-secret>"
```

Мигратор применяет непримененные EF Core Migrations. Если инструмент еще не установлен, установите его версии, совместимой с EF Core 8:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
```

Чтобы добавить изменение схемы, обновите модель в `CurrencyHub.Persistence/CurrencyHubDbContext.cs` и сущности, затем сгенерируйте миграцию:

```powershell
dotnet ef migrations add AddUserEmail --project DbMigrator/DbMigrator.csproj --startup-project DbMigrator/DbMigrator.csproj --context CurrencyHubDbContext --output-dir Migrations
```

Проверьте сгенерированный файл миграции, включите его в изменение и запустите мигратор:

```powershell
dotnet run --project DbMigrator/DbMigrator.csproj
```

При запуске через Docker Compose мигратор выполняется автоматически после готовности PostgreSQL и до старта API. Начальная EF-миграция безопасно создает таблицы на новой базе и принимает уже созданную старым SQL-мигратором схему.

Запустите сервисы в отдельных окнах терминала:

```powershell
dotnet run --project UserService.Api/UserService.Api.csproj
dotnet run --project FinanceService.Api/FinanceService.Api.csproj
dotnet run --project ApiGateway/ApiGateway.csproj
```

Локальные профили используют порты `5074` (пользователи), `5075` (финансы) и `5041` (шлюз). Адреса сервисов для шлюза настраиваются через `ReverseProxy:Clusters:users:Destinations:userService:Address` и соответствующий параметр кластера финансового сервиса.

Чтобы подключиться к локальной базе через DBeaver, выберите PostgreSQL и укажите сервер `localhost`, порт `5432`, базу `currencyhub`, пользователя `postgres` и пароль `dev-password`. Для SSL оставьте настройки по умолчанию. Эти учетные данные и ключ JWT предназначены только для разработки; не используйте их в production.

## API

Все запросы можно отправлять через `http://localhost:5041`.

- `POST /api/users/register` — регистрация; JSON: `{ "name": "alice", "password": "..." }`.
- `POST /api/users/login` — вход и получение токена доступа.
- `POST /api/users/logout` — выход; требует авторизации и отзывает текущий токен.
- `GET /api/users/me/favorites` — получение избранных валют; требует авторизации.
- `PUT /api/users/me/favorites/{currencyId}` и `DELETE /api/users/me/favorites/{currencyId}` — добавление и удаление валюты из избранного; требуют авторизации.
- `GET /api/currencies` — список валют с идентификаторами.
- `GET /api/currencies/favorites` — курсы избранных валют текущего пользователя; требует авторизации.

`FinanceService` загружает курсы из XML ЦБ при запуске, затем обновляет их каждые 24 часа. При ошибке обновления следующая попытка выполняется через пять минут. Интервал можно задать переменной `CurrencyUpdate__IntervalHours`, адрес источника — `Cbr__BaseUrl`.

В среде `Development` Swagger доступен по адресам `http://localhost:5074/swagger` (пользовательский сервис) и `http://localhost:5075/swagger` (финансовый сервис). Для защищенных запросов нажмите **Authorize** и укажите JWT, полученный при входе.

## Тесты

```powershell
dotnet test UserService.Tests/UserService.Tests.csproj
dotnet test FinanceService.Tests/FinanceService.Tests.csproj
```
