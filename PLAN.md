# План: Hexlet project 386 — каркас, проверки, quality gates

> Документ для реализации в новой сессии. Сохранён 2026-11-29,
> уточнён по фактам окружения в тот же день.
> Репозиторий: `/Users/maratibragimov/develop/hexlet/ai-for-developers-project-386`
> Проект: «Календарь звонков» — сервис бронирования календаря.

## Как начать новую сессию

Открыть сессию в корне репозитория и дать агенту:

```text
Прочитай PLAN.md в корне репозитория и реализуй Волну 1, начиная с шага 1.
Работай маленькими коммитами, после каждого шага показывай результат
`mise run check`.
```

---

## 1. Цель и контекст

Итоговое ТЗ (дословно):

1. Выберите стек и создайте каркас бекенда по getting started вашего фреймворка.
2. Подключите фронтенд и убедитесь, что он собирается и открывается.
3. Выберите программу запуска тестов под свой стек, подключите её и напишите один дымовой тест запуска приложения.
4. Подключите линтеры.
5. Соберите проверки в одну команду и настройте её вызов из GitHub Actions на каждый push.
6. Рекомендуем mise для версий, задач, хуков и фоновых процессов.
7. Подберите инструменты по dev-guardrails и проверьте их запуск.
8. Запустите инициализацию агента (`/init`), получите `AGENTS.md`, сократите его до рабочего минимума и запишите правило про формат коммитов.

`dev-guardrails` — это тот же репозиторий, что `dev-quality-gates`
(`github.com/mokevnin/dev-guardrails` редиректит на `dev-quality-gates`).
Инструкция по внедрению: `docs/adopt.md`; паттерны: `docs/patterns.md`;
список инструментов: `README.md` + `tools.json`.

## 2. Стек и принятые решения

| Решение | Значение | Комментарий |
|---|---|---|
| Бэкенд | ASP.NET Core, .NET 10, minimal API | по Getting Started; SDK 10.0.404 |
| Фронтенд | Angular 22 | Vitest — дефолтный раннер тестов с Angular 21; CLI 22.3.0 |
| Node | 24 (LTS) | Angular 22: `^22.22.3 \|\| ^24.15.0 \|\| >=26.0.0` |
| API-контракт | TypeSpec → OpenAPI 3.0 | позже (Волна 3) |
| БД | PostgreSQL | позже, через `mise daemons` |
| Структура | `backend/`, `frontend/`, позже `api/` | вариант A: один корневой `mise.toml` + задачи с `dir` |
| Toolchain | mise | версии, env, задачи, один хук |
| Git hooks | hk | pre-commit / pre-push / CI |
| Обновления зависимостей | Dependabot + cooldown | GitHub-only репозиторий |
| Формат коммитов | commitlint + Conventional Commits | проверка в commit-msg и CI |
| Daemons | mise daemons, фаза 3 | postgres + backend + frontend |
| Mise hooks | только `postinstall = { task = "deps" }` | `enter`/`cd` не используем |

Проверенные версии (2026-11-29): SDK 10.0.404 / runtime 10.0.15,
Angular CLI 22.3.0, `@angular-eslint/schematics` 22.8.0, Prettier 3.10.1,
hk 2.14.0, betterleaks v1.9.0 (v2 — RC), rumdl 0.3.9, oasdiff 1.41.0.

### Почему не Oxlint/oxfmt

`tools.json` (oxlint, limitations): «Vue, Svelte and Angular template files are not
linted… keep ESLint only where you depend on those». В Angular шаблоны — половина
кода, поэтому берём **ESLint 10 + angular-eslint** и **Prettier**.
Oxlint/oxfmt для Angular не подходят как единственный линтер/форматтер.

### Angular-специфика

| Работа | Инструмент | Почему |
|---|---|---|
| Линт TS + шаблоны | ESLint + angular-eslint (`ng lint`) | Oxlint шаблоны не линтит |
| Формат | Prettier | понимает Angular-шаблоны; oxfmt — риск |
| Типы | `ng build` (AOT + `strictTemplates`) | `tsc --noEmit` шаблоны не проверяет |
| Тесты | Vitest через `ng test --no-watch --no-progress` | дефолт Angular 22 |
| Мёртвый код | Knip только `--dependencies` | ложные срабатывания на свойствах из шаблонов |
| Границы | dependency-cruiser только `no-circular` | `no-orphans` ложно ругается на компоненты из шаблонов |
| CSS | Stylelint | без правил форматирования |
| A11y | axe-core через Playwright | часть статики даёт `@angular-eslint/template` |
| Бюджет бандла | Angular budgets | size-limit не нужен |

## 3. Текущее состояние репозитория (на 2026-11-29)

