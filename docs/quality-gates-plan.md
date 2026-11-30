# План развития проверок качества

Документ содержит незавершённые работы и решения, влияющие на следующие изменения.
Текущие команды описаны в `README.md`, задачи — в `mise.toml`, хуки — в `hk.pkl`.

## Подключённые проверки

| Инструмент                     | Что делает                                                                                                                                                                                                                            | Включён                    |
| ------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------- |
| TypeSpec + generated-code gate | `mise run generate-api` обновляет `api/openapi.yaml`, `backend/Generated/CalendarApi.cs` (NSwag) и `frontend/src/app/api/` (ng-openapi-gen); `mise run check:contract` генерирует всё во временный каталог и сравнивает с рабочим деревом | в составе `mise run check` |

## Следующие работы

Подключай инструмент только после наступления условия из таблицы.

| Инструмент            | Условие                                                             | Ограничение                                                                                 |
| --------------------- | ------------------------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| `mise daemons`        | когда для локального e2e понадобятся PostgreSQL, backend и frontend | `experimental = true`, pitchfork ≥ 2.25, пин версии                                         |
| Playwright + axe-core | когда появятся e2e-сценарии                                         | MPL-2.0, часть WCAG                                                                         |
| vacuum                | когда TypeSpec сгенерирует `openapi.yaml`                           | совместимость со Spectral ограничена                                                        |
| oasdiff               | когда появится API-контракт                                         | команда: `oasdiff breaking base.yaml rev.yaml`                                              |
| diff-cover            | когда тесты начнут публиковать coverage                             | нужен lcov или Cobertura                                                                    |
| Knip                  | когда фронтенд разрастётся                                          | только `--dependencies`: свойства из шаблонов дают ложные срабатывания                      |
| dependency-cruiser    | когда появятся слои                                                 | только `no-circular` и явные запреты; `no-orphans` ложно ругается на компоненты из шаблонов |
| StrykerJS             | когда тесты станут осмысленными                                     | changed-files; пустой `--mutate` возвращает код 1                                           |
| squawk                | когда появятся SQL-миграции                                         | PostgreSQL only                                                                             |

### Локальные daemons

Ниже — фрагменты для добавления в `mise.toml`, а не замена текущей конфигурации.
Версия pitchfork фиксируется в `mise.lock`.

```toml
[settings]
experimental = true

[tools]
pitchfork = "2.36"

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

Управление: `mise daemons start|stop|restart|status|logs|tui`, список в JSON —
`mise daemons ls --json`.

- `auto = ["start", "stop"]` требует активированного шелла. Тогда `experimental = true`
  нужно установить глобально через `mise settings experimental=true`, иначе `stop`
  не сработает при выходе из проекта.
- В CI daemons не нужны: PostgreSQL подключается через `services:`, фронтенд — через
  Playwright `webServer`.

## Осознанно не подключаем

| Инструмент                                              | Причина                                                  |
| ------------------------------------------------------- | -------------------------------------------------------- |
| Oxlint + oxfmt                                          | не линтят Angular-шаблоны                                |
| `tsc --noEmit` как единственный type-check              | не проверяет шаблоны; `ng build` строже                  |
| size-limit                                              | дублирует Angular budgets                                |
| syncpack                                                | в репозитории один npm-пакет                             |
| Trivy / Grype / Hadolint                                | нет Dockerfile и образов                                 |
| TFLint / Kubeconform / ansible-lint                     | нет Terraform, Kubernetes и Ansible                      |
| sqruff                                                  | нет SQL; вернётся вместе с squawk при появлении миграций |
| Conftest / easement / schemalens / database_consistency | нет своих policy, Go-моделей и ActiveRecord              |
| publint / arethetypeswrong                              | пакеты не публикуются                                    |
| lychee                                                  | мало ссылок, зависимость от сети                         |
| mise hooks `enter` / `cd`                               | побочные эффекты на каждый вход в каталог                |
| Renovate                                                | для GitHub-only достаточно Dependabot                    |

## Приёмка новых проверок

- Проверь не только успешный запуск, но и отказ на временном нарушении. После проверки
  удали тестовое нарушение и убедись, что рабочее дерево содержит только нужные изменения.
- Зафиксируй в описании изменения команду, наблюдаемый результат и всё, что не удалось
  проверить из-за сети, токена или внешних сервисов.
- При появлении флейка между `frontend:build` и `frontend:test` из-за `.angular/cache`
  добавь тестам зависимость от сборки.
