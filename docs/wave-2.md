# Приёмка Волны 2 — 29 ноября 2026

`mise run check` прошёл после каждого шага и на чистом локальном клоне.
В клоне `mise install --locked` восстановил зависимости из npm и NuGet,
`mise exec -- hk install --mise` зарегистрировал три хука Git. Сборка .NET
завершилась без предупреждений, xUnit и Vitest выполнили по одному тесту.

| Проверка | Наблюдаемый результат |
| --- | --- |
| Stylelint, rumdl, typos, agnix | Включены в `check`. Пустой SCSS, ошибки Markdown и тестовая опечатка отклонены. `agnix --strict AGENTS.md`: 0 ошибок и предупреждений. |
| Частично подготовленные файлы | Betterleaks остановил `git commit`, когда тестовый токен был только в индексе. Хеш staged-файла и исправленная рабочая копия после отказа сохранились. Prettier, Angular ESLint и `dotnet format` также отклонили нарушения, оставленные только в индексе. |
| `commit-msg` | `feat(backend): add health endpoint` принят. `update stuff`, сообщение без scope и тип `other` отклонены самим Git через commitlint. |
| `pre-push` | При `git push` в именованный remote выполнен полный `mise run check`. При push напрямую по абсолютному пути в локальный bare-репозиторий hk 2.14.0 не смог вычислить диапазон; тот же репозиторий как именованный remote сработал. |
| Диапазоны CI | Скрипт workflow запущен с SHA для PR, первого push ветки и обычного push в `main`. Во всех трёх случаях обнаружен ошибочный **промежуточный** коммит. Для обычного push `origin/main` уже указывал на новую вершину. Корректный диапазон принят. |
| jactionlint и Dependabot | `jactionlint --online` прошёл. Замена SHA на `actions/checkout@main` в копии `ci.yml` дала код 1, правило `unpinned-uses`. Для файла Хекслета через `paths` отключено только правило `unpinned-uses`; сам файл не менялся. Настроены еженедельные обновления npm, NuGet и Actions с задержкой семь дней. |
| GitHub Actions | [CI на первом push временной ветки](https://github.com/krasotun/ai-for-developers-project-386/actions/runs/46267049582) и [CI на push шести коммитов в `main`](https://github.com/krasotun/ai-for-developers-project-386/actions/runs/46267324992) прошли на Ubuntu: `check`, jactionlint, commitlint и сканирование истории betterleaks. |
| OSV локально | Рабочий lock-файл: 609 пакетов, находок нет. На тестовом `lodash@4.17.20` та же команда завершилась с кодом 1 и четырьмя находками, включая `GHSA-35jh-r3h4-6jhm`. Тестовой зависимости в основной ветке нет. |
| OSV в GitHub Actions | [Ручной запуск на `acceptance/wave2-osv-a6596a7`](https://github.com/krasotun/ai-for-developers-project-386/actions/runs/46267326717) ожидаемо завершился с кодом 1 на шаге сканирования: четыре уязвимости в `lodash@4.17.20`, включая `GHSA-35jh-r3h4-6jhm`. |

OSV запускается отдельно от `check`. Для .NET действует NuGet Audit:
`packages.lock.json` в репозитории нет. Инструменты Волны 3 не подключались.