- Кода нет: только `README.md`, `PLAN.md` и `.github/workflows/`.
- `.github/workflows/hexlet-check.yml` — автогенерируемый, **не редактировать и не удалять**.
- Нет `package.json`, `*.csproj`, `mise.toml`, `.tool-versions`, `AGENTS.md`, Dockerfile, миграций, OpenAPI.
- CI: только `hexlet-check.yml`.
- Локально: `dotnet` 11.0.100, `node` 26.13.1; `mise` установлен, `hk` — нет.

## 4. Целевая структура

```
.
├── mise.toml
├── mise.lock
├── AGENTS.md
├── .prettierrc
├── .prettierignore
├── .gitignore
├── hk.pkl                     # Волна 2
├── .github/
│   ├── workflows/
│   │   ├── hexlet-check.yml   # НЕ ТРОГАТЬ
│   │   ├── ci.yml
│   │   └── security.yml       # Волна 2 (OSV по расписанию)
│   └── dependabot.yml         # Волна 2
├── backend/
│   ├── global.json
│   ├── Directory.Build.props
│   ├── Backend.sln
│   ├── Backend.csproj
│   ├── Program.cs
│   ├── appsettings.json
│   └── tests/
│       └── Backend.Tests/
│           ├── Backend.Tests.csproj
│           └── SmokeTests.cs
├── frontend/
│   ├── package.json
│   ├── commitlint.config.mjs   # Волна 2
│   ├── angular.json
│   ├── eslint.config.js
│   ├── .prettierignore
│   ├── .stylelintrc.json      # Волна 2
│   └── src/...
└── api/                       # Волна 3 (TypeSpec)
```

---

## 5. Волна 1 — ровно ТЗ (обязательно)

Критерий выхода из волны: **`mise run check` зелёный локально и в CI на каждый push**.

### Шаг 1. Скаффолд бэкенда

**Статус: выполнен.**

> Команды выполнять через `mise run` / `mise exec`: локально стоит SDK 11, а
> `global.json` ниже разрешит только 10.x. `mise trust` — после того, как
> появится `mise.toml` (шаг 4).

```bash
# из корня репозитория
dotnet new webapi -o backend -n Backend --framework net10.0 --no-openapi
cd backend
dotnet new sln -n Backend --format sln
dotnet sln add Backend.csproj
dotnet new xunit -o tests/Backend.Tests -n Backend.Tests \
  --framework net10.0 --xunit-version v2
dotnet add tests/Backend.Tests reference Backend.csproj
dotnet add tests/Backend.Tests package Microsoft.AspNetCore.Mvc.Testing \
  --version 10.0.15
dotnet sln add tests/Backend.Tests/Backend.Tests.csproj
```

Почему именно так (проверено на SDK 10/11):

- `-o backend` — иначе `-n Backend` создаст лишний `backend/Backend/`.
- `--no-openapi` — OpenAPI будет из TypeSpec в Волне 3; шаблонный
  `Microsoft.AspNetCore.OpenApi` + `MapOpenApi` сейчас не нужны.
- `--format sln` — в .NET 10 `dotnet new sln` по умолчанию делает `.slnx`,
  а не `.sln`; `.sln` поддерживают все инструменты.
- `--xunit-version v2` — дефолт шаблона сейчас v2, но при v3 включается
  Microsoft.Testing.Platform и меняются CLI-фильтры. Пин обязателен, иначе
  `dotnet test --filter Category=Smoke` может перестать работать.
- `project reference` — без него `WebApplicationFactory<Program>` не
  компилируется.
- `--version 10.0.15` — без пина `dotnet add package` на машине с SDK 11
  поставит 11.x и получится NU1202.

`--use-controllers false` не нужен: дефолт шаблона и так `false`
(флаг валиден, но избыточен).

`backend/global.json` (точную версию взять из `mise exec -- dotnet --version`):

```json
{
  "sdk": { "version": "10.0.404", "rollForward": "latestFeature" }
}
```

Настройки mise, которые относятся к проекту, держим в `mise.toml`
(шаг 4), а не через `mise settings add --local`: `--local` пишет в
`mise.local.toml`, который в `.gitignore`, и в CI его не будет.

