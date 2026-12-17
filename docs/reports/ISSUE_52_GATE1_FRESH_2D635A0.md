# Gate 1 · свежая проверка Helios / Meridian · Issue №52

**Серверная проверка — PASS на `2d635a0c7dee3c8146165b4554b30b1ab8d23136`. Общая приёмка Gate 1 — OPEN.** Автономная стыковка EGO относится к отдельной, пока несовместимой ветке. Общий Alpha RC остаётся NO-GO. [Issue №52](https://github.com/i-strannik-i/eternal-galaxy/issues/52)

## Серверная приёмка

Windows x64, .NET SDK 10.0.405, сборка Release. Все HTTP-прогоны стартовали на **loopback HTTPS**, с новым тестовым JSON-хранилищем и отдельным временным сертификатом. Stage `alpha`, auth `nickname`, `yandexConfigured=false`. Системный снимок, отчёты и команды приложены в [evidence](ISSUE_52_GATE1_FRESH_2D635A0/).

| Проверка | Результат |
| --- | --- |
| Release build и publish win-x64 | Exit 0. Сборка без предупреждений и ошибок. SHA-256 опубликованного локально DLL `39D4215DC67D2C8C8672CEC8DFC17523FE200DB5155D3CA575B104FD4ED59181`. |
| Полный Server.Tests | Exit 0, **234/234**, 0 пропущено. Включены 9 тестов HeliosSystemEphemerisTests: барицентрические пары, периоды AB и AB–C, орбита Selena-II, Hill radius Эгиды, масса и период Meridian, UTC clock, численная конечность координат на горизонте 3 000 лет. Проверка конечности снимка не заменяет историческое N-body исследование. |
| Авторизованный снимок Helios | Новый инстанс ответил на `/health`. Анонимный `GET /system/helios` вернул 401. Авторизованный снимок содержит 10 массивных тел. `MERIDIAN` имеет `massSolar=0`, `gravitationallyIntegrated=false` и период 26,6667 ч. UTC ticker увеличил `julianYearsFromEpoch`. |
| 18 классов / 4 зоны | Через HTTPS зарезервированы и отменены заявки для каждого класса из канонического каталога. Все 18 назначений соответствуют четырём зонам. У каждого слота был флаг `isDynamic`; после отмены слот освобождался. |
| 1000 / 1001 | В изолированное сохранение добавлены 999 копий активной тестовой записи с уникальными идентификаторами, вместе с исходной получилось 1 000 резерваций. Запрос №1001 получил место 1 в очереди без причала и пережил restart. После отстыковки первого корабля новый запрос получил освободившийся слот, число активных причалов осталось 1 000. Проверена ёмкость и логика очереди на синтетическом состоянии. |
| Обычный жизненный цикл заявки | Отмена, изоляция чужого борта, повтор того же RequestId, восстановление активной заявки после restart, стыковка и выход проверены на HTTPS. EGO overview возвращает реестр владельца. |
| Дополнительный smoke | Сессия, CharacterId, экономика стартового района и учебный груз «Керна» восстановились после restart. Контейнер принят один раз. Полный рейс **произведённого** ShipId остаётся отдельной проверкой. |

Для повторения запустить:

```powershell
dotnet build Server/EternalGalaxy.Server.csproj -c Release --nologo
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --nologo --logger "trx;LogFileName=issue52.trx"
dotnet publish Server/EternalGalaxy.Server.csproj -c Release -r win-x64 --self-contained false --output <temp>/publish --nologo
```

Скопировать `smoke.py`, `matrix.py`, `capacity.py`, `probe-snapshot.py` из [штатного набора Stage 01](ALPHA_LAUNCH_READINESS_2026-12-16/evidence/stage-01) в `<temp>` рядом с `publish`. В трёх запускающих скриптах использован тот же Windows build через `dotnet.exe <temp>/publish/EternalGalaxy.Server.dll` вместо apphost, поскольку SDK установлен в локальном каталоге Codex. Подложка, конфигурация классов и assertions сохранены. Для `matrix.py` задан `EG_AUDIT_SHIP_MATRIX=<worktree>/docs/02_GAMEPLAY/SHIP_CLASS_DIMENSIONS_0_1.json`. Из `<temp>` запущены `python smoke.py`, `python matrix.py`, `python capacity.py` и `python probe-snapshot.py smoke.py helios-snapshot.json`. Все четыре вернули 0.

## EG-030 · отдельная ветка EGO

| Проверка | Результат |
| --- | --- |
| Состав ветки | Проверен `78b40115cf81009b865bc8dab7011276927c3f9e`, отдельно от `2d635a0`. |
| Test compile на исходном SHA | FAIL: `MeridianDockingTests.cs:350 CS1519` и `:400 CS1513`. Новый тест оказался после закрывающей скобки класса. |
| Диагностика компиляции | Перенос одной скобки в локальной копии позволил прогнать **227/227** тестов, включая новую проверку EGO overview. Проверена диагностическая правка; исходный SHA по-прежнему не проходит test compile. |
| Dry merge с `2d635a0` | `git merge-tree --write-tree --name-only 2d635a0 78b4011` выявил конфликт в `Assets/Scripts/PlanetStart.cs`. Рабочие ветки не сливались. |
| Unity Play Mode | FAIL, exit 1. Временный Editor-валидатор авторизовал тестового пилота и купил один тестовый FIGHTER с выдачей в MERIDIAN_APPROACH. Окно Эскина оставалось закрытым. За 48 проверок статуса сервер зарегистрировал 7 чтений meridian/overview и 0 POST docking. Первый диагностический запуск был остановлен преждевременно на штатном 404 no-active-docking-order. Повтор учитывал этот статус и дождался таймаута без перехода к DOCKED. [Выдержки журнала](ISSUE_52_GATE1_FRESH_2D635A0/ego-unity-excerpt.txt). |

Штатные файлы клиента, серверный код, production конфигурации и сохранения не менялись. Typed warehouse volume catalog и route edges остаются отдельным этапом. Android-приёмка Stage 05 сохраняется согласно решению владельца. Для EG-030 нужен совместимый кандидат с исправленным тестовым деревом и доказанным автоматическим циклом, прежде чем объединять его с основной линией.
