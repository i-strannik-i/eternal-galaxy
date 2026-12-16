# ETERNAL GALAXY · интеграционный кандидат Flight Test 0.2.20

**15 декабря 2026 года · Windows x64, .NET SDK 10.0.405, Unity 6000.0.77f1**

Ветка `integration/flight-module-candidate-2026-12-15` объединяет лётную линию и подтверждённую ветку восстановления модульного производства. [Полный аудит](FULL_PROJECT_AUDIT_2026-12-15.md) · [PR #55](https://github.com/i-strannik-i/eternal-galaxy/pull/55)

## Разрешение конфликтов

- Объединение [17ce21b](https://github.com/i-strannik-i/eternal-galaxy/commit/17ce21b3df300e30aad4953d33cfd691fdbb8f5b) связало обе линии общим кандидатом. В пяти серверных файлах уже присутствовала общая логика восстановления выдачи. Сохранена её версия с планетарными производственными площадками, API Новой Эдем и состоянием заказов из лётной ветки.
- В трёх документах сохранены результаты обеих линий. Спецификации модулей, fitting и отчёты серверной проверки теперь находятся в кандидате.
- Контрольное сравнение `Server` и `Server.Tests` с лётным SHA `2031aed` показывает одинаковое содержимое. Повторный прогон проверяет именно объединённое дерево.

## Результаты кандидата

| Проверка | Результат |
| --- | --- |
| Release-сборка и полный `Server.Tests` | 226 прошли, 0 упали, 0 пропущены. Покрыты восстановление выдачи, fitting, планетарная промышленность, Гелиос и станционная логистика. |
| Топология Новой Эдем | DEM и обе маски совпали с контрольными данными. 24/24 unit tests. |
| Unity с локальным сервером кандидата | PASS. Новый профиль на чистом локальном JSON, серверная сессия и счётчик присутствия, обзор Гелиоса и тестовый сценарий перевозок. Локальный хост запущен в Development на loopback. Контрольный запрос подтвердил, что Production отклоняет обычный HTTP-вход. |
| Unity Play Mode офлайн | PASS. Выбор скорости, разгон, пролёт через склон, посадка, выход пилота и повторный взлёт. |
| Windows x64 | Сборка Flight Test 0.2.20 завершилась с кодом 0. Далее валидатор Unity проверил сцены и повторный импорт DEM. |
| Android APK | Подписан Android Debug по схеме v2. Проверены ARM64, package ID, версия 0.2.20 и код 23. SHA-256 `D19E03BCF2A084167C715277D61D58D101B92CAA587365DF805CA14BC64C6B1A`. |
| BlueStacks | Попытка обновить через ADB вернула `Connect error for write: closed`. В эмуляторе на момент проверки оставалась 0.2.19. |

## Локальная приёмка

С 16 декабря 2026 года сборки и проверки проекта выполняются локально. В ветке кандидата конфигурации GitHub Actions удалены. Результаты публикуются в отчёте и PR с SHA проверенного коммита, версиями инструментов и контрольной суммой сборки.

Из корня проекта запустите .NET 10 SDK и Python 3:

```powershell
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release
python scripts/world/validate_new_eden_topology.py
python scripts/world/build_new_eden_topology_mask.py --check
python scripts/world/audit_new_eden_topology_connectivity.py
python scripts/world/audit_targon_island_group_5.py
python scripts/world/build_new_eden_group5_relocation_candidate.py --check
python scripts/world/audit_new_eden_topology_connectivity.py Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json
python -m unittest discover -s scripts/world -p 'test_*.py'
```

В Unity 6000.0.77f1 используйте следующие методы из корня проекта. Укажите путь к Unity в переменной `$unity`.

```powershell
& $unity -batchmode -quit -projectPath $PWD.Path -executeMethod EternalGalaxy.Editor.World.UnityValidation.Validate -logFile UnityValidate.log
& $unity -batchmode -projectPath $PWD.Path -executeMethod HeliosSurveyPlayModeValidation.Run -logFile UnityPlayMode.log
& $unity -batchmode -quit -projectPath $PWD.Path -executeMethod EternalGalaxy.Editor.World.UnityValidation.BuildWindowsIntegrationCandidate -logFile UnityWindows.log
& $unity -batchmode -quit -buildTarget Android -projectPath $PWD.Path -executeMethod EternalGalaxy.Editor.NewEdenAndroidBuild.BuildIntegrationCandidate -logFile UnityAndroid.log
```

Проверяйте код завершения и журнал каждой команды. Для проверки APK после сборки используйте `aapt dump badging`, `apksigner verify --verbose` и `Get-FileHash -Algorithm SHA256`. Мобильная приёмка требует запуска именно этого APK и прохождения сценариев на BlueStacks и физическом ARM64 Android.

Для перехода на локальную приёмку повторно выполнены 226 серверных и 24 топологических теста. Проверки Unity и сборки в таблице относятся к исходному прогону кандидата. Изменения этого перехода затрагивают только конфигурации workflow и документацию.