`backend/Program.cs` — минимальный API + health + CORS для dev:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o => o.AddPolicy("dev", p => p
    .WithOrigins("http://localhost:4200")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseCors("dev");
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

// нужно для WebApplicationFactory<Program>
public partial class Program { }
```

Файл заменяется целиком: шаблонные `WeatherForecast` и
`app.UseHttpsRedirection()` уходят. CORS включён только в Development.

`backend/Directory.Build.props` — встроенные анализаторы .NET SDK:

```xml
<Project>
  <PropertyGroup>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AnalysisLevel>latest-recommended</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <NuGetAudit>true</NuGetAudit>
    <NuGetAuditMode>all</NuGetAuditMode>
    <WarningsAsErrors>$(WarningsAsErrors);NU1903;NU1904</WarningsAsErrors>
  </PropertyGroup>
</Project>
```

> `AnalysisLevel` обязательно пиновать: наборы правил меняются с версией SDK.

`backend/.editorconfig` — минимум: `indent_style = space`, `indent_size = 4`,
`end_of_line = lf`, `insert_final_newline = true`, `charset = utf-8`.

### Шаг 2. Скаффолд фронтенда и связка с бэкендом

**Статус: выполнен.**

```bash
npx @angular/cli@22 new frontend \
  --style=scss --ssr=false --routing --package-manager=npm \
  --defaults --skip-git
cd frontend
npx ng add @angular-eslint/schematics --skip-confirmation
npm i -D prettier
```

`--defaults --skip-git` — чтобы не зависать на интерактивных вопросах
(zoneless, AI-инструменты) и не создавать второй git-репозиторий.

`ng add @angular-eslint/schematics` не ставит Prettier — он ставится отдельно.

Node фиксируем `24` в `mise.toml`: `engines` у Angular 22 —
`^22.22.3 || ^24.15.0 || >=26.0.0`.

Angular обращается к бэкенду напрямую. Локальный адрес API хранится в
`frontend/src/environments/environment.ts`:

```ts
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5248',
};
```

Профиль `http` в `backend/Properties/launchSettings.json` задаёт адрес
`http://localhost:5248` и включает `Development`. В этом окружении бэкенд
разрешает CORS для `http://localhost:4200`.

Локальный запуск (в двух терминалах из корня репозитория):

```bash
cd backend && dotnet run --launch-profile http
cd frontend && npm start
```

Проверка:

```bash
curl -f http://localhost:4200
curl -fi -H 'Origin: http://localhost:4200' http://localhost:5248/health
```

Оба запроса должны вернуть 200. Ответ `/health` должен содержать
`{"status":"ok"}` и заголовок `Access-Control-Allow-Origin: http://localhost:4200`.

### Шаг 3. Дымовые тесты

**Статус: выполнен.**

Бэкенд — `backend/tests/Backend.Tests/SmokeTests.cs`: xUnit запускает
приложение через `WebApplicationFactory<Program>` и проверяет, что
`GET /health` возвращает `200 OK` без перенаправления.

Запуск из `backend/`: `dotnet test --filter Category=Smoke`. При переходе
с xUnit v2 (VSTest) на v3 с Microsoft.Testing.Platform нужно проверить
синтаксис фильтра.

Фронтенд — `frontend/src/app/app.spec.ts`: Vitest создаёт корневой
компонент `App` через Angular `TestBed` и проверяет текст заголовка `<h1>`.

Запуск из `frontend/`: `npm test -- --no-watch --no-progress`.

### Шаг 4. `mise.toml`

**Статус: выполнен.** `mise run check` прошёл на чистой копии проекта.

Итоговая версия (версии проверены на 2026-11-29):

```toml
[settings]
lockfile = true
idiomatic_version_file_enable_tools = ["dotnet"]

[tools]
dotnet = "10"
node = "24"

[env]
DOTNET_CLI_TELEMETRY_OPTOUT = "1"
# _.file = ".env"  # вернуть в Волне 3, когда появится Postgres:
# секретов в Волне 1 нет, а отсутствующий .env на чистом клоне ломает команды

[hooks]
postinstall = { task = "deps" }

# ---------- зависимости ----------
[tasks.deps]
depends = ["deps:backend", "deps:frontend"]

[tasks."deps:backend"]
dir = "backend"
sources = ["Backend.sln", "*.csproj", "Directory.Build.props", "global.json", "tests/**/*.csproj"]
outputs = ["obj/project.assets.json", "tests/Backend.Tests/obj/project.assets.json"]
run = """
dotnet restore Backend.sln &&
  touch -c obj/project.assets.json tests/Backend.Tests/obj/project.assets.json
"""

[tasks."deps:frontend"]
dir = "frontend"
sources = ["package.json", "package-lock.json"]
outputs = ["node_modules/.package-lock.json"]
run = "npm ci"

# ---------- одна команда ----------
[tasks.check]
depends = ["check:backend", "check:frontend"]

[tasks."check:backend"]
depends = ["backend:lint", "backend:smoke"]

[tasks."backend:build"]
dir = "backend"
depends = ["deps:backend"]
run = "dotnet build Backend.sln --no-restore -warnaserror"

# lint зависит от build: иначе dotnet format и dotnet build параллельно
# работают по одному obj/
[tasks."backend:lint"]
dir = "backend"
depends = ["backend:build"]
run = "dotnet format Backend.sln --verify-no-changes --no-restore"

[tasks."backend:smoke"]
dir = "backend"
depends = ["backend:build"]
run = "dotnet test Backend.sln --no-build --filter Category=Smoke"

[tasks."check:frontend"]
depends = ["frontend:lint", "frontend:format", "frontend:build", "frontend:test"]

[tasks."frontend:lint"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npx ng lint"

[tasks."frontend:format"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npx prettier --check ."

[tasks."frontend:build"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npx ng build"

[tasks."frontend:test"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npx ng test --no-watch --no-progress"

# ---------- сборка и автофиксы ----------
[tasks.build]
depends = ["backend:build", "frontend:build"]

[tasks.fix]
depends = ["fix:backend", "fix:frontend"]

[tasks."fix:backend"]
dir = "backend"
run = "dotnet format Backend.sln"

[tasks."fix:frontend"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npx ng lint --fix && npx prettier --write ."

# ---------- запуск ----------
[tasks.dev]
run = [{ tasks = ["backend:dev", "frontend:dev"] }]

[tasks."backend:dev"]
dir = "backend"
run = "dotnet watch run --launch-profile http"

[tasks."frontend:dev"]
dir = "frontend"
depends = ["deps:frontend"]
run = "npm start"
```

