# Календарь звонков

[![hexlet-check](https://github.com/krasotun/ai-for-developers-project-386/actions/workflows/hexlet-check.yml/badge.svg)](https://github.com/krasotun/ai-for-developers-project-386/actions)

Разработайте совместно с ИИ сервис для бронирования календаря

Учебный проект Хекслета: <https://ru.hexlet.io/programs/ai-for-developers>

Как это должно работать: <https://files.hexlet.app/a/2ipc5m>

## Стек

- Angular 22, Node.js 24, Vitest
- ASP.NET Core (.NET 10), xUnit
- mise, hk, GitHub Actions

TypeSpec → OpenAPI 3.0 и PostgreSQL запланированы для следующих этапов.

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

Из корня репозитория запустите фронтенд и API:

```bash
mise run dev
```

- Фронтенд: <http://localhost:4200>.
- Проверка API: <http://localhost:5248/health>.

### Проверки

Чтобы запустить сборку, линтеры и тесты обеих частей проекта, выполните
из корня репозитория:

```bash
mise run check
```

Полный состав задач содержится в `mise.toml`. При коммите Git проверяет
подготовленные файлы и сообщение, перед push запускает `mise run check`.
В GitHub Actions дополнительно проверяются workflow, конфигурация Dependabot,
сообщения коммитов и история на секреты. Dependabot еженедельно предлагает
обновления npm, NuGet и GitHub Actions с задержкой семь дней.

OSV-Scanner проверяет `frontend/package-lock.json` отдельно: по понедельникам
и вручную через **Actions → security → Run workflow**. Локальный запуск:

```bash
mise exec -- osv-scanner scan source --config=osv-scanner.toml \
  --lockfile=frontend/package-lock.json
```

План развития инструментов качества: [docs/quality-gates-plan.md](docs/quality-gates-plan.md).

### Целевой сценарий бронирования

1. Владелец создаёт тип встречи: указывает название, описание и длительность.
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
