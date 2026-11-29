# Task Manager — .NET Clean Architecture + Angular

![Tasks screen](docs/screenshot-tasks.png)

A small task manager: users register, sign in, and manage **their own** tasks (create, list, filter, edit, complete, delete).

| | |
|---|---|
| **Backend** | .NET 8 · ASP.NET Core Web API · Clean Architecture · CQRS with MediatR · FluentValidation · Unit of Work · EF Core 8 + SQL Server (migrations) · JWT auth |
| **Frontend** | Angular 20 · standalone components · signals · reactive forms · PrimeNG 20 (custom "Iris" theme on Aura) · Inter font · ngx-translate (English / Spanish) · light & dark mode |
| **Tests** | xUnit · FluentAssertions · NSubstitute · WebApplicationFactory · Jasmine/Karma · 268 unit and integration tests · 35 end-to-end cases, both documented in Word reports |
| **Demo login** | `demo@taskmanager.dev` / `Demo123!` (pre-filled on the login page) |
| **Plan** | [The plan this project was built from](https://claude.ai/artifact/XvVWhxfc53bx4gm91JFviM): requirements, architecture, data model, API, screens, test strategy and design decisions, written before the code |

---

## Repository layout

| Folder | What it holds |
|---|---|
| [backend/](backend) | `TaskManager.sln`: the four .NET projects in `src/`, their four test projects in `tests/` (plus a small project they share for the SQL Server test database), and `scripts/reset-demo-data.ps1` |
| [frontend/](frontend) | The Angular app and its unit tests |
| [docs/](docs) | The GenAI write-up ([GENAI.md](docs/GENAI.md)), the two Word test reports (unit and integration, and the 35 end-to-end cases), and the two screenshots of the app |

The code has no comments: names say what each type, method, field, file, table and column is for. Everything a comment would have explained is in this README.

**Contents:** [User story](#user-story) · [Run it](#run-it) · [Run the tests](#run-the-tests) · [Architecture](#architecture) · [Backend structure](#backend-structure) · [Data model](#data-model) · [Business rules](#business-rules-and-limits) · [API](#api) · [Errors](#errors) · [Configuration](#configuration) · [Frontend structure](#frontend-structure) · [Design decisions](#design-decisions) · [Troubleshooting](#troubleshooting) · [GenAI usage](#genai-usage)

---

## User story

> **As a** busy professional
> **I want to** keep a personal list of tasks with a status and an optional due date
> **So that** I can see at a glance what's open and what's overdue.

**Acceptance criteria**

1. I can register and sign in; my password is never stored in plain text.
2. I only ever see, edit or delete **my own** tasks.
3. A task needs a title (≤120 chars); description and due date are optional. It has a start date (today by default) that can't be after its due date.
4. A new due date can't be in the past, but an overdue task can still be edited or marked done.
5. Tasks follow a workflow: **To do → Start → In progress → Mark as done → Done**, and **Reopen** sends a Done task back to **In progress** (back to work; To do only means "not started yet"). No other moves are allowed. I can filter by status.
6. Overdue tasks (past due and not done) are highlighted.
7. I can **duplicate** a task: it opens the "new task" form filled in with its title and description, the start date set to today and the due date empty. I can change both dates, and nothing is saved until I click "Create task".

**Vocabulary.** Two groups, three statuses: **Open** = To do + In progress, **Closed** = Done. "Open" and "Closed" are derived; only the status is stored.

---

## Run it

**Prerequisites:** .NET 8 SDK, Node 20+, and a SQL Server instance (SQL Server Express or LocalDB is enough).

```bash
# 1. Local settings (once): the connection string and the signing key are not committed
cd backend/src/TaskManager.Api
cp appsettings.Development.example.json appsettings.Development.json
#    then edit it: your SQL Server instance, and any signing key of 32+ characters

# 2. API  →  http://localhost:5080/swagger
dotnet run

# 3. Frontend  →  http://localhost:4200
cd frontend
npm install
npm start
```

On start-up the API creates the `TaskManager` database if it doesn't exist, applies any pending EF Core migration, and inserts the demo data when the `Users` table is empty.

**Reset the demo data** at any time, with the API running or stopped. Run one of these from the repository root:

| Where | Command |
|---|---|
| PowerShell | `.\backend\scripts\reset-demo-data.ps1` |
| Command Prompt (cmd), or PowerShell when it answers "running scripts is disabled on this system" | `powershell -ExecutionPolicy Bypass -File backend\scripts\reset-demo-data.ps1` |
| Any terminal, without the script | `dotnet run --project backend/src/TaskManager.Api --launch-profile http -- --reset-demo-data` |

The script is only a shortcut for the third command. If the API is running, the script adds `--no-build` so it doesn't try to rebuild files the API has locked; add it yourself when you use the third command.

What it runs: the API starts with the `--reset-demo-data` argument, does the steps below and exits without listening for requests. There is no SQL file; EF Core sends the statements. Each indented line is called by the line above it:

```
reset-demo-data.ps1
└─ dotnet run --project TaskManager.Api -- --reset-demo-data
   └─ Program.cs
      ├─ 1. builds the app (services, settings)
      ├─ 2. sees the --reset-demo-data argument
      ├─ 3. not the Development environment?  → throws and stops
      ├─ 4. DatabaseInitializer.ResetDemoDataAsync
      │     ├─ 4.1 CreateOrUpgradeSchemaAsync     applies pending migrations
      │     ├─ 4.2 BeginTransactionAsync          opens the transaction
      │     ├─ 4.3 Tasks.ExecuteDeleteAsync       DELETE tasks, also the ones marked as deleted
      │     │                                     (their status history goes with them)
      │     ├─ 4.4 Users.ExecuteDeleteAsync       DELETE users
      │     ├─ 4.5 InsertDemoDataAsync
      │     │     ├─ CreateDemoUser × 2           User.Create + password hash
      │     │     ├─ CreateNamedDemoTasks         the 5 tasks written by hand
      │     │     ├─ DemoTaskHistoryGenerator.Generate
      │     │     │     ├─ GenerateCompletedHistory   300 done tasks over the last year
      │     │     │     ├─ GenerateOverdueBacklog       6 overdue tasks
      │     │     │     └─ GenerateUpcomingWork        22 tasks for the next 6 weeks
      │     │     │        each one: TaskItem.Create → ChangeStatus
      │     │     └─ SaveChangesAsync             INSERT users, tasks and status history
      │     └─ 4.6 CommitAsync                    all of it is kept, or none of it
      ├─ 5. logs "Demo data reset: ..."
      └─ 6. exits; no web server starts
```

The demo tasks are built with `TaskItem.Create` and `ChangeStatus`, the same methods the app uses, so they obey every business rule and get their status history rows. A first start on an empty database calls the same `InsertDemoDataAsync` (step 4.5); the reset adds the two deletes and the transaction around it.

Running it twice gives the same result as running it once. It only runs in the Development environment. After a reset, sign in again: the saved token belongs to a user that no longer exists.

**Change the schema** with a migration, from `backend`:

```bash
dotnet ef migrations add <WhatChanges> --project src/TaskManager.Infrastructure --startup-project src/TaskManager.Api --output-dir Persistence/Migrations
dotnet ef database update --project src/TaskManager.Infrastructure --startup-project src/TaskManager.Api
```

**Seeded data**

| User | Password | Notes |
|---|---|---|
| `demo@taskmanager.dev` | `Demo123!` | **332 tasks**: a year of completed history (≈300 done), open work for the next 6 weeks, 7 **overdue**. Includes the 4 named tasks used in the functional tests ("Prepare presentation" is overdue). Generated with a fixed random seed and a fixed number of tasks, so a reset on any date gives the same 332 tasks, with due dates relative to that day. |
| `jane@taskmanager.dev` | `Demo123!` | 1 private task — used to demo that users can't see each other's tasks |

![Sign-in screen](docs/screenshot-login.png)

## Run the tests

```bash
cd backend && dotnet test        # backend: domain, application, infrastructure, API integration
cd frontend && npm run test:ci  # frontend: headless Chrome
```

The Infrastructure and API tests run on SQL Server, the same engine as the app. They read the server from the same `appsettings.Development.json` the API uses (or from the `ConnectionStrings__TaskManagerDatabase` environment variable), so there is nothing else to configure. They never touch the app's database: each of the two test projects creates its own (`TaskManager_InfrastructureTests`, `TaskManager_ApiTests`) with the EF Core migrations, and deletes it when it finishes.

| Suite | Tests | What it covers |
|---|---|---|
| Domain | 55 | every invariant of `TaskItem` and `User`, each checked against its own exception type, and every exception against its error code: workflow transitions, start ≤ due, audit fields, status history, delete |
| Application | 56 | one test class per command or query handler, with the repositories and the Unit of Work mocked: each command saves once, a failed command saves nothing, queries never save, ownership violations, search text trimmed before it reaches the repository; every validator (titles, lengths, paging, search text, password policy); the validation step of the pipeline |
| Infrastructure | 43 | repositories and the Unit of Work on a real SQL Server test database, created with the migrations: nothing is stored until it saves, and a rejected change stores none of them; SQL paging, sort order, focus filters, search by text (title or description, any letter case, `%` `_` `[` taken as plain text), counts, start date column; status history rows; deleted tasks stay stored but hidden; the demo data reset can run repeatedly and creates the same number of tasks on any date |
| API | 43 | `WebApplicationFactory` integration: 401s (including a valid token for a user that no longer exists), validation errors listed per field, full CRUD, workflow (400 on illegal moves), dates, paging, search, summary, options, user isolation, localized messages |
| Angular | 71 | `TasksStore` (server paging, prefetch cache, filters, search text, card focus, API options, workflow), task form (duplicate pre-fill, saves as a new task), confirm service and drawer backdrop, date pipes, sounds and their switches (click on buttons and tabs, none when disabled; no keyboard sounds in passwords), options service, auth, guards, interceptors |

In VS Code, open the repository root; the **Testing** panel (C# Dev Kit) lists the four .NET projects with run and debug buttons.

[`docs/unit-and-integration-test-report.docx`](docs/unit-and-integration-test-report.docx) documents the last run of these five suites, **268 of 268 passing**: what each suite covers, the output of its run and the list of its tests with their results.

### Functional tests

[`docs/functional-test-report.docx`](docs/functional-test-report.docx) covers 35 end-to-end cases run in the real app against the 332-task demo data, **35 of 35 passing**. The report covers:
- sign-in and sign-up, skeleton loading, and summary cards checked against the API;
- **server paging with prefetch** (the network log proves page 2 needs no request), **5/10/20/50 rows per page**, and a **scrollable table with pinned headers**;
- filters, **search by title or description**, full CRUD (including **a task with no due date**), and the **status workflow** (only the next valid step per row: Start, Mark as done, Reopen to In progress);
- **start date after due date rejected**, edit without status, and the overdue rule;
- **Duplicate** (a pre-filled "new task" drawer: start today, due empty, nothing saved until Create) and **Esc cancels cleanly**;
- **MM/DD/YYYY dates**, **sound settings**, user isolation, Spanish, dark mode and the phone layout;
- a final check that the **browser console had no warnings or errors** during the whole run.

Each case explains **what** is tested, **why**, the **steps**, the **expected** and **actual** result, and has screenshots with numbered frames, arrows and notes.

---

## Architecture

```mermaid
flowchart LR
    UI[Angular frontend] -->|HTTP + JWT| API
    subgraph Backend
      API[Api<br/>controllers · auth · error handling] --> APP[Application<br/>commands · queries · validators]
      INF[Infrastructure<br/>EF Core · repositories · Unit of Work · JWT] --> APP
      APP --> DOM[Domain<br/>entities · business rules]
    end
    INF --> DB[(SQL Server)]
```

Dependencies point **inwards**. Domain has zero dependencies; Application depends only on Domain; Infrastructure *implements* Application's interfaces; Api wires everything up.

| Project | Responsibility | Key files |
|---|---|---|
| `Domain` | Entities + invariants (title rules, past-due rule, overdue logic, ownership) | `TaskItem.cs`, `User.cs` |
| `Application` | One handler per use case (CQRS with MediatR), their validators, ownership checks, DTOs; defines `IUnitOfWork`, `ITaskRepository`, `ITaskReadRepository`, `IUserRepository`, `IPasswordHasher`, `IAccessTokenIssuer` | `CreateTaskCommandHandler.cs`, `ListTasksQueryHandler.cs`, `ValidationBehavior.cs` |
| `Infrastructure` | EF Core `TaskManagerDbContext`, `UnitOfWork`, repositories, PBKDF2 hashing (ASP.NET Identity hasher), JWT creation, seeding | `TaskRepository.cs`, `JwtAccessTokenIssuer.cs`, `DatabaseInitializer.cs` |
| `Api` | Thin controllers that only send a command or a query, JWT bearer validation, ProblemDetails error mapping, Swagger, CORS | `TasksController.cs`, `ProblemDetailsExceptionHandler.cs`, `JwtBearerConfiguration.cs` |

### Backend structure

```
backend/src/
├── TaskManager.Domain/
│   ├── Entities/        BaseEntity (Id) → AuditableEntity (active flag, created / updated / deleted by and when)
│   │                    TaskItem (rules, workflow) · User · both auditable
│   │                    TaskStatusChange · TaskItemStatus
│   │                    TaskItemErrors · UserErrors (every rule message, written once)
│   └── Exceptions/      DomainException (abstract, with an error code) and one type per kind of broken rule:
│                        RequiredValue · ValueTooLong · InvalidFormat · InvalidStatus · InvalidStatusTransition
│                        DateInThePast · InvalidDateRange · EntityAlreadyDeleted
├── TaskManager.Application/
│   ├── Abstractions/    IUnitOfWork · IRepository<TEntity> · ITaskRepository (writes) · ITaskReadRepository (reads) · IUserRepository
│   │   │                IPasswordHasher · IAccessTokenIssuer
│   │   │                TaskListFilter (status, focus, search text) · TaskFocus · TaskPage · TaskStatusCounts · AccessToken
│   │   └── Messaging/   ICommand · IQuery · ICommandHandler · IQueryHandler (on top of MediatR)
│   ├── Behaviors/       ValidationBehavior (runs the validators before every handler)
│   ├── Tasks/
│   │   ├── Commands/    CreateTask · UpdateTask · ChangeTaskStatus · DeleteTask
│   │   │                ITaskDetails · TaskDetailsValidator<TCommand> (title and description rules, shared by create and update)
│   │   ├── Queries/     ListTasks · GetTask · GetTaskSummary · GetTaskListOptions
│   │   │                ITaskSearch · TaskSearchValidator<TQuery> · TaskSearchText (search rules, shared by the list and the summary)
│   │   └── TaskOwnership (loads a task or answers "not found" unless the caller owns it; used by every task handler)
│   ├── Auth/
│   │   ├── Commands/    RegisterUser · Login
│   │   └── Queries/     GetCurrentUser
│   ├── Dtos/            one request or response per file
│   ├── Mappings/        TaskItemMappings (entity → TaskDto, with allowed next statuses) · UserMappings
│   └── Common/          NotFound · Conflict · Validation · InvalidCredentials exceptions
│                        PasswordPolicy · TaskListPagingOptions
├── TaskManager.Infrastructure/
│   ├── Persistence/     TaskManagerDbContext · UnitOfWork · DatabaseInitializer (migrate, seed, reset) · DemoTaskHistoryGenerator
│   │                    Migrations/ (the schema, versioned)
│   ├── Repositories/    Repository<TEntity> (base: Add, read-only queries) · TaskRepository · UserRepository
│   │                    TaskReadRepository (paging, filters, counts in SQL)
│   └── Security/        IdentityPasswordHasher (PBKDF2) · JwtAccessTokenIssuer · JwtOptions
└── TaskManager.Api/
    ├── Controllers/     ApiControllerBase (sender, current user id) · AuthController · TasksController
    ├── Authentication/  JwtBearerConfiguration (token rules + "user still exists" check)
    ├── ErrorHandling/   ProblemDetailsExceptionHandler (exception → status code)
    ├── Filters/         SuccessMessageAttribute (X-Message header)
    ├── Resources/       SuccessMessages.resx · SuccessMessages.es.resx
    └── Program.cs       wiring: layers, auth, CORS, Swagger, localization, database start-up
```

Each use case has its own folder with its command or query, its handler and, when it takes input, its validator: for example `Tasks/Commands/CreateTask/` holds `CreateTaskCommand`, `CreateTaskCommandHandler` and `CreateTaskCommandValidator`.

### How a request is handled (CQRS, validation, Unit of Work)

```
POST /api/tasks
  → TasksController            builds a CreateTaskCommand with the user id from the token and sends it
  → ValidationBehavior         runs CreateTaskCommandValidator; errors → 400, one list per field
  → CreateTaskCommandHandler   TaskItem.Create (business rules) → ITaskRepository.Add
  → IUnitOfWork.SaveChanges    one save: everything the command changed, or nothing
```

- **Commands** change data (create, update, change status, delete, register). Their handlers load entities through `ITaskRepository`, call the entity's own methods and save once through `IUnitOfWork`.
- **Queries** only read (list, get, summary, options, current user). Their handlers use `ITaskReadRepository`, which never tracks changes, and they never save.
- **Validation** happens in three places, each with one job: FluentValidation validators check the request (required fields, lengths, ranges) before any handler runs; the entities keep the business rules (workflow, dates); the database keeps the guarantees (unique email, foreign keys).
- **Aligned in columns**: in consecutive lines of the same kind (assignments, constants, object initializers, switch arms, `key: value` pairs in TypeScript), the `=`, the `=>` and the values line up, so related lines read as a table. Only spaces are involved. An automatic formatter (Format Document, `dotnet format`, Prettier) would remove the alignment, so none runs on this code.
- **No repeated code**: entities share `BaseEntity` and `AuditableEntity`; repositories share `Repository<TEntity>`; create and update share one validator base; every task handler loads the task through `TaskOwnership`; each rule message is written once in `TaskItemErrors` / `UserErrors` and used by both the validator and the entity; the database hides deleted rows of **every** `AuditableEntity` and stores every status as text through one convention, so a new entity gets both without extra code.
- **SOLID**: a handler has one reason to change; a new use case adds files instead of editing a service; handlers depend on interfaces defined in `Application` and implemented in `Infrastructure`; readers and writers get separate, small repository interfaces.

Each layer registers its own services: `AddApplication()` (MediatR handlers, validators, the validation step) and `AddInfrastructure(configuration)`. The tests mirror the projects: `backend/tests/TaskManager.{Domain,Application,Infrastructure,Api}.Tests`. `TaskManager.TestSupport` holds what the last two share: creating and deleting a SQL Server test database.

### Data model

```mermaid
erDiagram
    Users ||--o{ Tasks : owns
    Tasks ||--o{ TaskStatusChanges : "is moved"
    Users {
        guid Id PK
        string Email "unique, max 256"
        string FullName "max 100"
        string PasswordHash "PBKDF2"
        bool IsActive
        guid CreatedBy
        datetime CreatedAtUtc
        guid UpdatedBy
        datetime UpdatedAtUtc
        guid DeletedBy "empty until deleted"
        datetime DeletedAtUtc "empty until deleted"
    }
    Tasks {
        guid Id PK
        guid UserId FK "cascade delete"
        string Title "required, max 120"
        string Description "optional, max 2000"
        string Status "Todo | InProgress | Done"
        date StartDate "defaults to today"
        date DueDate "optional"
        bool IsActive "false = deleted"
        guid CreatedBy
        datetime CreatedAtUtc
        guid UpdatedBy
        datetime UpdatedAtUtc
        guid DeletedBy "empty until deleted"
        datetime DeletedAtUtc "empty until deleted"
    }
    TaskStatusChanges {
        guid Id PK
        guid TaskId FK "cascade delete"
        string FromStatus "empty for the first row"
        string ToStatus
        guid ChangedBy
        datetime ChangedAtUtc
        bool IsCurrent "true on the latest row only"
    }
```

- **Audit columns:** both tables record who created and last changed each row and when, and who deleted it and when. Today a task is only ever changed by its owner, and a user registers themself, so the "by" columns hold that user's id.
- **Deleting is a soft delete:** the row stays, `IsActive` becomes false and `DeletedBy` / `DeletedAtUtc` are filled. A query filter in `TaskManagerDbContext` hides inactive rows from every list, count and lookup, so a deleted task answers 404 like one that never existed.
- **Status history:** creating a task adds its first row to `TaskStatusChanges` (To do), and every move through the workflow adds another (from, to, who, when), so the dates a task was created, started, finished or reopened are kept even though `Tasks.Status` only holds the current one. `IsCurrent` is true on the latest row and false on the earlier ones, so "the current status and since when" is one simple filter. A unique index allows only one current row per task.

- **Indexes:** a unique index on `Users.Email`; `Tasks(UserId, Status)` for the tabs and counts; `Tasks(UserId, DueDate)` for sorting and the overdue filter; `TaskStatusChanges(TaskId, ChangedAtUtc)` to read one task's history in order; a unique `TaskStatusChanges(TaskId)` where `IsCurrent` is true.
- `Status` is stored as text, so the database is readable without a lookup table.
- Emails are trimmed and lower-cased before they are stored or compared.

### Business rules and limits

| Rule | Where it lives |
|---|---|
| Title required, not blank, max 120 characters; description max 2000 | `CreateTaskCommandValidator` / `UpdateTaskCommandValidator`, enforced again in `TaskItem` (Domain), mirrored in the task form |
| Start date defaults to today and can't be after the due date | `TaskItem`, mirrored in the form |
| A new or changed due date can't be in the past; an unchanged past date is fine, so overdue tasks can still be edited and closed | `TaskItem` |
| Workflow: To do → In progress → Done, Done → In progress; nothing else. Each move is recorded with its date, and only the latest one is marked as current | `TaskItem.ChangeStatus` |
| Deleting marks the task inactive and records who and when; a task can't be deleted twice | `TaskItem.Delete` |
| Overdue = not Done and due before today; Open = not Done | Derived in `TaskItem` and in the SQL filters |
| Password: at least 8 characters, with a letter and a number | `RegisterUserCommandValidator` (Application), mirrored in the sign-up form |
| Full name required, max 100; email valid and unique (409 if taken) | `RegisterUserCommandValidator`, `User` (Domain) and `RegisterUserCommandHandler` |
| A user only reaches their own tasks (404 otherwise) | `TaskOwnership`, used by every task handler |
| Page ≥ 1; page size between 1 and the configured maximum (100) | `ListTasksQueryValidator` |

### API

| Method | Route | Auth | Success | Errors |
|---|---|---|---|---|
| POST | `/api/auth/register` | anonymous | 201 + token | 400, 409 |
| POST | `/api/auth/login` | anonymous | 200 + token | 401 |
| GET | `/api/auth/me` | **token** | 200 | 401 |
| GET | `/api/tasks?page=1&pageSize=10&status=Done&focus=Open&search=report` | **token** | 200 + `{ items, page, pageSize, totalCount, totalPages }` | 400 (page < 1, pageSize not 1–100, search over 100 characters), 401 |
| GET | `/api/tasks/options` | **token** | 200 + `{ pageSizes, defaultPageSize, maxPageSize, statuses, focuses }` | 401 |
| GET | `/api/tasks/summary?focus=Overdue&search=report` | **token** | 200 + `{ all, todo, inProgress, done, overdue }` | 400 (search over 100 characters), 401 |
| GET | `/api/tasks/{id}` | **token** | 200 | 401, 404 |
| POST | `/api/tasks` | **token** | 201 + Location | 400, 401 |
| PUT | `/api/tasks/{id}` (title, description, start, due; never the status) | **token** | 200 | 400, 401, 404 |
| POST | `/api/tasks/{id}/status` `{ "status": "InProgress" }` | **token** | 200 + task with `allowedTransitions` | 400 (move not allowed by the workflow), 401, 404 |
| DELETE | `/api/tasks/{id}` | **token** | 204 | 401, 404 |
| GET | `/health` | anonymous | 200 | — |

All errors are RFC 7807 `ProblemDetails` (see [Errors](#errors)).

### Errors

Every error is RFC 7807 `ProblemDetails`, produced in one place (`ProblemDetailsExceptionHandler`):

| Exception | Status | When |
|---|---|---|
| Any `DomainException` | 400 + `errors.request` + `code` | A business rule is broken. Each kind has its own exception and error code: `RequiredValueException` (`required_value`), `ValueTooLongException` (`value_too_long`), `InvalidFormatException` (`invalid_format`), `InvalidStatusException` (`invalid_status`), `InvalidStatusTransitionException` (`invalid_status_transition`, carries both statuses), `DateInThePastException` (`date_in_the_past`), `InvalidDateRangeException` (`invalid_date_range`), `EntityAlreadyDeletedException` (`already_deleted`) |
| `ValidationException` | 400 + `errors` by field | Weak password, invalid paging values |
| Model binding (`[ApiController]`) | 400 + `errors` by field | Missing or malformed JSON, unknown status name |
| `InvalidCredentialsException` | 401 | Wrong email or password (same message for both) |
| `NotFoundException` | 404 | The task doesn't exist or belongs to another user |
| `ConflictException` | 409 | The email is already registered |
| Anything else | 500 | "An unexpected error occurred."; the details only go to the log |

Every failure is logged through `ILogger`: 4xx at Information level, 5xx at Error level with the exception.

```json
{
  "title": "Validation failed",
  "status": 400,
  "detail": "Start date cannot be after the due date.",
  "instance": "/api/tasks",
  "errors": { "request": ["Start date cannot be after the due date."] },
  "code": "invalid_date_range"
}
```

### Configuration

`backend/src/TaskManager.Api/appsettings.json` holds everything except the two local values, the connection string and the signing key. Those go in `appsettings.Development.json`, which is in `.gitignore`; `appsettings.Development.example.json` shows its shape. Outside development, set them as environment variables (`ConnectionStrings__TaskManagerDatabase`, `Jwt__Key`) or in a vault.

| Key | Default | What it does |
|---|---|---|
| `ConnectionStrings:TaskManagerDatabase` | none (set in `appsettings.Development.json`) | The SQL Server database; the API stops with a clear message when it is missing |
| `Database:SeedDemoData` | `true` | Inserts the demo users and tasks when the `Users` table is empty |
| `Jwt:Issuer` / `Jwt:Audience` | `TaskManager.Api` / `TaskManager.Client` | Checked on every token |
| `Jwt:Key` | empty (set in `appsettings.Development.json`) | Signing key, at least 32 characters; the API refuses to start without it. Use user-secrets or a vault outside development (`Jwt__Key` as an environment variable) |
| `Jwt:ExpiryMinutes` | `60` | Token lifetime |
| `TaskListPaging:PageSizes` / `DefaultPageSize` / `MaxPageSize` | `[5, 10, 20, 50]` / `10` / `100` | Paging choices, published to the frontend by `GET /api/tasks/options` and used for validation |
| `Cors:AllowedOrigins` | `["http://localhost:4200"]` | Origins allowed to call the API |

The frontend reaches the API at `http://localhost:5080/api` (`frontend/src/environments/environment.ts`), and its language, color mode and sound choices are saved in the browser's `localStorage` (`taskmanager.lang`, `taskmanager.colorMode`, `taskmanager.sound`, `taskmanager.sound.typing`); the session is `taskmanager.session`.

### Frontend structure

```
frontend/src/app/
├── core/
│   ├── auth/           auth.service · auth.interceptor · auth.guards · auth.models
│   ├── tasks/          tasks.store (single source of truth, signals) · task-options.service · task.models
│   ├── i18n/           en · es · language.service · accept-language.interceptor
│   ├── notifications/  server-message.interceptor (X-Message → toast)
│   ├── confirm/        confirm.service (ask → Promise<boolean>)
│   ├── sound/          sound.service (Web Audio, two switches)
│   ├── formatting/     date-formats (MM/DD/YYYY, one place)
│   ├── storage/        local-storage
│   └── iris-theme-preset · color-mode.service · api-error · api-url
├── features/
│   ├── auth/           auth-page (login + register, one component)
│   └── tasks/          tasks-page · task-form (create / edit / duplicate side drawer)
└── shared/             user-menu · language-switcher · color-mode-toggle · sound-settings-menu · confirm-drawer
                        release-drawer-backdrop · align-popover-to-right-edge · pipes/app-date
```

Components never call `HttpClient` directly: they read signals from `TasksStore` / `AuthService` and call their methods.

**UI highlights**

- **Summary cards that filter like Power BI.** Open (To do + In progress), Closed and Overdue. Clicking a card or tile narrows the list, the other cards and the tab counts; clicking again clears it.
- **Required fields marked.** The label of every required field (task title; full name, email and password) ends with a red asterisk, and optional fields say "optional".
- **Search box.** Typing in the box above the table lists the tasks whose title or description contains that text, in any letter case. The search runs in SQL after a short pause in typing, works together with the cards and the tabs, and the cards, tab badges and paginator total recount for it. Esc or the × clears it.
- **Server-side paginator with prefetch.** PrimeNG paginator (10 / 20 / 50 per page, "41–50 of 332"); the next page is fetched in the background so paging forward is instant.
- **Skeleton loading.** While the first request is in flight, PrimeNG `p-skeleton` placeholders in the shape of the cards and rows replace empty "0" cards.
- **English / Spanish** switch in the top bar, including date formats and the calendar.
- **Light / dark mode** that follows the OS setting until the user picks one.
- **Google-style account menu** under the avatar, with sign out.
- **Side drawers** for create, edit, duplicate and delete confirmation; **toasts top-right**, below the header.
- **Optional sounds** with a speaker button (sound effects and keyboard sounds switches).

---

## Design decisions

| Decision | Why |
|---|---|
| **Ownership check returns 404, not 403** | Doesn't confirm that another user's task id exists. |
| **User id comes only from the JWT `sub` claim** | Never trusted from the request body or URL. |
| **A token is only valid while its user exists** | After the signature check, the API looks the user up (one primary-key lookup per request) and answers 401 if they're gone: a deleted account, or a demo database that was reset. The Angular interceptor then signs out and shows the login page, instead of a "ghost" session with an empty list. |
| **Same error for unknown email and wrong password** | Prevents account enumeration. |
| **Rich domain model** (private setters, factory + `Update`) | Invariants can't be bypassed; easy to unit test without a DB. |
| **`TimeProvider` injected** | Date rules (past due, overdue) are deterministic in tests. |
| **Exceptions → ProblemDetails in one handler** | Controllers stay one-liners with no try/catch. |
| **CQRS with MediatR** | Each use case is one small handler behind a command or a query, so a class has one reason to change and a new use case adds files instead of editing a service. Reads and writes use separate repository interfaces. MediatR 12 is used because its 12.x line is Apache-licensed. Trade-off: more files than two services for an app this size. |
| **Unit of Work** | Repositories only load and add; the command handler saves once through `IUnitOfWork`, so everything a command changed is stored together or not at all. |
| **Validation as a pipeline step** | One FluentValidation validator per command or query, run by `ValidationBehavior` before the handler. Handlers hold no input checks, and the error format (400 with one list per field) is produced in one place. |
| **One exception type per kind of broken rule** | The entities throw `InvalidStatusTransitionException`, `DateInThePastException` and so on instead of one generic exception. They share the abstract `DomainException`, so the API maps them all to 400 in one line, and each adds a stable `code` a client can act on without reading the message. |
| **Own sign-in here, an identity provider in a real deployment** | Users must be able to register and sign in, and the app must run with no external account or key, so sign-in is built here: PBKDF2 password hashes and a 60-minute JWT that the Angular app keeps in local storage. That is simple and needs no CSRF protection, but a script running in the page could read the token, and there is no rate limiting, lockout or token revocation. In a real deployment, sign-in would be delegated to an identity provider (Microsoft Entra ID, Firebase Authentication or similar) over OpenID Connect, with Google or Microsoft accounts: no passwords stored here, and multi-factor sign-in, lockout and password recovery come from the provider. The API would validate the provider's tokens and keep its own rule that a user only reaches their own tasks. |
| **SQL Server + EF Core migrations** | The schema is versioned in code and applied on start-up, so every environment has the same tables. The provider is chosen in `Infrastructure` only. |
| **Connection string outside the repository** | It names a machine and a database, so it lives in a local settings file that is never committed; the repository has an example file instead. |
| **Reset command instead of a SQL script** | The demo data is generated in code (dates relative to today, hashed passwords), so the reset reuses that code rather than copying it into SQL. One transaction, safe to repeat, Development only. |
| **Repository and API tests on SQL Server, the same engine as the app** | A test that passes on another engine proves less: collation, `LIKE` and date types differ between engines, and an in-memory provider doesn't enforce unique indexes or foreign keys. The tests create their own databases with the migrations, so the migrations are tested too, and delete them at the end. The cost: running them needs a SQL Server instance, and they take seconds instead of milliseconds. |
| **JWT in `localStorage`** | Simple for this scope. Trade-off: exposed to XSS; production alternative is an httpOnly cookie + CSRF protection. |
| **PrimeNG components** (table, drawer, date picker, toast, popover) | Accessible, responsive controls out of the box, so the frontend effort goes into state and API integration instead of hand-built widgets. |
| **The due date is optional** | Many real tasks have no deadline ("Read that book"). Forcing one makes people invent fake dates, and then "overdue" stops meaning anything. A task without a due date is never overdue and sorts after the dated ones. When a date is given, it can't be in the past or before the start date. |
| **"Open" and "Overdue" are derived, not stored** | One `Status` field (Todo / InProgress / Done) can't contradict itself; Open = not Done, Overdue = not Done and past due. |
| **Status changes are a workflow in the Domain** | `TaskItem.ChangeStatus` only allows To do → In progress → Done and Done → In progress (reopen); anything else is a `DomainException` → 400 with the reason. Editing (`PUT`) can't change the status. Each task carries `allowedTransitions`, so the UI shows only the valid buttons (Start / Mark as done / Reopen) and holds no rules. Start and Reopen both lead to In progress; the API picks the toast ("Task started." vs "Task reopened.") from the status the task came from. |
| **Duplicate is a pre-filled create, not an endpoint** | The copy icon opens the "new task" drawer with the title and description filled in, start = today and due = empty, and saves through the normal `POST /api/tasks`. The user picks the new dates before anything is saved, and every create rule still applies, with no second code path to maintain. |
| **One date format, one place** | Dates always show as MM/DD/YYYY through the `appDate` / `appDateTime` pipes; the format, the date picker's format and the locale live in `core/formatting/date-formats.ts`. Templates never convert dates themselves. |
| **Confirmations in a side drawer** | `ConfirmService.ask()` returns a `Promise<boolean>`; one `ConfirmDrawerComponent` in the app root renders it (`@defer (on idle)`, so it stays out of the initial bundle). Drawers closed from code release their backdrop explicitly (`release-drawer-backdrop.ts`): with reduced motion, PrimeNG would otherwise leave an invisible mask over the page. |
| **Optional UI sounds, synthesized** | Web Audio API, no audio files: wooden clicks, a marimba chime for saved, a low two-note error, paper crumpling into a bin for delete, a soft "never mind" for Cancel/Esc, and a soft pop per key. Two switches under the speaker button (effects, keyboard), remembered per browser. Never in password fields. Audio starts only after the user's first click or key press, because browsers block it before that and log a console warning. |
| **No warnings in the browser console** | Part of the quality bar: the end-to-end run checks the console in every case and fails on any warning, error or exception. |
| **The client discovers API values instead of copying them** | `GET /api/tasks/options` publishes the page sizes, default and maximum (from `appsettings.json` → `"TaskListPaging"`, also used for validation) and the status / focus names (from the C# enums). The Angular app builds the paginator, tabs and status dropdown from it and sends the API's names as-is, so there is no mapping table to keep in sync. TypeScript keeps type-only mirrors of the enums for compile-time checks (no runtime values); generating them from Swagger would be the next step. |
| **Confirmation messages come from the API** | Create, update, delete and sign-up return a localized message in the `X-Message` header (`Resources/SuccessMessages.resx` / `SuccessMessages.es.resx`, picked from `Accept-Language`). The Angular app sends the user's language and shows whatever the server says in a toast, so it holds no message text. A header keeps REST intact: bodies and status codes are unchanged (DELETE stays 204), and the text is URL-encoded because headers must be ASCII. |
| **Paging, filtering and counting on the server** | The browser only ever holds one page (10–50 rows). SQL does `WHERE … ORDER BY … LIMIT/OFFSET`; the cards come from one `GROUP BY` query, so 300 or 30,000 tasks cost the client the same. |
| **Prefetch the next page** | After a page loads, the store quietly fetches the next one into a small cache, so "next" is instant (no request, no skeleton). Any create/edit/delete clears the cache so stale pages are never shown. |
| **Open work first, then history** | Sort: open tasks by nearest due date (no date last), then completed tasks most recent first, with `Id` as tie-breaker so pages never overlap. |
| **Skeletons on first load and on pages not prefetched yet** | Cards keep their last values; only the rows show placeholders. |
| **ngx-translate instead of Angular i18n** | Angular i18n builds one app per language; ngx-translate switches live from a button. Translations ship in the bundle (no extra request). |
| **Fonts self-hosted via `@fontsource`** | No third-party requests, works offline, no console warnings. |

### Known limitations / next steps

- **Time zones:** "today" is UTC on the server. A user in UTC-5 setting a due date late in the evening could be told it's "in the past". Fix: send the client's time zone or date with the request.
- The status history and the deleted rows are stored but not shown: there is no endpoint or screen for a task's history, and no way to restore a deleted task yet.
- No refresh tokens (token lasts 60 min, then the user signs in again).
- Offset paging (`OFFSET/FETCH`) is simple and fine at this size; for very large tables, keyset (cursor) paging avoids scanning skipped rows.
- The connection string and `Jwt:Key` live in a local `appsettings.Development.json` — use environment variables or Key Vault outside development.

---

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Signed in but the list is empty, then the app goes back to the login page | The database was reset, so the user in the saved token no longer exists; the API answers 401 by design | Sign in again |
| The API doesn't start: "Jwt:Key" error | The signing key is missing or shorter than 32 characters | Set `Jwt:Key` in `appsettings.Development.json`, user-secrets or `Jwt__Key` |
| The app shows a network error on every request | The API isn't running on port 5080, or the app runs on an origin not in `Cors:AllowedOrigins` | Start the API; add the origin to the setting |
| The Infrastructure or API tests fail with a connection error | They run on SQL Server and found no server | Create `appsettings.Development.json` as described in "Run it", and check the SQL Server service is running |
| `dotnet test` fails to build while the API is running | The running API locks its build output | Stop the API, or run `dotnet test --no-build` after a build |
| Different data than expected | The database keeps whatever was created | Run `backend/scripts/reset-demo-data.ps1` |
| The API doesn't start: "Connection string 'TaskManagerDatabase' is missing" | There is no local settings file | Copy `appsettings.Development.example.json` to `appsettings.Development.json` and set your SQL Server instance |
| The API doesn't start: SQL Server connection error | The instance name is wrong or the service is stopped | Check the `Server=` value and that the SQL Server service is running |

---

## GenAI usage

See [`docs/GENAI.md`](docs/GENAI.md): the prompt, the output, and what I validated and corrected.
