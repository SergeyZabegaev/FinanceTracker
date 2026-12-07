# FinanceTracker

Веб-приложение для учёта личных доходов и расходов с многопользовательским режимом, бюджетированием, аналитическим дашбордом и экспортом данных.

**Стек:** ASP.NET Core MVC (.NET 8) · Entity Framework Core 8 · SQLite · ASP.NET Core Identity · Bootstrap 5 · Chart.js · Docker · Nginx

---

## Содержание

1. [О продукте](#о-продукте)
2. [Технологии](#технологии)
3. [Архитектура](#архитектура)
4. [Модель данных](#модель-данных)
5. [Что реализовано: Backend](#что-реализовано-backend)
6. [Что реализовано: Frontend](#что-реализовано-frontend)
7. [Руководство пользователя](#руководство-пользователя)
8. [Запуск локально](#запуск-локально)
9. [Деплой на сервер (Docker + Nginx)](#деплой-на-сервер-docker--nginx)
10. [Диаграммы](#диаграммы)
11. [Безопасность](#безопасность)
12. [Возможные направления развития](#возможные-направления-развития)

---

## О продукте

**FinanceTracker** — веб-приложение, которое помогает пользователю вести личный или семейный бюджет. Приложение позволяет:

- фиксировать доходы и расходы по категориям;
- фильтровать операции по датам и типу, просматривать итоги за период;
- задавать месячные лимиты (бюджеты) по категориям и видеть прогресс их выполнения;
- смотреть аналитику на дашборде: динамику по месяцам, структуру расходов, топ-5 категорий;
- выгружать операции в CSV для Excel;
- работать в многопользовательском режиме: каждый пользователь видит только свои данные.

Приложение развёрнуто на виртуальной машине в Yandex Cloud, доступно по доменному имени через Nginx в Docker-контейнере.

**Демо-доступ:** регистрация открыта на странице `/Identity/Account/Register`.

---

## Технологии

### Backend

| Технология | Назначение |
|---|---|
| **C# / .NET 8** | Язык и платформа |
| **ASP.NET Core MVC** | Веб-фреймворк: контроллеры, маршрутизация, представления |
| **Entity Framework Core 8** | ORM, миграции, LINQ-запросы |
| **SQLite** | Файловая СУБД (не требует отдельного сервера) |
| **ASP.NET Core Identity** | Регистрация, вход, хеширование паролей, куки, роли |
| **EF Core Migrations** | Версионирование схемы БД |
| **LINQ** | Фильтрация, группировка, агрегация |
| **System.Text.Encoding (BOM)** | Корректная кириллица в CSV для Excel |

### Frontend

| Технология | Назначение |
|---|---|
| **Razor Views (.cshtml)** | Серверный рендеринг HTML |
| **Bootstrap 5** | Адаптивная вёрстка, карточки, таблицы, прогресс-бары, навбар |
| **Chart.js 4** | Интерактивные графики на дашборде (line, doughnut, bar) |
| **JavaScript (fetch API)** | AJAX-запросы к JSON-эндпоинтам дашборда |
| **Bootstrap Icons / эмодзи** | Визуальные акценты в навигации |

### Инфраструктура

| Технология | Назначение |
|---|---|
| **Docker** | Упаковка приложения в контейнер |
| **Docker Compose** | Оркестрация двух контейнеров: приложение + Nginx |
| **Nginx** | Обратный прокси, приём HTTP-трафика на порту 80 |
| **Yandex Cloud** | Виртуальная машина Ubuntu 22.04 |
| **Git / GitHub** | Версионирование и доставка кода на сервер |

---

## Архитектура

Приложение построено по паттерну **MVC** с разделением на слои:

```
FinanceTracker/
├── Controllers/          — обработка HTTP-запросов
│   ├── TransactionsController.cs
│   ├── CategoriesController.cs
│   ├── BudgetsController.cs
│   └── DashboardController.cs
├── Models/               — доменные сущности
│   ├── ApplicationUser.cs
│   ├── Transaction.cs
│   ├── Category.cs
│   ├── Budget.cs
│   └── TransactionType.cs
├── ViewModels/           — модели представлений
│   ├── TransactionsIndexViewModel.cs
│   └── BudgetsIndexViewModel.cs
├── Data/
│   └── ApplicationDbContext.cs
├── Views/                — Razor-представления
│   ├── Transactions/
│   ├── Categories/
│   ├── Budgets/
│   ├── Dashboard/
│   └── Shared/
├── Migrations/           — миграции EF Core
├── wwwroot/              — статика (CSS, JS, Bootstrap)
├── Dockerfile
├── docker-compose.yml
├── nginx.conf
└── Program.cs
```

**Ключевые решения:**

- **ViewModels вместо ViewBag** — строгая типизация данных, передаваемых в представления.
- **EF Core Migrations** вместо `EnsureCreated()` — корректное версионирование схемы.
- **Серверная фильтрация по `UserId`** — изоляция данных на уровне запросов.
- **Агрегация в памяти для `decimal`** — обход ограничения SQLite (не поддерживает `SUM` по `decimal`): данные загружаются через `ToListAsync()`, суммы считаются в C#.
- **Уникальный индекс в БД** — защита от дублирования бюджетов на уровне схемы.
- **Forwarded Headers** — корректная работа за Nginx (реальный протокол и IP клиента).

---

## Модель данных

### Сущности

| Сущность | Назначение | Ключевые поля |
|---|---|---|
| **ApplicationUser** | Пользователь (наследует `IdentityUser`) | `Id`, `UserName`, `Email`, `PasswordHash` |
| **Transaction** | Финансовая операция | `Id`, `Amount`, `Date`, `Type`, `CategoryId`, `Description`, `UserId` |
| **Category** | Категория дохода/расхода | `Id`, `Name`, `Type`, `UserId` (null = системная) |
| **Budget** | Месячный лимит по категории | `Id`, `CategoryId`, `MonthlyLimit`, `Year`, `Month`, `UserId` |
| **TransactionType** | Enum: `Income` / `Expense` | — |

### Связи

```
ApplicationUser 1 ──── * Transaction
ApplicationUser 1 ──── * Category
ApplicationUser 1 ──── * Budget

Category 1 ──── * Transaction
Category 1 ──── * Budget

ApplicationUser * ──── * IdentityRole (через AspNetUserRoles)
```

### Ограничения

- **UNIQUE(UserId, CategoryId, Year, Month)** на `Budgets` — один бюджет на категорию в месяц для каждого пользователя.
- **ON DELETE RESTRICT** для `Transaction.CategoryId` — категорию нельзя удалить, если есть транзакции.
- **ON DELETE CASCADE** для `Budget.CategoryId` — при удалении категории её бюджеты удаляются.
- **Системные категории** (`UserId = null`) видны всем пользователям и защищены от удаления.

---

## Что реализовано: Backend

### 1. Управление операциями (`TransactionsController`)

- `Index` — список с фильтрами по датам и типу, пагинация (10/20/50/100), итоги за период (доходы, расходы, баланс).
- `Create` (GET/POST) — добавление операции с проверкой, что категория принадлежит пользователю или системная.
- `Edit` (GET/POST) — редактирование с проверкой владельца.
- `DeleteConfirmed` (POST) — удаление с проверкой владельца.
- `ExportCsv` — выгрузка в CSV с учётом фильтров, BOM для Excel, экранирование `;` и переводов строк в описании.

### 2. Управление категориями (`CategoriesController`)

- `Index` — список своих + системных категорий.
- `Create` (GET/POST) — создание категории с привязкой к `UserId`.
- `DeleteConfirmed` (POST) — удаление только своих категорий; системные защищены; при наличии транзакций/бюджетов удаление блокируется.

### 3. Бюджетирование (`BudgetsController`)

- `Index(year, month)` — список бюджетов на выбранный месяц с расчётом `Spent`, `Percent`, `IsOverBudget`, `ProgressClass`.
- `Create` (GET/POST) — создание бюджета только для расходной категории, проверка уникальности `(UserId, CategoryId, Year, Month)`.
- `Edit` (GET/POST) — редактирование с проверкой владельца и уникальности.
- `DeleteConfirmed` (POST) — удаление с проверкой владельца.

### 4. Аналитика (`DashboardController`)

- `Index` — страница дашборда.
- `GetMonthlyData` — JSON: доходы/расходы по 12 месяцам (непрерывный ряд, пустые месяцы = 0).
- `GetExpensesByCategory` — JSON: структура расходов по категориям.
- `GetTopExpenseCategories` — JSON: топ-5 категорий расходов.

### 5. Аутентификация и авторизация

- ASP.NET Core Identity: регистрация, вход, выход, хеширование паролей.
- `[Authorize]` на всех контроллерах, работающих с пользовательскими данными.
- Изоляция данных по `UserId` во всех запросах.
- Проверка владельца при редактировании/удалении (чужой `id` → `404`).
- Роль `Admin` создаётся при старте (задел на админ-панель).

### 6. Инфраструктура

- EF Core Migrations, `db.Database.Migrate()` при старте.
- `UseForwardedHeaders` для работы за Nginx.
- Dockerfile (multi-stage build) + `docker-compose.yml` (app + nginx).
- `nginx.conf` с проксированием на `web:8080`.

---

## Что реализовано: Frontend

### 1. Навигация и общий layout (`_Layout.cshtml`)

- Навбар с брендом «📊 FinanceTracker», ссылками на «💳 Финансы», «📂 Категории», «📈 Дашборд», «💰 Бюджеты».
- Блок пользователя справа: имя + «Выйти» (если залогинен) или «Регистрация» / «Вход».
- Адаптивное сворачивание в «бургер» на мобильных (Bootstrap navbar).

### 2. Страница операций (`Transactions/Index.cshtml`)

- Три карточки итогов: «Доходы за период» (зелёная), «Расходы за период» (красная), «Баланс за период» (синяя/жёлтая в зависимости от знака).
- Форма фильтрации: даты «с»/«по», тип (все/доходы/расходы), размер страницы, кнопка «Применить».
- Таблица операций: дата, тип (бейдж), категория, описание, сумма (с `+`/`-` и цветом), действия.
- Пагинация с сохранением фильтров в URL.
- Кнопка «📥 Экспорт в CSV» с передачей текущих фильтров.

### 3. Формы операций (`Create.cshtml`, `Edit.cshtml`)

- Валидация на клиенте (`_ValidationScriptsPartial`).
- Динамическая фильтрация категорий по выбранному типу (JavaScript: скрывает `option` с неподходящим `data-type`).
- Поля: тип, категория, сумма, дата, описание.

### 4. Страница категорий (`Categories/Index.cshtml`)

- Таблица: название, тип (бейдж), кнопка «Удалить».
- Сообщение об ошибке через `TempData["ErrorMessage"]`, если категорию нельзя удалить.

### 5. Страница бюджетов (`Budgets/Index.cshtml`)

- Переключатель месяца/года.
- Сводка: «Общий лимит» и «Израсходовано».
- Карточки бюджетов: название категории, бейджи «Близко к лимиту» / «Перерасход!», прогресс-бар с цветовой индикацией (зелёный → жёлтый → красный), подпись «Осталось / Превышение».
- Кнопки «Изменить» / «Удалить».

### 6. Дашборд (`Dashboard/Index.cshtml`)

- **Линейный график** — доходы vs расходы по 12 месяцам (две линии с заливкой).
- **Donut** — структура расходов по категориям.
- **Bar** — топ-5 категорий расходов.
- Подсказки при наведении с суммами в рублях (`Intl.NumberFormat('ru-RU')`).
- Данные подгружаются через `fetch` к JSON-эндпоинтам.

### 7. Страницы Identity

- Стандартные Razor Pages из `Microsoft.AspNetCore.Identity.UI`: `/Identity/Account/Login`, `/Register`, `/Logout`, `/Manage` и др.
- Единый стиль с основным приложением (Bootstrap).

---

## Руководство пользователя

### Регистрация и вход

1. Откройте приложение по адресу (локально — `https://localhost:xxxx`, на сервере — `http://<IP>` или домен).
2. Нажмите **«Регистрация»** в правом верхнем углу.
3. Введите email и пароль (минимум 6 символов, хотя бы одна цифра).
4. После регистрации вы автоматически войдёте в систему.

### Добавление операции

1. Перейдите в **«💳 Финансы»**.
2. Нажмите **«+ Добавить операцию»**.
3. Выберите тип (доход/расход) — список категорий отфильтруется автоматически.
4. Укажите категорию, сумму, дату, описание (необязательно).
5. Нажмите **«Сохранить»**.

### Фильтрация и итоги

1. На странице «Финансы» задайте период («с»/«по») и тип.
2. Нажмите **«Применить»** — таблица и карточки итогов пересчитаются.
3. Переключайте страницы пагинации — фильтры сохраняются.

### Экспорт в CSV

1. На странице «Финансы» задайте нужные фильтры.
2. Нажмите **«📥 Экспорт в CSV»**.
3. Файл `transactions_YYYYMMDD_YYYYMMDD.csv` скачается и откроется в Excel с корректной кириллицей.

### Управление категориями

1. Перейдите в **«📂 Категории»**.
2. Нажмите **«+ Добавить категорию»**, укажите название и тип.
3. Для удаления нажмите **«Удалить»** — системные категории и используемые в операциях удалить нельзя (появится сообщение).

### Бюджеты

1. Перейдите в **«💰 Бюджеты»**.
2. Выберите месяц и год (или нажмите «Текущий месяц»).
3. Нажмите **«+ Добавить бюджет»**, выберите расходную категорию и лимит.
4. Прогресс-бар покажет, сколько израсходовано:
   - зелёный — до 80%,
   - жёлтый — 80–100%,
   - красный — перерасход + бейдж «Перерасход!».

### Дашборд

1. Перейдите в **«📈 Дашборд»**.
2. Изучите три графика: динамику по месяцам, структуру расходов, топ-5 категорий.
3. Наведите курсор на точки/сектора — появятся суммы в рублях.

### Выход

Нажмите **«Выйти»** в правом верхнем углу.

---

## Запуск локально

### Требования

- .NET 8 SDK
- Visual Studio 2022 (или VS Code + C# Dev Kit)

### Шаги

```bash
git clone https://github.com/SergeyZabegaev/FinanceTracker.git
cd FinanceTracker
dotnet restore
dotnet ef database update   # или просто запустить — Program.cs применит миграции
dotnet run
```

Откройте `https://localhost:xxxx` (порт указан в консоли).

> Локально используется строка подключения из `appsettings.Development.json` (`Data Source=financetracker.db`). Файл БД создаётся в корне проекта.

---

## Деплой на сервер (Docker + Nginx)

### Требования

- Виртуальная машина Ubuntu 22.04 (Yandex Cloud)
- Установленный Docker + Docker Compose
- Открытые порты 22, 80 (и 443, если настроен HTTPS)

### Структура для деплоя (в корне проекта)

```
FinanceTracker/
├── Dockerfile
├── docker-compose.yml
├── nginx.conf
├── .dockerignore
└── ... (исходники)
```

### `Dockerfile` (multi-stage)

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /source
COPY *.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FinanceTracker.dll"]
```

### `docker-compose.yml`

```yaml
services:
  web:
    build: .
    container_name: financetracker-app
    restart: always
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
    expose:
      - "8080"
    volumes:
      - ./data:/app/data

  nginx:
    image: nginx:latest
    container_name: financetracker-proxy
    restart: always
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx.conf:/etc/nginx/nginx.conf
    depends_on:
      - web
```

### `nginx.conf`

```nginx
events { worker_connections 1024; }

http {
    server {
        listen 80;
        server_name _;

        location / {
            proxy_pass http://web:8080;
            proxy_http_version 1.1;
            proxy_set_header Upgrade $http_upgrade;
            proxy_set_header Connection keep-alive;
            proxy_set_header Host $host;
            proxy_cache_bypass $http_upgrade;
            proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
            proxy_set_header X-Forwarded-Proto $scheme;
        }
    }
}
```

### `appsettings.json` (production)

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=/app/data/financetracker.db"
}
```

### `appsettings.Development.json` (локально)

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=financetracker.db"
}
```

### Запуск на сервере

```bash
git clone https://github.com/SergeyZabegaev/FinanceTracker.git
cd FinanceTracker
sudo docker compose up -d --build
```

Проверка:

```bash
sudo docker compose ps
sudo docker compose logs web --tail=50
```

Сайт доступен по `http://<публичный_IP>`.

> ⚠️ Если порт 80 занят системным Nginx — остановите его: `sudo systemctl stop nginx && sudo systemctl disable nginx`.

---

## Диаграммы

В репозитории (папка `docs/`) лежат PlantUML-исходники:

- `docs/class-diagram.puml` — диаграмма классов.
- `docs/use-case.puml` — диаграмма вариантов использования.
- `docs/er-diagram.puml` — ER-диаграмма базы данных.

Отрендерить можно на `https://www.plantuml.com/plantuml/uml/` или в VS Code (расширение PlantUML, `Alt+D`).

---

## Безопасность

- **Хеширование паролей** — ASP.NET Core Identity (PBKDF2).
- **CSRF-защита** — `[ValidateAntiForgeryToken]` на всех POST-методах.
- **Изоляция данных** — фильтрация по `UserId` во всех запросах; проверка владельца при редактировании/удалении.
- **Защита системных данных** — системные категории (`UserId = null`) нельзя удалить.
- **`[Authorize]`** на всех контроллерах, работающих с пользовательскими данными.
- **Forwarded Headers** — корректная работа за прокси (реальный протокол/IP).
- **BOM в CSV** — защита от «кракозябр» в Excel (не безопасность, но качество).

---

## Возможные направления развития

- Импорт банковских выписок из CSV.
- Регулярные транзакции (`BackgroundService`).
- Автокатегоризация по правилам (подстрока в описании → категория).
- Цели накоплений.
- Теги к транзакциям.
- Тёмная тема (Bootstrap 5 `data-bs-theme`).
- HTTPS через Let's Encrypt (certbot + Nginx).
- Юнит- и интеграционные тесты (xUnit).
- Переход на PostgreSQL для production.
- CI/CD через GitHub Actions.

---

## Лицензия

Учебный проект. Свободно используется в образовательных целях.