Важные нюансы:

- **`sources`/`outputs` считаются от `dir` задачи, а не от корня репозитория.**
  Поэтому при `dir = "backend"` пути пишутся как `*.csproj`, а не
  `backend/*.csproj`. Иначе кэш не срабатывает и `npm ci`/`dotnet restore`
  гоняются при каждом запуске.
- `depends` не гарантирует последовательность для независимых задач — цепочку
  «сборка → тест» задавать через `depends` у самой задачи (`backend:smoke`
  зависит от `backend:build`), иначе `--no-build` может стартовать раньше сборки.
- `backend:lint` тоже зависит от `backend:build`: `dotnet format` и
  `dotnet build` не должны параллельно работать по одному `obj/`.
- `sources`/`outputs` дают бесплатный кэш: `npm ci`/`dotnet restore` не
  повторяются, но на чистом клоне выполняются.
- `Backend.sln` указан явно, потому что `dotnet format` не выбирает рабочую
  область автоматически, когда рядом лежит `Backend.csproj`. После успешного
  `dotnet restore` обновляем время файлов `project.assets.json` для кэша mise:
  NuGet не переписывает их, если содержимое не поменялось.
- `[env]` коммитится — никаких секретов. `_.file = ".env"` подключаем в
  Волне 3 вместе с Postgres; сейчас секретов нет, а отсутствующий `.env` на
  чистом клоне ломает команды.
- `postinstall` — единственный mise-хук. Он запускает задачу через `mise run`,
  поэтому `sources`/`outputs` у `deps` работают и в хуке. `enter`/`cd` не
  используем: срабатывают на каждый вход в каталог и мешают агенту.
- `lockfile = true` — `mise.lock` создаётся и поддерживается автоматически.

Первая установка из корня клонированного репозитория (с уже установленным mise):

```bash
mise trust
mise install --locked
mise run check
```

`mise install --locked` использует версии из `mise.lock`: .NET SDK 10.0.404 и
Node 24.22.3. Хук `postinstall` устанавливает зависимости приложений.
`mise lock --platform linux-x64,macos-arm64` нужен для генерации или обновления
lock-файла; результат коммитим, чтобы CI ставил те же версии.

### Шаг 5. Prettier

**Статус: выполнен.** `mise run check` прошёл; `frontend:format` падает на
неформатированном TypeScript.

Prettier уже поставлен в шаге 2 (`npm i -D prettier`). Корневой `.prettierrc`
(Prettier ищет конфиг вверх по дереву, поэтому одного файла в корне достаточно):

```json
{ "singleQuote": true, "printWidth": 100 }
```

Для `frontend/**/*.html` в корневом конфиге сохранён парсер `angular`.

`frontend/.prettierignore` — обязателен: `--ignore-path` по умолчанию берётся
из **текущего** каталога, а задача `frontend:format` запускается с
`dir = "frontend"`. Корневой ignore из неё не виден, и `prettier --check .`
полезет в `node_modules`.

```text
node_modules/
dist/
.angular/
coverage/
```

Корневой `.prettierignore` — для файлов вне `frontend/` (README, PLAN и т.п.):
`backend/bin/`, `backend/obj/`, `mise.lock`, сгенерированные файлы.

Корневой `.gitignore` (минимум):

```text
node_modules/
dist/
.angular/
coverage/
bin/
obj/
.env
.env.*
!.env.example
mise.local.toml
mise.local.lock
.idea/
.vs/
```

### Шаг 6. GitHub Actions на каждый push

