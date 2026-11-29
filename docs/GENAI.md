# GenAI section: RESTful task management API

**Tool:** Claude Code (agentic: it reads the repository, writes files and runs the build and the tests).
**Approach:** the AI writes the first draft and I own the review. Nothing is accepted until it compiles, the tests pass, and I've read every line.

---

## 1. The prompt

It's structured so the AI doesn't have to guess: context → constraints → acceptance criteria → output format. This is the final version. It grew during the project as the review uncovered gaps (section 4).

```text
ROLE
You are a senior .NET engineer. Generate a RESTful task management API.

STACK
- .NET 8, ASP.NET Core Web API (controllers), EF Core 8 + SQL Server (EF migrations).
  The repository and API tests run on SQL Server too, each on its own test database
- JWT bearer auth, MediatR, FluentValidation, xUnit + FluentAssertions + NSubstitute

ARCHITECTURE (Clean Architecture, 4 projects)
- Domain: entities + business rules. NO framework references.
- Application: one command or query per use case, each with its handler and its validator
  (CQRS on MediatR; validators run in a pipeline step before every handler), DTOs, and the
  interfaces it needs (IUnitOfWork, ITaskRepository for writes, ITaskReadRepository for reads,
  IUserRepository, IPasswordHasher, IAccessTokenIssuer). References Domain only.
- Infrastructure: EF Core DbContext, Unit of Work, repositories, password hashing, JWT issuing,
  demo seeding. Repositories only load and add; a command handler saves once through the Unit of Work.
- Api: thin controllers, JWT bearer validation, one ProblemDetails exception handler.

DOMAIN
- Task: Id, UserId, Title (required, max 120), Description (optional, max 2000),
  Status (Todo | InProgress | Done), StartDate (defaults to today), DueDate (OPTIONAL DateOnly),
  CreatedAtUtc, UpdatedAtUtc.
- StartDate can't be after DueDate. A NEW or CHANGED due date can't be in the past,
  but an existing overdue task must stay editable and closable.
- Status follows a workflow: Todo → InProgress → Done, and Done → InProgress (reopen).
  Any other move is rejected. Status changes only through its own endpoint, never through an edit.
- "Open" (not Done) and "Overdue" (not Done and past due) are derived, never stored.
- Private setters + factory method; no anemic entities. Inject TimeProvider; never DateTime.Now.
- BaseEntity (Id) → AuditableEntity (who created, changed and deleted each row and when; deleting
  is a soft delete). Every status move is kept as a history row.
- One exception type per kind of broken rule (required value, value too long, invalid status
  transition, date in the past...), all inheriting an abstract DomainException with an error code.

SECURITY (non-negotiable)
- Every task operation is scoped to the authenticated user. The user id comes ONLY
  from the JWT "sub" claim, never from the body or the route.
- Another user's task returns 404 (don't reveal that it exists).
- A valid token is accepted only while its user still exists (deleted account → 401).
- Passwords hashed with ASP.NET Identity's PasswordHasher (PBKDF2). Never plain text.
- Login returns the same error for an unknown email and a wrong password.
- JWT signing key from configuration, validated at startup (>= 32 chars). No hardcoded secrets.

API
- Tasks: GET /api/tasks?page=&pageSize=&status=&focus=&search= (paged, filtered and sorted in SQL),
  GET /api/tasks/{id}, POST, PUT /{id}, POST /{id}/status, DELETE /{id},
  GET /api/tasks/summary (counts per status, from one GROUP BY), GET /api/tasks/options
  (page sizes, statuses and focuses, so the frontend hardcodes none).
- Auth: POST /api/auth/register, POST /api/auth/login, GET /api/auth/me.
- Correct status codes: 200, 201 + Location, 204, 400, 401, 404, 409.
- Errors as RFC 7807 ProblemDetails from ONE exception handler. No try/catch in controllers.
- Successful writes return a localized confirmation (English/Spanish, from resx) in an
  X-Message header, so the frontend holds no message text.
- Never return entities; map them to DTOs.

TESTS (write them FIRST, then the implementation)
- Domain: every invariant and every workflow move, allowed and rejected.
- Application: one test class per handler, with mocked repositories and Unit of Work: each command
  saves once, queries never save, ownership violations; every validator.
- Infrastructure: repositories and the Unit of Work against a real SQL Server test database
  created with the migrations (not EF InMemory):
  paging, sort order, search by text, counts.
- Api: WebApplicationFactory integration tests: 401 without a token and for a deleted user,
  full CRUD flow, illegal workflow move → 400, user B can't read/update/delete user A's task.

CODE STYLE
- No comments: names say what the code does. Every type, method, field, file, table and
  column has a descriptive name; one type per file, named after it.
- Align in columns: in consecutive lines of the same kind, line up the `=`, the `=>` of switch
  arms and the values after `key:`, so related lines read as a table.
- SOLID, and nothing written twice: shared behaviour goes in a base class, a generic type or
  one helper (base entities, a generic repository, one validator base for create and update).

OUTPUT
- Full file contents, grouped by project. No placeholders or "TODO: implement".
- After the code, list any assumptions you made.
```

