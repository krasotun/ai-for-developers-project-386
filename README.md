# Календарь звонков

[![hexlet-check](https://github.com/krasotun/ai-for-developers-project-386/actions/workflows/hexlet-check.yml/badge.svg)](https://github.com/krasotun/ai-for-developers-project-386/actions)

Разработайте совместно с ИИ сервис для бронирования календаря

Учебный проект Хекслета: <https://ru.hexlet.io/programs/ai-for-developers>

Как это должно работать: <https://files.hexlet.app/a/2ipc5m>

## Стек

- Angular 22, Node.js 24, Vitest
- ASP.NET Core (.NET 10), xUnit, PostgreSQL 18
- TypeSpec → OpenAPI 3.0
- mise, hk, GitHub Actions

## Установка

Установите [mise](https://mise.jdx.dev/getting-started.html), затем выполните:

```bash
git clone https://github.com/krasotun/ai-for-developers-project-386.git
cd ai-for-developers-project-386
mise trust
mise install --locked
mise exec -- hk install --mise
```

Команда `mise install --locked` установит инструменты из `mise.lock`, затем
зависимости проекта через хук `postinstall`. Последняя команда активирует
Git-хуки в текущем клоне.

## Использование

### Локальный запуск

Из корня репозитория запустите PostgreSQL (Docker Compose), затем фронтенд и API:

```bash
docker compose up -d --wait
mise run dev
```

- Фронтенд: <http://localhost:4200>.
- Админка: <http://localhost:4200/admin>.
- Проверка API: <http://localhost:5248/health>.

Данные сохраняются в томе PostgreSQL; API применяет миграцию при запуске.
Для другой базы задайте строку подключения `ConnectionStrings__Calendar`.

### Проверки

HTTP-тесты создают и удаляют отдельные базы PostgreSQL. Запустите PostgreSQL
командой выше или задайте `CALENDAR_TEST_POSTGRES` (строка подключения к
служебной базе с правом `CREATEDB`).

Чтобы запустить сборку, линтеры и тесты обеих частей проекта, выполните
из корня репозитория:

```bash
mise run check
```

Контракт описан в `api/main.tsp`. `mise run generate-api` обновляет
`api/openapi.yaml` и сгенерированный код обеих частей: серверные
контрактные типы и контроллер в `backend/Generated/` (NSwag) и клиент
в `frontend/src/app/api/` (ng-openapi-gen). `mise run check` сравнивает
все три результата с повторной генерацией.

Браузерный сценарий запускает Angular и настоящий API через Playwright.
Для локального прогона на PostgreSQL из Docker Compose создайте отдельную пустую
базу и передайте её строку подключения:

```bash
docker compose exec postgres createdb -U postgres calendar_e2e
mise exec -- npm exec --prefix frontend -- playwright install chromium
export CALENDAR_E2E_POSTGRES='Host=localhost;Database=calendar_e2e;Username=postgres'
mise run frontend:e2e
docker compose exec postgres dropdb -U postgres calendar_e2e
```

Полный состав задач содержится в `mise.toml`. При коммите Git проверяет
подготовленные файлы и сообщение, перед push запускает `mise run check`.
В GitHub Actions дополнительно запускается браузерный сценарий и проверяются
workflow, конфигурация Dependabot, сообщения коммитов и история на секреты.
Dependabot еженедельно предлагает
обновления npm, NuGet и GitHub Actions с задержкой семь дней.

OSV-Scanner проверяет `frontend/package-lock.json` отдельно: по понедельникам
и вручную через **Actions → security → Run workflow**. Локальный запуск:

```bash
mise exec -- osv-scanner scan source --config=osv-scanner.toml \
  --lockfile=frontend/package-lock.json
```

План развития инструментов качества: [docs/quality-gates-plan.md](docs/quality-gates-plan.md).

### Целевой сценарий бронирования

1. Владелец создаёт тип встречи: указывает уникальный идентификатор, название,
   описание и длительность.
2. Гость без регистрации выбирает тип встречи и дату в календаре на ближайшие
   14 дней. Затем выбирает свободный слот нужной длительности и подтверждает
   запись.
3. В списке предстоящих встреч владельца появляется запись с названием типа
   встречи, датой, временем начала и окончания.

---

## Автоматические тесты Хекслета

Тесты запускаются на каждый коммит. За запуск отвечает файл
`.github/workflows/hexlet-check.yml` — не удаляйте и не переименовывайте ни его,
ни репозиторий.

## О Хекслете

[Хекслет](https://ru.hexlet.io/) — школа программирования: авторские программы
обучения с практикой, поддержкой наставников и реальными проектами, которые
остаются в резюме. Этот репозиторий — один из таких проектов.
