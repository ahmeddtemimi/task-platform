# Task Platform

A SaaS-style task management application: workspaces (projects) with member
roles, Kanban boards, tasks with priorities/assignees/due dates, drag-and-drop
between columns, and task comments.

Built as a portfolio project by **Ahmed Temimi** (Montréal) to demonstrate
full-stack development with **Angular + TypeScript** on the frontend and
**ASP.NET Core (C#/.NET)** with **PostgreSQL** on the backend.

> **Honesty note:** this is a portfolio project, not a production service.
> The backend was written in an environment without the .NET SDK, so it has
> not been compiled locally by the author yet — the GitHub Actions CI
> workflow (`.github/workflows/ci.yml`) performs the first real
> `dotnet build` and Angular build on every push. The Angular source was
> likewise written without a local `npm install`. Schema creation uses
> EF Core `EnsureCreated` + seed data for convenience; a production system
> would use migrations.

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        A["Angular 18 SPA<br/>standalone components, signals"]
    end
    subgraph Server
        B["ASP.NET Core Web API<br/>controllers, DTOs, JWT auth"]
        C["ProjectAccessService<br/>membership + role checks"]
    end
    D[("PostgreSQL<br/>EF Core (SQLite fallback)")]

    A -- "REST + Bearer JWT" --> B
    B --> C
    B --> D
```

- **Frontend** (`frontend/`): Angular 18, standalone components, signals for
  state, typed services mirroring the API DTOs, an HTTP interceptor that
  attaches the JWT, and a route guard. Plain CSS — no UI library.
- **Backend** (`backend/`): ASP.NET Core controllers, DTOs with data-annotation
  validation, a consistent `{ code, message }` error shape, BCrypt password
  hashing, JWT bearer auth, Swagger/OpenAPI, and EF Core with PostgreSQL
  (SQLite fallback for zero-setup local runs).
- **Authorization model:** every project has members with a role
  (`Owner` / `Member`). Only members can see a project, its boards and tasks —
  non-members get `404`, so the API never leaks what exists. Only owners can
  edit/delete the project or manage members.

## Features

- Register / log in (JWT, BCrypt, generic credential errors)
- Projects (workspaces) with owner/member roles; invite members by email
- Boards created with four default columns: To Do, In Progress, Review, Done
- Tasks: title, description, priority (Low → Urgent), assignee, due date
- Drag-and-drop tasks between columns, plus ◀ ▶ move buttons; the API
  re-numbers positions so ordering stays gap-free
- Task detail panel with editing and comments
- Seeded demo workspace (see below)

## Demo account

| Email | Password |
|---|---|
| `demo@demo.local` | `Demo123456!` |

The seed creates the "Product Launch" project, a "Sprint Board", five tasks
across the columns, and a second member (`sara@demo.local`, same password).

## Running it

### Option A — Docker (API + PostgreSQL)

```bash
docker compose up --build
# API on http://localhost:5000  (GET /health, Swagger at /swagger in Development)
```

### Option B — Local, zero setup (SQLite)

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
cd backend
Database__Provider=Sqlite \
ConnectionStrings__DefaultConnection="Data Source=taskplatform.db" \
ASPNETCORE_URLS=http://localhost:5000 \
dotnet run
```

### Option C — Local with PostgreSQL

Create a `taskplatform` database, adjust `ConnectionStrings:DefaultConnection`
in `backend/appsettings.json` if needed, then `dotnet run` in `backend/`
(the API listens on the URL in `ASPNETCORE_URLS` / launch settings; the
frontend expects `http://localhost:5000`).

### Frontend

Requires Node.js 20+.

```bash
cd frontend
npm install
npm start          # http://localhost:4200
```

The API base URL is configured in `frontend/src/environments/environment.ts`.

## API endpoints

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/register` | Create account, returns JWT |
| POST | `/api/auth/login` | Log in, returns JWT |
| GET | `/api/auth/me` | Current user |
| GET | `/api/projects` | Projects I belong to |
| POST | `/api/projects` | Create project (+ default board/columns) |
| GET | `/api/projects/{id}` | Project details (members only) |
| PUT | `/api/projects/{id}` | Rename/edit (owner only) |
| DELETE | `/api/projects/{id}` | Delete project (owner only) |
| GET | `/api/projects/{id}/members` | List members |
| POST | `/api/projects/{id}/members` | Add member by email (owner only) |
| DELETE | `/api/projects/{id}/members/{userId}` | Remove member (owner only) |
| GET | `/api/projects/{id}/boards` | List boards |
| POST | `/api/projects/{id}/boards` | Create board (+ default columns) |
| GET | `/api/boards/{id}` | Board with columns and ordered tasks |
| POST | `/api/columns/{columnId}/tasks` | Create task in a column |
| GET | `/api/tasks/{id}` | Task details |
| PUT | `/api/tasks/{id}` | Edit task |
| POST | `/api/tasks/{id}/move` | Move task to a column/position |
| DELETE | `/api/tasks/{id}` | Delete task |
| GET | `/api/tasks/{id}/comments` | List comments |
| POST | `/api/tasks/{id}/comments` | Add comment |
| GET | `/health` | Health check |

## Tech stack

Angular 18 · TypeScript · ASP.NET Core 8 · C# · Entity Framework Core ·
PostgreSQL · JWT · BCrypt · Swagger/OpenAPI · Docker · GitHub Actions

## License

MIT — see [LICENSE](LICENSE).