**Why it's written this way**
- **Security rules are explicit.** If they're left implicit, generated CRUD code usually forgets the ownership checks.
- **"Tests first"** pushes the model into a TDD shape and gives me an executable spec to check it against.
- **"List your assumptions"** brings out the decisions I need to review, instead of me finding them later.
- **Workflow and dates are spelled out with their edge cases** (overdue tasks stay closable, the due date is optional), because those are exactly the cases a model tends to get wrong.

---

## 2. Representative output

The heart of the ownership rule: the update handler ([UpdateTaskCommandHandler.cs](../backend/src/TaskManager.Application/Tasks/Commands/UpdateTask/UpdateTaskCommandHandler.cs)) and the check every task handler shares ([TaskOwnership.cs](../backend/src/TaskManager.Application/Tasks/TaskOwnership.cs)):

```csharp
public async Task<TaskDto> Handle(UpdateTaskCommand command, CancellationToken cancellationToken)
{
    var task   = await taskRepository.GetOwnedTaskAsync(command.UserId, command.TaskId, cancellationToken);
    var nowUtc = timeProvider.UtcNow();

    task.Update(command.Title, command.Description, command.DueDate, nowUtc, command.StartDate);
    await unitOfWork.SaveChangesAsync(cancellationToken);

    return task.ToDtoAsOf(nowUtc);
}

public static async Task<TaskItem> GetOwnedTaskAsync(
    this ITaskRepository taskRepository, Guid userId, Guid taskId, CancellationToken cancellationToken)
    => OrThrowNotFoundUnlessOwnedBy(await taskRepository.GetByIdAsync(taskId, cancellationToken), userId, taskId);

private static TaskItem OrThrowNotFoundUnlessOwnedBy(TaskItem? task, Guid userId, Guid taskId)
    => task is not null && task.IsOwnedBy(userId)
        ? task
        : throw new NotFoundException($"Task '{taskId}' was not found.");
```

And the test that proves it end to end ([TaskEndpointsTests.cs](../backend/tests/TaskManager.Api.Tests/TaskEndpointsTests.cs)):

```csharp
[Fact]
public async Task User_CannotReadUpdateOrDelete_AnotherUsersTask_AndTheOwnersTaskIsUntouched()
{
    var (alice, _) = await apiFactory.CreateAuthenticatedClientAsync();
    var (bob, _)   = await apiFactory.CreateAuthenticatedClientAsync();

    var alicesTask = await alice.CreateTaskAsync("Alice only");
    var alicesTaskUrl = $"/api/tasks/{alicesTask.Id}";

    (await bob.GetAsync(alicesTaskUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    (await bob.PostAsJsonAsync($"{alicesTaskUrl}/status", new ChangeTaskStatusRequest(TaskItemStatus.InProgress), ApiJsonOptions))
        .StatusCode.Should().Be(HttpStatusCode.NotFound);
    (await bob.PutAsJsonAsync(alicesTaskUrl, new UpdateTaskRequest("Hacked", null, null), ApiJsonOptions))
        .StatusCode.Should().Be(HttpStatusCode.NotFound);
    (await bob.DeleteAsync(alicesTaskUrl)).StatusCode.Should().Be(HttpStatusCode.NotFound);

    var alicesTaskAfterwards = await alice.GetFromJsonAsync<TaskDto>(alicesTaskUrl, ApiJsonOptions);
    alicesTaskAfterwards!.Title.Should().Be("Alice only");
}
```

---

## 3. How I validated the AI's suggestions

