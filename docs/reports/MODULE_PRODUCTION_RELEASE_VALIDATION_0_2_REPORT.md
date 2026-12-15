# Release-проверка производства модулей 0.2

Дата: 15 декабря 2026 года. Ветка: `codex/module-production-output-recovery-validation-0-2`. Проверенный SHA исходников и тестов: `dc8d7f21d176eb52b3a0dd9ff3941e9925e51c72`. База: `3b764eaca72ceca60b79ccf85272a1d5db46c7ee`.

## Среда, Restore и Build

Windows x64, Windows NT 10.0.26300.0, .NET SDK 10.0.404, net10.0. В репозитории отсутствует global.json. Настройка CI требует SDK 10.0.x. Из корня репозитория использован `dotnet.exe` по адресу `C:/Users/stran/AppData/Local/Packages/OpenAI.Codex_2p2nqsd0c76g0/LocalCache/Local/EternalGalaxy/DotNet10/dotnet.exe`.

```powershell
dotnet --version
dotnet restore Server.Tests/EternalGalaxy.Server.Tests.csproj
dotnet build Server/EternalGalaxy.Server.csproj --configuration Release --no-restore
dotnet build Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --no-restore --no-build --results-directory 'C:/Users/stran/.codex/worktrees/module-production-validation/validation-results' --logger 'trx;LogFileName=module-production-full-release.trx'
```

| Этап | Результат |
| --- | --- |
| Restore обоих проектов | PASS. Первичный restore на исходном состоянии восстановил оба проекта. Итоговый restore подтвердил, что зависимости обоих проектов актуальны. |
| Серверный Release build | PASS. 0 предупреждений, 0 ошибок. |
| Release build тестового проекта | PASS. 0 предупреждений, 0 ошибок. |
| Полный тестовый прогон после обеих Release-сборок | PASS. 206 прошли, 0 провалились, 0 пропущены. Выполнены все тесты проекта непосредственно из Release-вывода. |

Целевой и первичный полный Debug-наборы на том же SHA прошли 38/38 и 206/206 до сборки. На предварительном коммите `42c6eadb8185abd86510f329aed7745bb8c032ff` обе Release-сборки также прошли с 0 предупреждений и 0 ошибок, затем полный Release-набор прошёл 206/206. После форматирования вся последовательность была запущена заново и результаты получены независимо. Команды предварительных тестов и SHA-256 итоговых TRX приведены в [отчёте о тестировании](MODULE_PRODUCTION_TESTS_0_2_REPORT.md).

## Границы проверки

Подтверждена локальная серверная проверка на синтетических сохранениях, включая тесты HTTP-хоста и Resource Ledger. Production migration выключена. Полноценный игровой запуск на «Меридиане» требует согласованных параметров площадки и снабжения. GitHub Actions, живые сохранения и Unity находятся за пределами этого прохода. По политике снятия энергоядра и ограничениям файлового хранилища см. [остаточные риски аудита](MODULE_PRODUCTION_FULL_AUDIT_0_2_REPORT.md#пробелы-в-покрытии-и-остаточные-риски).

Ветка содержит исходный коммит, аудит, правки, тесты, форматирование и отчёты. После проверенного SHA добавлена только документация. PR и merge отсутствуют. Исходная ветка, main и ветки integration не являются целями публикации.
