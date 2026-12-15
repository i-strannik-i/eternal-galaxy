# Тестирование производства модулей 0.2

Дата: 15 декабря 2026 года. Среда: Windows x64, .NET SDK 10.0.404, net10.0. Команды запущены из корня репозитория. `dotnet` в командах обозначает исполняемый файл SDK по адресу `C:/Users/stran/AppData/Local/Packages/OpenAI.Codex_2p2nqsd0c76g0/LocalCache/Local/EternalGalaxy/DotNet10/dotnet.exe`. В репозитории обнаружен один серверный тестовый проект, `Server.Tests/EternalGalaxy.Server.Tests.csproj`. Он включает системные, Ledger, интеграционные HTTP и тесты производственного хоста.

## Итоговые прогоны

Проверенный SHA: `dc8d7f21d176eb52b3a0dd9ff3941e9925e51c72`. Последовательность: целевой Debug, полный Debug, Release-сборка, полный Release.

| Запуск и конфигурация | Целевой проект | Прошли | Провалились | Пропущены | Итог |
| --- | --- | ---: | ---: | ---: | --- |
| Целевой Debug | EternalGalaxy.Server.Tests | 38 | 0 | 0 | PASS |
| Полный Debug | EternalGalaxy.Server.Tests | 206 | 0 | 0 | PASS |
| Полный Release после сборки | EternalGalaxy.Server.Tests | 206 | 0 | 0 | PASS |

```powershell
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Debug --no-restore --filter 'FullyQualifiedName~ShipModuleFittingProductionTests|FullyQualifiedName~ShipProductionTests' --results-directory 'C:/Users/stran/.codex/worktrees/module-production-validation/validation-results' --logger 'trx;LogFileName=module-production-targeted.trx'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Debug --no-restore --no-build --results-directory 'C:/Users/stran/.codex/worktrees/module-production-validation/validation-results' --logger 'trx;LogFileName=module-production-full-debug.trx'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --no-restore --no-build --results-directory 'C:/Users/stran/.codex/worktrees/module-production-validation/validation-results' --logger 'trx;LogFileName=module-production-full-release.trx'
```

Во всех трёх TRX четыре случая `FailedModuleOutputCreditRemainsPendingAndRetriesWithoutRepeatingInputs` выполнены успешно. Проверены конфликт категории и единицы, переполнение количества и старое FAILED-сохранение. Повторный отказ сохраняет тики и не добавляет дубликат перехода OUTPUT_PENDING. Другой заказ занимает освобождённый слот. Успешная выдача подтверждена одним CREDIT по ожидаемому RequestId, правильными категорией, единицей и количеством, неизменной ревизией израсходованного чертежа, отсутствием повторного списания и проверкой инвариантов.

Другие регрессии проверяют недостаток BOM, отсутствующий, чужой и недействительный чертёж, повторный RequestId и конфликт payload, конкурирующие запросы и тики, приостановку и смену адресов, потерю допуска, частично применённый входной candidate-copy, сбой сохранения, защищённые маршруты модульных заказов и цепочку выпуска с установкой и снятием.

| Локальный TRX | SHA-256 |
| --- | --- |
| `module-production-targeted.trx` | `28065B5BB8554C795919501A34B5A92C97FC61A8E99F6F9C25299E07689D2DAD` |
| `module-production-full-debug.trx` | `29407BA25F54F49644327BFADE77B844F0B288FE91E26B7E7BADC5318CEA50AA` |
| `module-production-full-release.trx` | `AD35AAEFF0438C6693DA1E8FBACC19F46A299DE77B2C85ABF7A60946B056F625` |

## Предыдущие запуски

Все команды в таблице запускали `Server.Tests/EternalGalaxy.Server.Tests.csproj`. Для трёх промежуточных прогонов рабочие изменения ещё не были закоммичены, поэтому указан HEAD до этих изменений.

| SHA / состояние | Команда после `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj` | Прошли / провалились / пропущены | Итог |
| --- | --- | --- | --- |
| `3b764eaca72ceca60b79ccf85272a1d5db46c7ee` | `-c Debug --no-restore` | 0 / 0 / 0 | Сборка не прошла, 2 × CS1656 в серверном цикле. Тесты не стартовали. |
| `1751f9757450118cd660490c216c89c8a3ce2c37` + рабочие изменения | `-c Debug --no-restore --filter FullyQualifiedName~ShipModuleFittingProductionTests` | 0 / 0 / 0 | Сборка тестов не прошла, CS0051 в новом параметризованном тесте. Исправлен тип параметра. |
| `1751f9757450118cd660490c216c89c8a3ce2c37` + рабочие изменения | `-c Debug --no-restore --filter FullyQualifiedName~ShipModuleFittingProductionTests` | 0 / 18 / 0 | Общая оснастка завершалась с NullReferenceException после создания персонажа с дублирующим именем. |
| `1751f9757450118cd660490c216c89c8a3ce2c37` + рабочие изменения | `-c Debug --no-restore --filter FullyQualifiedName~ShipModuleFittingProductionTests` | 17 / 1 / 0 | Ошибка `hangar-inventory-definition-conflict` в оснастке ангара, исправлен адрес пополнения. |
| `42c6eadb8185abd86510f329aed7745bb8c032ff` | `--configuration Debug --no-restore --filter 'FullyQualifiedName~ShipModuleFittingProductionTests|FullyQualifiedName~ShipProductionTests' --logger 'trx;LogFileName=module-production-targeted.trx'` | 38 / 0 / 0 | PASS |
| `42c6eadb8185abd86510f329aed7745bb8c032ff` | `--configuration Debug --no-restore --no-build --logger 'trx;LogFileName=module-production-full-debug.trx'` | 206 / 0 / 0 | PASS |
| `42c6eadb8185abd86510f329aed7745bb8c032ff` | `--configuration Release --no-restore --no-build --logger 'trx;LogFileName=module-production-full-release.trx'` | 206 / 0 / 0 | PASS после первичной Release-сборки. |

## Форматирование

Команды ниже первоначально вернули WHITESPACE (код 1) для затронутых файлов. На проверенном SHA после форматирования обе команды вернули код 0. Первый параллельный запуск проверки тестового проекта выдал общее предупреждение загрузки рабочего пространства. Отдельный повтор после сборок завершился без диагностических сообщений. Изменения прошли `git diff --check`.

```powershell
dotnet format whitespace Server/EternalGalaxy.Server.csproj --no-restore --verify-no-changes --include Server/AccountStore.ModuleProduction.cs Server/ResourceLedger.cs
dotnet format whitespace Server.Tests/EternalGalaxy.Server.Tests.csproj --no-restore --verify-no-changes --include Server.Tests/ShipModuleFittingProductionTests.cs Server.Tests/ShipProductionTests.cs
```