| Check | How |
|---|---|
| **It compiles cleanly** | Nullable warnings are build errors (`WarningsAsErrors=nullable`). The frontend build must have zero warnings. |
| **Tests are meaningful, not just green** | For each test I ask: "would this fail if the code were wrong?" Mutation check: temporarily remove `!task.IsOwnedBy(userId)`, and the ownership tests must go red. |
| **Security review** | Every endpoint checked for where the user id comes from, ownership, status codes and error-message leakage. |
| **Architecture rules** | Checked the `.csproj` references: Domain has none, and Application doesn't reference EF Core. |
| **Runs for real** | 35 end-to-end cases run against the real app in a browser, and the console is checked in each one. The report has annotated screenshots ([functional-test-report.docx](functional-test-report.docx)). |

---

## 4. What I corrected or improved

**Real issues caught while building this project:**

| # | What the AI produced | Problem | Fix |
|---|---|---|---|
| 1 | A `switch` expression returning tuples where some arms returned `null` for the error dictionary | Relies on the compiler inferring a common tuple type: fragile and unclear | Moved into a method with an explicit return type |
| 2 | Repository and API tests on a different database engine than the app | A test could pass while SQL Server behaves differently (collation, `LIKE`, date types), and the migrations were never exercised | The tests run on SQL Server: each test project creates its own database with the migrations and deletes it at the end |
| 3 | Google Fonts `<link>` in `index.html` | The production build tries to inline the fonts and **fails offline or behind a proxy** | Self-hosted fonts with the `@fontsource` packages |
| 4 | Status editable through `PUT` | Any jump was possible (To do → Done, Done → To do), so the workflow existed only in the UI | A workflow state machine in the Domain and its own `POST /{id}/status` endpoint; `PUT` never touches the status |
| 5 | "Due date can't be in the past" checked on every update | An overdue task could never be closed | The rule applies only when the date changes (covered by a test) |
| 6 | A token checked only for its signature | After the demo database was reset, an old token acted as a "ghost" user with an empty list | The bearer check also looks the user up and answers 401 if they're gone; the app then signs out |
| 7 | Duplicate as an instant `POST /{id}/duplicate` copy | The copy kept old dates, and there was a second create code path to maintain | Duplicate opens the normal "new task" form pre-filled (start today, due empty) and saves through `POST /api/tasks` |
| 8 | Audio started at page load | Browser console warning: "AudioContext was not allowed to start" | Audio starts only after the user's first real click or key press |
| 9 | Comments explaining unclear names, and catch-all files (`Dtos.cs`, `Repositories.cs`) | Comments drift from the code; files are hard to find | Descriptive names instead of comments, one type per file |

**Common AI-generated bugs I explicitly checked for:**

- ❌ A controller injecting `DbContext` directly → ✅ it goes through the Application services
- ❌ `userId` accepted in the request body → ✅ read from the JWT `sub` claim only
- ❌ No ownership check on update or delete → ✅ `GetTaskOwnedByUserAsync` on every operation, 404 on mismatch
- ❌ Plain or SHA-256 password hashing → ✅ PBKDF2 via ASP.NET Identity's `PasswordHasher`
- ❌ A hardcoded JWT key in `Program.cs` → ✅ from configuration, validated on start (`ValidateOnStart`)
- ❌ EF entities returned from controllers → ✅ DTOs only
- ❌ Stack traces in 500 responses → ✅ a generic message; full details only in the logs
- ❌ `DateTime.Now` inside entities → ✅ an injected `TimeProvider`
- ❌ UI texts and option lists hardcoded in the frontend → ✅ messages from the API's resx files, options from `GET /api/tasks/options`

---

## 5. Edge cases, auth and validation: where each lives

| Concern | Layer | Example |
|---|---|---|
| Shape validation (required fields, types, enums) | Api: `[ApiController]` model binding | `{"status":"Foo"}` → 400 |
| Business rules | Domain | blank title, past due date, start after due, illegal workflow move |
| Use-case rules | Application | password policy, duplicate email (409), ownership (404), page size limits |
| Persistence guarantees | Infrastructure / database | unique email index, foreign key from task to user |
| Authentication | Api: JWT bearer | missing, tampered or expired token, or a deleted user → 401 |
| UI feedback | Angular | inline field errors, the server's messages in toasts, automatic sign-out on 401 |

**Takeaway:** the AI is fast at the 80%: scaffolding, DTOs, mapping, test boilerplate. The value I add is the 20%: security boundaries, business-rule edge cases, and checking that the tests would actually catch a bug.
