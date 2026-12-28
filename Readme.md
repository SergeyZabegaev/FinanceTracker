# FinanceTracker

Веб-приложение для учёта личных доходов и расходов: многопользовательский режим, категории, бюджеты, сбережения и цели, регулярные транзакции, теги, фильтры и поиск, аналитический дашборд, «Движение средств», импорт/экспорт CSV, тёмная тема.

**Стек:** ASP.NET Core MVC (.NET 8) · Entity Framework Core 8 · SQLite · ASP.NET Core Identity · Bootstrap 5 · Chart.js · Docker · Nginx

---

## Содержание

1. [О продукте](#о-продукте)
2. [Технологии](#технологии)
3. [Архитектура](#архитектура)
4. [Модель данных](#модель-данных)
5. [Функционал](#функционал)
6. [Сервисы](#сервисы)
7. [Руководство пользователя](#руководство-пользователя)
8. [Запуск локально](#запуск-локально)
9. [Деплой на сервер (Docker + Nginx)](#деплой-на-сервер-docker--nginx)
10. [Безопасность](#безопасность)
11. [Возможные направления развития](#возможные-направления-развития)

---

## О продукте

**FinanceTracker** — веб-приложение для ведения личного/семейного бюджета. Позволяет:

- фиксировать доходы, расходы и **переводы между счетами** (основной ↔ сберегательный);
- управлять **категориями** (свои + системные, фильтрация по типу, уникальность названий);
- задавать **бюджеты** на месяц по расходным категориям и следить за прогрессом;
- вести **сбережения** (отдельный счёт), ставить **цели накоплений**;
- настраивать **регулярные транзакции** (шаблоны с периодичностью, фоновая служба);
- помечать операции **тегами** (many-to-many, создание/переименование/удаление «на лету»);
- **фильтровать и искать** операции (даты, тип, тег, поиск по описанию, категория, сумма от/до), сохранять **сохранённые фильтры**;
- смотреть **аналитику**: KPI-карточки (доход, расход, баланс, норма сбережений), графики (динамика, структура расходов, топ-5 категорий), сравнение с прошлым периодом;
- смотреть **«Движение средств»** — общий поток доходов/расходов по месяцам/дням/за несколько лет;
- **импортировать** выписки из CSV (CsvHelper, детекция кодировки, дедупликация, отчёт о пропущенных) и **экспортировать** в CSV;
- работать в **тёмной теме** (переключатель, сохранение в localStorage);
- многопользовательский режим: изоляция данных по `UserId`.

Приложение развёрнуто в Docker (Nginx + приложение) на виртуальной машине Yandex Cloud.

---

## Технологии

### Backend
| Технология | Назначение |
|---|---|
| **C# / .NET 8** | Язык и платформа |
| **ASP.NET Core MVC** | Веб-фреймворк |
| **Entity Framework Core 8** | ORM, миграции, LINQ |
| **SQLite** | Файловая СУБД |
| **ASP.NET Core Identity** | Регистрация, вход, роли, куки |
| **EF Core Migrations** | Версионирование схемы БД |
| **BackgroundService** | Фоновая служба регулярных транзакций |
| **CsvHelper** | Парсинг CSV при импорте |
| **System.Text.Encoding.CodePages** | Детекция кодировки (UTF-8 / Windows-1251) |

### Frontend
| Технология | Назначение |
|---|---|
| **Razor Views (.cshtml)** | Серверный рендеринг |
| **Bootstrap 5.3** | Вёрстка, компоненты, тёмная тема (`data-bs-theme`) |
| **Chart.js 4** | Графики (line, bar, doughnut) |
| **JavaScript (fetch)** | AJAX-запросы (дашборд, движение средств, теги, сохранённые фильтры, тема) |

### Инфраструктура
| Технология | Назначение |
|---|---|
| **Docker / Docker Compose** | Контейнеризация (app + nginx) |
| **Nginx** | Обратный прокси |
| **Yandex Cloud** | Виртуальная машина Ubuntu |
| **Git / GitHub** | Версионирование и деплой |

---

## Архитектура

MVC + ViewModel + сервисный слой:

```
FinanceTracker/
├── Controllers/          — Transactions, Categories, Budgets, Dashboard, Savings,
│                           Goals, Recurring, Tags, SavedFilters, CashFlow, Import, Home
├── Models/               — ApplicationUser, Transaction, Category, Budget, SavingsGoal,
│                           RecurringTransaction, Tag, TransactionTag, SavedFilter, enums
├── ViewModels/           — TransactionsIndexViewModel, BudgetsIndexViewModel,
│                           SavingsIndexViewModel, DashboardIndexViewModel, CashFlowIndexViewModel, ImportViewModel
├── Services/             — TransactionQueryService, TransactionService, TransferService,
│                           CsvExportService, CsvImportService, RecurringTransactionsWorker
├── Data/                 — ApplicationDbContext
├── Views/                — Razor-представления
├── Migrations/           — миграции EF Core
├── wwwroot/              — статика (CSS, JS, Bootstrap, Chart.js)
├── Dockerfile
├── docker-compose.yml
├── nginx.conf
└── Program.cs
```

**Ключевые решения:**
- **ViewModels** вместо ViewBag (строгая типизация).
- **Сервисы**: `TransactionQueryService` (фильтрация/итоги/пагинация), `TransactionService` (CRUD + теги), `TransferService` (QuickTransfer), `CsvExportService`, `CsvImportService`, `RecurringTransactionsWorker`.
- **EF Core Migrations** + `db.Database.Migrate()` при старте.
- **SQLite-особенности**: суммы `decimal` считаются в памяти (SQLite не умеет `SUM(decimal)`); поиск по описанию (кириллица) — в памяти (SQLite `LIKE`/`LOWER` плохо работает с кириллицей).
- **Фоновая служба** `RecurringTransactionsWorker` (раз в сутки + при старте): создаёт транзакции по шаблонам, обрабатывает пропущенные даты, сдвигает `NextDate` (учёт конца месяца и 29 февраля), кап 100 на «догоняемые», `SemaphoreSlim` от параллельного запуска.
- **Тёмная тема** через Bootstrap 5.3 `data-bs-theme` + `localStorage`.
- **Forwarded Headers** для работы за Nginx.

---

## Модель данных

| Сущность | Назначение | Ключевые поля |
|---|---|---|
| **ApplicationUser** | Пользователь (Identity) | `Id`, `UserName`, `Email`, `PasswordHash` |
| **Transaction** | Операция | `Id`, `Amount`, `Date`, `Type` (Income/Expense/Transfer), `CategoryId` (nullable), `Description`, `TransferDirection`, `UserId`, `RecurringTransactionId`, `ImportBatchId`, `ImportRowHash` |
| **Category** | Категория | `Id`, `Name`, `Type`, `IsSystem`, `UserId` |
| **Budget** | Месячный лимит по категории | `Id`, `CategoryId`, `MonthlyLimit`, `Year`, `Month`, `UserId` |
| **SavingsGoal** | Цель накоплений | `Id`, `Name`, `TargetAmount`, `Deadline`, `Description`, `UserId` |
| **RecurringTransaction** | Шаблон регулярной операции | `Id`, `Amount`, `Type`, `CategoryId`, `Description`, `Recurrence`, `DayOfPeriod`, `StartDate`, `EndDate`, `NextDate`, `IsActive`, `UserId` |
| **Tag** | Тег | `Id`, `Name`, `UserId` |
| **TransactionTag** | Связь many-to-many Transaction ↔ Tag | `TransactionId`, `TagId` (составной PK) |
| **SavedFilter** | Сохранённый набор фильтров | `Id`, `Name`, `UserId`, `StartDate`, `EndDate`, `TypeFilter`, `TagFilter`, `Search`, `CategoryFilter`, `MinAmount`, `MaxAmount`, `PageSize` |

**Ограничения:**
- Уникальный индекс `Budget (UserId, CategoryId, Year, Month)`.
- `Transaction.CategoryId` nullable (для переводов категория не нужна).
- Системные категории (`IsSystem = true`, `UserId = null`) видны всем, защищены от удаления.
- Уникальность названий категорий/тегов/сохранённых фильтров — проверка в памяти (без учёта регистра).
- `TransactionTag` — составной PK `(TransactionId, TagId)`.

---

## Функционал

### 1. Операции (`/Transactions`)
- CRUD операций: доход, расход, перевод между счетами.
- Фильтры: даты, тип, тег, поиск по описанию, категория, сумма от/до.
- Пагинация (10/20/50/100), итоги за период (доходы, расходы, баланс, сбережения).
- **Теги**: создание/переименование/удаление «на лету» (inline, AJAX), выбор тегов у операции.
- **Сохранённые фильтры**: кнопка «💾 Сохранить», бейджи с именами (применение/удаление).
- **Панель месяцев**: кнопки `Янв…Дек` (активная — `btn-primary`), выбор года.
- **Карточки** (Доходы/Расходы/Баланс/Сбережения) — интерактивные (клик → фильтр / страница), быстрые кнопки ⬆/⬇ на «Сбережениях» (модалка + `QuickTransfer`).
- **Экспорт CSV** (с учётом фильтров, колонка «Теги», BOM).
- **Импорт CSV** (см. ниже).

### 2. Категории (`/Categories`)
- CRUD, системные (IsSystem) + свои, фильтрация по типу, уникальность названий (без учёта регистра, включая системные), защита от удаления используемых.

### 3. Бюджеты (`/Budgets`)
- Месячные лимиты по расходным категориям, прогресс-бары (зелёный/жёлтый/красный), бейджи «Близко к лимиту» / «Перерасход!», сводка.

### 4. Сбережения (`/Savings`)
- Отдельный счёт, график накоплений (12 мес.), история переводов, **цели накоплений** (прогресс-бар, дедлайн, «Достигнута!»).

### 5. Регулярные транзакции (`/Recurring`)
- Шаблоны (Daily/Weekly/Monthly/Yearly), фоновая служба, «Создать сейчас», пауза/возобновление, удаление.

### 6. Аналитика (`/Dashboard`)
- Фильтры: месяцы, «Год», select года, select расходной категории.
- KPI-карточки: Реальный доход, Расходы, Баланс, **Норма сбережений** (пороги `≤0` → danger, `<10` → warning, `≥10` → success; под процентом — «отложено/перерасход … ₽»).
- **Сравнение с прошлым периодом** (`↑/↓ %`) в KPI.
- Средний чек + количество операций.
- Графики: линейный (по дням при выборе месяца, по месяцам для года/12 мес.), donut (структура расходов), bar (топ-5 категорий).
- По умолчанию — текущий месяц (по дням).

### 7. Движение средств (`/CashFlow`)
- Отдельная страница, общий поток доходов/расходов (без категории).
- Фильтры: «Текущий год», «2/3/5 лет», «Диапазон лет» (с–по), select года, select месяца («Весь год» + 12 месяцев).
- График: линейный плавный с градиентной заливкой (при выборе месяца — по дням; иначе — по месяцам).
- Сводка: «Движение средств: +X ₽», «Доход X ₽ · Расход Y ₽».
- Tooltip с балансом.

### 8. Импорт CSV (`/Import`)
- Загрузка CSV, `CsvHelper`, детекция кодировки (UTF-8 / Windows-1251 / BOM), лимит 5 МБ.
- Предпросмотр с редактированием (дата, сумма, тип, описание, категория, включение).
- Дедупликация (`ImportRowHash` SHA-256 + `ImportBatchId`), один запрос на дубликаты.
- Транзакция БД (всё или ничего), отчёт о пропущенных строках.

### 9. Тёмная тема
- Кнопка 🌙/☀️ в навбаре, `data-bs-theme`, сохранение в `localStorage`, автоопределение системной темы.

### 10. Главная страница
- Герой-секция, карточки разделов (Транзакции, Категории, Аналитика, Бюджеты, Отчеты, Сбережения).

---

## Сервисы

| Сервис | Ответственность |
|---|---|
| `TransactionQueryService` | Фильтрация, итоги, пагинация, `TransactionsIndexViewModel`, `BuildBaseQuery` (общий для Index/ExportCsv) |
| `TransactionService` | Создание/редактирование/удаление транзакции + привязка тегов |
| `TransferService` | `QuickTransfer` (пополнение/снятие сбережений, проверка достаточности) |
| `CsvExportService` | Формирование CSV (BOM, экранирование, теги) |
| `CsvImportService` | Декодирование (UTF-8/1251/BOM), парсинг CSV (`CsvHelper`) |
| `RecurringTransactionsWorker` | `BackgroundService`: генерация регулярных транзакций |

---

## Руководство пользователя

1. **Регистрация/вход** — `/Identity/Account/Register`, `/Login`.
2. **Транзакции** — `/Transactions`: добавление, фильтры, поиск, теги, сохранённые фильтры, экспорт/импорт CSV.
3. **Категории** — `/Categories`: свои + системные, редактирование/удаление.
4. **Бюджеты** — `/Budgets`: лимиты на месяц, прогресс.
5. **Сбережения** — `/Savings`: переводы, цели, график.
6. **Регулярные** — `/Recurring`: шаблоны, «Создать сейчас».
7. **Аналитика** — `/Dashboard`: KPI, графики, сравнение с прошлым.
8. **Движение средств** — `/CashFlow`: общий поток, периоды (N лет, диапазон, месяц).
9. **Импорт CSV** — `/Import`: загрузка, предпросмотр, импорт.
10. **Тёмная тема** — кнопка в навбаре.

---

## Запуск локально

```bash
git clone https://github.com/SergeyZabegaev/FinanceTracker.git
cd FinanceTracker
dotnet restore
dotnet ef database update   # или просто запустить — Program.cs применит миграции
dotnet run
```

Откройте `https://localhost:xxxx`. Локально используется `appsettings.Development.json` (`Data Source=financetracker.db`).

---

## Деплой на сервер (Docker + Nginx)

Структура (в корне): `Dockerfile`, `docker-compose.yml`, `nginx.conf`, `.dockerignore`.

`Dockerfile` (multi-stage): сборка `mcr.microsoft.com/dotnet/sdk:8.0`, запуск `mcr.microsoft.com/dotnet/aspnet:8.0`, `ASPNETCORE_URLS=http://+:8080`, `ENTRYPOINT ["dotnet", "FinanceTracker.dll"]`.

`docker-compose.yml`: сервисы `web` (build ., expose 8080, volume `./data:/app/data`) и `nginx` (ports 80/443, volume `./nginx.conf:/etc/nginx/nginx.conf`, depends_on web).

`nginx.conf`: `proxy_pass http://web:8080;`, `X-Forwarded-For`, `X-Forwarded-Proto`.

`appsettings.json`: `Data Source=/app/data/financetracker.db`; `appsettings.Development.json`: `Data Source=financetracker.db`.

`Program.cs`: `UseForwardedHeaders` (первым), `db.Database.Migrate()`.

Запуск на сервере:
```bash
git clone https://github.com/SergeyZabegaev/FinanceTracker.git
cd FinanceTracker
sudo docker compose up -d --build
```
Проверка: `sudo docker compose ps`, `sudo docker compose logs web --tail=50`.

> Если порт 80 занят системным Nginx — `sudo systemctl stop nginx && sudo systemctl disable nginx`.

---

## Безопасность

- **ASP.NET Core Identity**: хеширование паролей (PBKDF2), куки (Data Protection), роли.
- **`[Authorize]`** на всех контроллерах с пользовательскими данными.
- **Изоляция по `UserId`**: все запросы фильтруются; проверка владельца при редактировании/удалении.
- **CSRF**: `[ValidateAntiForgeryToken]` на POST.
- **Защита системных категорий** (`IsSystem = true`) от удаления/редактирования.
- **Импорт CSV**: лимит 5 МБ, детекция кодировки, дедупликация, транзакция БД.
- **Forwarded Headers** для корректной работы за прокси.
- **Тёмная тема**: `data-bs-theme` + localStorage.

---

## Возможные направления развития

- Перенос на **PostgreSQL** (ILIKE + pg_trgm для поиска, `SUM(decimal)` в SQL).
- **Сканирование чеков** (QR + API ФНС / proverkacheka.com).
- **Автокатегоризация** по правилам (подстрока → категория).
- **Тепловая карта** расходов по дням, **сравнение бюджетов** (план/факт).
- **Мультивалютность**, **общие кошельки**, **налоговые метки**.
- **xUnit-тесты** на сервисы.
- **HTTPS** (Let's Encrypt) + домен.
- **CI/CD** (GitHub Actions).
- **Смена визуальной стилистики** (Bootstrap-шаблон / Tailwind / Blazor).

---

## Лицензия

Учебный проект. Свободно используется в образовательных целях.