**Статус: выполнен.** `actionlint`, `mise install --locked` и
`mise run check` прошли на чистой локальной копии. Первый
[запуск CI на push](https://github.com/krasotun/ai-for-developers-project-386/actions/runs/46262637828)
успешен.

[`ci.yml`](.github/workflows/ci.yml) запускает `mise run check` на Ubuntu
при каждом push в ветку и при pull request. Оба экшена закреплены полными SHA,
для будущего commitlint загружается полная история (`fetch-depth: 0`).

В CI закреплена mise `2026.11.14`: версия `2026.11.0` не читает текущий
`mise.lock` формата 4. `mise-action` автоматически выполняет
`mise install --locked` и кэширует инструменты. Если обновление mise меняет
формат lock-файла, обновляйте пин CI вместе с `mise.lock`.

`hexlet-check.yml` не трогаем — он остаётся отдельным workflow.

### Шаг 7. `/init` и `AGENTS.md`

**Статус: выполнен.** Черновик [`AGENTS.md`](AGENTS.md) создан через `/init` в
корне репозитория и сокращён до рабочих команд, правил линтинга,
обращения со сгенерированными файлами и формата коммитов.

На этом шаге Conventional Commits — правило проекта. Автоматическая проверка
сообщений через commitlint и линт `AGENTS.md` через `agnix --strict` — Волна 2.

### Шаг 8. Приёмка Волны 1

**Статус: выполнен.** Проверки повторены 2026-11-29 на чистой рабочей
копии `0ddf4e3`. [CI на push этого коммита](https://github.com/krasotun/ai-for-developers-project-386/actions/runs/46262739104)
прошёл успешно.

- [x] `dotnet build -warnaserror` — 0 предупреждений.
- [x] `dotnet test --filter Category=Smoke` — зелёный (тесты находятся через `Backend.sln`).
- [x] `ng build` — успешно.
- [x] `ng test --no-watch` — зелёный с дымовым тестом из шага 3.
- [x] `curl -f localhost:5248/health` → 200.
- [x] `curl -f localhost:4200` → 200 (через `ng serve`).
- [x] `/health` с `Origin: http://localhost:4200` → 200 с разрешающим заголовком CORS.
- [x] `mise run check` — зелёный на чистой копии без локальных зависимостей.
- [x] CI `ci.yml` зелёный на push.
- [x] `mise run check` завершился с ненулевым кодом во всех шести сценариях
      Волны 1 (см. чек-лист ниже).

### Шаг 9. Обновление корневого `README.md`

**Статус: выполнен.** Инструкция из [`README.md`](README.md) проверена
2026-11-29 в свежем клоне с GitHub: `mise install --locked` установил
зависимости, `mise run dev` поднял фронтенд и API. Оба адреса вернули
HTTP 200, `/health` вернул `{"status":"ok"}`. `mise run check` прошёл.

- В разделе «Установка» указать, что нужен mise, и привести команды от
  клонирования до установки: `git clone`, `cd`, `mise trust`,
  `mise install --locked`.
- В разделе «Использование» описать `mise run dev`, адрес фронтенда
  `http://localhost:4200`, проверку API по `http://localhost:5248/health`
  и запуск всех проверок через `mise run check`.
- Пройти инструкцию из `README.md` на чистом клоне.

---

## 6. Волна 2 — дешёвые кросс-каттинги из dev-quality-gates

Всё это — после зелёной Волны 1, отдельными коммитами.

| Инструмент | Работа | Файлы |
|---|---|---|
| hk | pre-commit (staged), commit-msg (сообщение), pre-push (весь `check`) | `hk.pkl`, `mise.toml` (`hk` в `[tools]`) |
| betterleaks | секреты в staged/истории/PR | `.betterleaks.toml` (gitleaks-правила), пин `v1.9.0` (v2 — RC) |
| jactionlint | линт workflow + `dependabot.yml`, пины SHA (`--online`) | `ci.yml`, `dependabot.yml` |
| Dependabot | npm / nuget / github-actions + `cooldown` | `.github/dependabot.yml` |
| commitlint | Conventional Commits | `frontend/commitlint.config.mjs`, `@commitlint/cli` + `@commitlint/config-conventional` |
| Stylelint | CSS/SCSS | `frontend/.stylelintrc.json` |
| rumdl | Markdown (README) | `.rumdl.toml` |
| typos | опечатки | `_typos.toml` |
| agnix | линт `AGENTS.md` | `AGENTS.md` |
| OSV-Scanner | уязвимости в lockfile'ах, по расписанию | `osv-scanner.toml`, `.github/workflows/security.yml` |

### Порядок внедрения

1. Добавить в `mise run check` Stylelint для стилей фронтенда, rumdl для корневого
   `README.md`, typos и `agnix --strict` для `AGENTS.md`. npm-инструменты установить
   как devDependencies в `frontend/` и обновить существующий `package-lock.json`.
2. Настроить и активировать хуки hk по таблице ниже. Пример `hk.pkl` показывает
   только три шага: отдельно подключить betterleaks, .NET, commitlint и pre-push.
3. Добавить Dependabot, jactionlint, проверку диапазонов коммитов и сканирование
   секретов в CI. OSV запускать отдельным workflow.
4. Провести приёмку по разделу 9, затем обновить инструкции и проверить их
   на чистом клоне.

Фрагмент `hk.pkl` для hk 2.14.0:

```pkl
amends "hk:/Config.pkl"
import "hk:/Builtins.pkl"

steps {
  ["prettier"] = Builtins.prettier
  ["eslint"] = Builtins.eslint
  ["typos"] = Builtins.typos
}
```

`.github/dependabot.yml`:

```yaml
version: 2
updates:
  - package-ecosystem: npm
    directory: /frontend
    schedule: { interval: weekly }
    cooldown: { default-days: 7 }
    groups:
      minor-and-patch: { update-types: ["minor", "patch"] }
  - package-ecosystem: nuget
    directory: /backend
    schedule: { interval: weekly }
    cooldown: { default-days: 7 }
  - package-ecosystem: github-actions
    directory: /
    schedule: { interval: weekly }
    cooldown: { default-days: 7 }
```

`frontend/commitlint.config.mjs` разместить рядом с установленным npm-пресетом;
и хук, и CI должны запускать одну версию commitlint с этим конфигом:

```js
export default {
  extends: ['@commitlint/config-conventional'],
  rules: {
    'scope-empty': [2, 'never'],
    'type-enum': [2, 'always', ['feat', 'fix', 'refactor', 'test', 'docs', 'chore', 'ci', 'build', 'perf']],
  },
};
```

| Когда | Что проверять |
|---|---|
| `pre-commit` | Содержимое индекса Git: Prettier, ESLint, betterleaks, `dotnet format --include` и typos для соответствующих файлов. |
| `commit-msg` | Передать commitlint файл сообщения, полученный от Git (`--edit`). При запуске из `frontend/` передать абсолютный путь. |
| `pre-push` | Запустить `mise run check` целиком. |
| CI: push / PR | `mise run check`, commitlint по коммитам события, jactionlint и betterleaks (история в push, изменения PR в pull request). |
| CI: расписание / ручной запуск | В `security.yml` сканировать `frontend/package-lock.json` через OSV. Для .NET уже включён NuGet Audit; `packages.lock.json` в Git пока нет. |

Для commitlint в CI оставить `fetch-depth: 0`. При push в существующую ветку
передавать `--from` и `--to` из `before` и `after` события, при PR — из
`pull_request.base.sha` и `pull_request.head.sha`. При первом push новой ветки
`before` состоит из нулей: брать за начало диапазона общий предок `after` и
основной ветки. Не подставлять `origin/main` для обычного push в `main`: он
уже может указывать на `after`, и проверка пропустит все новые сообщения.

В jactionlint требовать полные SHA для собственных `ci.yml` и `security.yml`.
В `.github/workflows/hexlet-check.yml` Хекслет использует `@v7` и `@release`;
сам файл не менять. Согласовать исключение только из правила полных SHA для
этого пути, сохранив остальные проверки.

### Финальный шаг: README.md и AGENTS.md

- В `README.md` после `mise install --locked` указать проверенную команду
  активации хуков либо отметить, что они устанавливаются автоматически.
  Основной командой оставить `mise run check`; указать, что OSV запускается отдельно.
- В `AGENTS.md` кратко перечислить, что выполняется при коммите и перед push,
  и как локально повторить упавшую проверку. Сослаться на уже указанную команду
  `mise run check`, не дублировать формат коммитов.
- Пройти обновлённую инструкцию на чистом клоне: проверить вызов хуков самим
  Git, выполнить `mise run check` и зафиксировать результаты в отчёте.

---

## 7. Волна 3 — когда появится материал

| Инструмент | Когда | Ограничение |
|---|---|---|
| `mise daemons` (postgres/backend/frontend) | когда нужен локальный e2e | `experimental = true`, pitchfork ≥ 2.25, пин версии |
| Playwright + axe-core | когда есть e2e | MPL-2.0, часть WCAG |
| vacuum | когда появится `openapi.yaml` из TypeSpec | совместимость со Spectral ограничена |
| oasdiff | когда появится API-контракт | подкоманда: `oasdiff breaking base.yaml rev.yaml` |
| diff-cover | когда появятся тесты с coverage | нужен lcov/Cobertura |
| Knip | когда фронтенд разрастётся | только `--dependencies` |
| dependency-cruiser | когда появятся слои | только `no-circular`/запреты |
| StrykerJS | когда тесты станут осмысленными | changed-files, пустой `--mutate` = exit 1 |
| squawk | когда появятся SQL-миграции | PostgreSQL only |
| TypeSpec + generated-code gate | когда появится `api/` | `mise run generate && git diff --exit-code` |

### Daemons (черновик)

```toml
[settings]
experimental = true

[tools]
pitchfork = "2.36"        # точная версия фиксируется в mise.lock

[daemons.postgres]
preset = "postgres"
version = "18"
port = { auto = true, base = 5432 }

[daemons.backend]
run = "exec dotnet watch run --project backend/Backend.csproj --launch-profile http"
ready_port = 5248
depends = ["postgres"]

[daemons.frontend]
run = "exec npm start --prefix frontend"
ready_port = 4200
```

- `mise daemons start|stop|restart|status|logs|tui`, `mise daemons ls --json`.
- `auto = ["start", "stop"]` требует активированного шелла; тогда
  `experimental = true` ставить **глобально** (`mise settings experimental=true`),
  иначе `stop` не сработает при выходе из проекта.
- В CI daemons не нужны: Postgres — `services:`, фронтенд — Playwright `webServer`.

---

## 8. Что не берём и почему

| Инструмент | Причина |
|---|---|
| Oxlint + oxfmt | не линтят Angular-шаблоны |
| `tsc --noEmit` как единственный type-check | не проверяет шаблоны; `ng build` строже |
| size-limit | дублирует Angular budgets |
| syncpack | один npm-пакет |
| Trivy / Grype / Hadolint | нет Dockerfile/образов; Trivy был скомпрометирован в 2026 |
| TFLint / Kubeconform / ansible-lint | нет Terraform/K8s/Ansible |
| sqruff | нет SQL (вернётся вместе со squawk) |
| Conftest / easement / schemalens / database_consistency | нет своих policy, Go-моделей, ActiveRecord |
| publint / arethetypeswrong | ничего не публикуем |
| lychee | мало ссылок, зависимость от сети — позже |
| mise hooks `enter`/`cd` | побочные эффекты на каждый вход в каталог |
| Renovate | для GitHub-only достаточно Dependabot (решение пользователя) |

---

## 9. Проверка, что гейты умеют падать (пункт 7 ТЗ)

На временной ветке по одному нарушению; после каждого исходный файл восстановлен.

Волна 1 — для каждого нарушения запускался полный `mise run check`:

- [x] Prettier: лишние пробелы в `.ts` → `frontend:format`, код 1.
- [x] angular-eslint: `<img>` без `alt` → `frontend:lint`, `@angular-eslint/template/alt-text`, код 1.
- [x] .NET: неиспользуемая локальная переменная → `backend:build`, `CS0219` как ошибка, код 1.
- [x] `dotnet format`: неверный отступ → `backend:lint`, `WHITESPACE`, код 2.
- [x] xUnit smoke: удалён `/health` → `backend:smoke`, `404` вместо `200`, код 1.
- [x] Vitest smoke: изменён текст `<h1>` → `frontend:test`, несовпадение заголовка, код 1.

Волна 2 — проверки после подключения соответствующих инструментов:

- [ ] betterleaks: подготовить тестовое значение, соответствующее включённому
      правилу, затем удалить его только из рабочей копии. `pre-commit` должен
      отклонить содержимое индекса и сохранить незастейдженное изменение.
- [ ] commitlint: `feat(backend): add health endpoint` проходит; `update stuff`,
      `feat: add health endpoint` и `other(backend): add health endpoint` отклоняются.
      Проверить `commit-msg` и диапазоны CI для PR, первого push ветки и обычного
      push в `main`. Последний сценарий воспроизвести с парой SHA события, где
      ошибочный коммит не последний: CI должен заметить его без порчи основной ветки.
- [ ] jactionlint: в тестовой копии собственного workflow заменить полный SHA
      на `uses: actions/checkout@main` → отказ именно по правилу SHA.
- [ ] OSV: ручной запуск `security.yml` на временной ветке с тестовым npm
      lock-файлом с известной уязвимостью → отказ с идентификатором уязвимости.

Результат зафиксировать в отчёте: что проверено, что не удалось проверить
(например, из-за сети/токена/БД).

---

## 10. Риски и подводные камни

1. **.NET и общий `DOTNET_ROOT`.** mise ставит все SDK в один корень; `dotnet`
   сам выбирает SDK. Версию фиксировать `backend/global.json`, а не только
   `mise.toml`. Настройку `idiomatic_version_file_enable_tools = ["dotnet"]`
   держать в `[settings]` `mise.toml`, а не в `mise.local.toml` (он gitignored).
2. **`AnalysisLevel`.** Без пина обновление SDK может добавить правила и
   сломать сборку.
3. **`--no-build` и параллельные `depends`.** Цепочку «сборка → тест» задавать
   явно, иначе гонка.
4. **`[env]` коммитится.** Секреты — только `.env` + `_.file`, и только когда
   они появятся (Волна 3). Отсутствующий `.env` ломает команды на чистом клоне.
5. **`mise.lock`.** Без него CI тянет версии заново; с ним — `mise install --locked`
   автоматически через `mise-action`.
6. **`experimental = true`** (daemons) — API может меняться в любом релизе;
   пиновать mise и pitchfork.
7. **Сгенерированные файлы.** Исключать из линта/формата узко, с причиной;
   проверять `git diff --exit-code` после генерации.
8. **`hexlet-check.yml`** — не редактировать, не переименовывать, не удалять.
9. **Node/Angular версии.** Зафиксированы: Node 24 (LTS) по `engines` Angular 22.
10. **`ng lint`** появляется только после `ng add @angular-eslint/schematics`.
11. **`NuGetAudit` + `TreatWarningsAsErrors`.** Свежий шаблон тянет
    `coverlet.collector 6.0.4`; если появится NU1902/NU1903, сборка упадёт на
    пустом месте. Запасной вариант — `NuGetAuditMode=direct` и обновить пакет,
    а не глушить правило.
12. **Анализаторы на тестовом проекте.** `Directory.Build.props` из `backend/`
    распространяется и на `tests/`; `Health_endpoint_returns_ok` может получить
    CA1707 (подчёркивания). Запасной вариант — `backend/tests/Directory.Build.props`
    с узким `NoWarn` и комментарием, а не отключение анализаторов целиком.
13. **Локальный SDK 11 vs `global.json`.** Пока `mise install` не выполнен,
    голый `dotnet` скажет «SDK 10 не найден» — это ожидаемо, все команды через
    `mise run` / `mise exec`.
14. **`frontend:build` и `frontend:test` параллельно** пишут в `.angular/cache`.
    Обычно ок; если появится флейк в CI — добавить `frontend:test` зависимость
    от `frontend:build`.
15. **Prettier ignore.** `.prettierignore` ищется в текущем каталоге, поэтому
    для задачи с `dir = "frontend"` нужен `frontend/.prettierignore`.

---

## 11. Шпаргалка команд

```bash
# окружение
mise trust
mise install --locked

# разработка
mise run deps
mise run dev
mise run build        # backend + frontend без проверок

# проверки
mise run check
mise run fix

# отдельно
dotnet format --verify-no-changes
dotnet build -warnaserror
dotnet test --filter Category=Smoke
npx ng lint
npx prettier --check .
npx ng build
npx ng test --no-watch --no-progress

# daemons (Волна 3)
mise daemons start
mise daemons status
mise daemons logs
mise daemons stop
```

---

## 12. Вопросы, закрытые перед реализацией

| Вопрос | Ответ |
|---|---|
| Node для Angular 22 | `engines`: `^22.22.3 \|\| ^24.15.0 \|\| >=26.0.0` → `node = "24"` |
| .NET SDK | 10.0.404 (runtime 10.0.15); локально стоит 11.0.100 → нужен `mise install` |
| `sources`/`outputs` в hk-хуке | Работают: хук запускает задачу через `mise run` |
| Синтаксис `hk.pkl` | hk 2.14.0: `amends "hk:/Config.pkl"`, `import "hk:/Builtins.pkl"`, top-level `steps` |
| `oasdiff breaking` | Это подкоманда: `oasdiff breaking base.yaml rev.yaml` |
| Coverage у Vitest | `coverageThresholds` в `angular.json`, при провале exit code ≠ 0 |
| `mise run build` | Нужен, добавлен в `mise.toml` |

Осталось проверить на практике в Волне 3: точные флаги `diff-cover`,
`oasdiff` и поведение coverage на реальном коде.

## 13. Definition of Done (Волна 1)

- [x] `backend/` собирается, `/health` отвечает 200.
- [x] `backend/Backend.sln` объединяет `Backend` и `Backend.Tests`; `dotnet test`
      находит тесты без явного указания проекта.
- [x] `frontend/` собирается и открывается на `:4200`; бэкенд на `:5248` разрешает CORS для этого адреса.
- [x] По одному дымовому тесту на бэкенд и фронтенд, оба в `check`.
- [x] Линтеры подключены и падают на нарушениях.
- [x] `mise run check` — одна команда, зелёная на чистой копии проекта.
- [x] `mise run build` собирает обе части без линтинга и тестов.
- [x] `.github/workflows/ci.yml` вызывает `mise run check` на каждый push в ветку.
- [x] `hexlet-check.yml` не изменён.
- [x] `mise.toml`, `mise.lock`, `global.json`, `Directory.Build.props` в репозитории.
- [x] `AGENTS.md` сгенерирован через `/init`, сокращён, содержит правило коммитов.
- [x] В `README.md` описаны установка, локальный запуск и проверки; инструкция проверена на чистом клоне.
- [ ] Отчёт: что добавлено, что оставлено, что пропущено и почему, что не удалось проверить.
