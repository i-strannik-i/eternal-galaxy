# Аудит интеграции 1.0

**Дата:** 10 декабря 2026 года. **Снимок исходников:** `0dc216efd134bf0a2e1d59099057b6ac2c6824b3`, ветка `integration/eternal-galaxy-unified-review`. **Цель:** проверить состав Draft PR #36 и границы приёмки.

## Состав по истории и дереву файлов

| Компонент | Доказательство | Состояние |
| --- | --- | --- |
| New Eden foundation | `175df476cd293bd559e8c2a45e651b4f13624e5a` достижим из интеграции. Сохранены DEM, гидрология, GeoJSON, маски Resources и проектные настройки | Код и данные прототипа включены. Концепция физической компоновки 0.2 утверждена. Координатная геометрия 0.3, partition 0.7 и перенос группы 5 остаются кандидатами. 1° DEM даёт макрооснову. |
| New Eden economy | `7d233a7e` достижим, в дереве есть `Server/NewEdenEconomy.cs`, `Server/AccountStore.cs`, серверный цикл и тесты | Серверные операции и фоновый тик проверены тестами. Прежний Unity-клиент сетевой альфы относится к историческому срезу. |
| Authentication Alpha/Beta | #38, merge `2cbc5b1393111824b65a8e2b7ac25404ed7844a9`. Сверены изменения `Server/Program.cs` и `NewEdenApiIntegrationTests.cs` | Сервер ограничивает фазы. Ник в Alpha, Yandex endpoints предназначены для Beta. HTTP-тесты проходят. Живой OAuth и миграция остаются отдельными проверками. |
| Corporate System и Auth docs | #39, merge `235faa6caec75b2190dafc4e45c08ef4fd26ffb3`. В дереве [Corporate System](../02_GAMEPLAY/CORPORATE_SYSTEM.md) и [Alpha/Beta](../04_TECHNICAL/AUTHENTICATION_ALPHA_BETA_1_0.md) | Спецификации включены. В Corporate System согласованные правила и открытые параметры отмечены в первоисточнике. |
| Physical Logistics 1.0 | #40, merge `0dc216efd134bf0a2e1d59099057b6ac2c6824b3`. Есть `NewEdenLogistics.cs`, `NewEdenNpcRegistry.cs`, дополнения API/экономики, 21 логистический и NPC-тест | Серверный маршрут симулируется от карьера до принятия на склад и входного буфера. Визуальные контейнеры, физическое движение и проверка LAN остаются открытыми. #37 расходится и конфликтует с текущей веткой. |
| Corporate Registry 0.1 | #41, head `ae56e1b632ebc298f9bda237fd972e61fcce406a` вне истории. Сравнение от общего предка выявило семь файлов, включая `Server/CorporateSystem.cs`, API, тесты и описание реализации. В интеграционном дереве отсутствуют файл реестра и новые registry endpoints | Кандидат в открытом PR. `git merge-tree --write-tree` на снимке завершился без конфликтов. Merge не выполнен. |
| Unity importer | `Assets/Editor/World/NewEdenTerrainGridImporter.cs`, `NewEdenTerrainGridAsset.cs`, [спецификация](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md) | Editor-инструмент импорта 1° сетки есть в коде. Запуск меню импорта в Unity в этом аудите не выполнялся. |
| New Eden preview | `NewEdenPlanetPreview.unity`, `NewEdenPlanetPreview_Group5RelocationCandidate.unity`, `NewEdenPlanetTopologyPreview.cs`, `NewEdenPlanetTransportTest.cs` | Базовая и отдельная relocation preview-сцены присутствуют. Технический прототип глобуса с временным транспортом, без интеграции сетевой альфы. |
| Offline Android pipeline | `.github/workflows/new-eden-offline-android.yml`, `Assets/Editor/World/NewEdenAndroidBuild.cs` и `EditorBuildSettings.asset` | Unity 6000.0.77f1, ARM64/IL2CPP, в Build Settings выбрана на relocation preview. APK пишется в `Build/`. Шаг освобождения диска уже присутствует. |
| Дополнительные примитивы | `CityDefinition.cs`, `PopulationAccounting.cs`, `PopulationLedger.cs`, `LanPairingCode.cs`, `LanServerProof.cs` | Учет населения и городов в виде подготовительных компонентов. Общие LAN-исходники связаны с серверным .csproj. Присутствие исходников не подтверждает сквозной игровой сценарий. |

[Аудит веток и PR](REPOSITORY_BRANCH_AUDIT_1_0.md) содержит полный инвентарь. PR #36 открыт Draft и на момент снимка направлен в `main`.

## Матрица проверок

| Компонент | Проверка | Результат |
| --- | --- | --- |
| Server | `dotnet build Server/EternalGalaxy.Server.csproj -c Release` | Локально Windows, SDK 10.0.405. Успешно, 0 ошибок, 0 предупреждений. |
| Server.Tests | `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release` | 55/55, без пропусков. |
| Economy | `NewEdenEconomyTests` | 31/31 внутри общего прогона. |
| API | `NewEdenApiIntegrationTests` | 3/3 в локальном HTTP TestServer. Живой Yandex ID и LAN в этот прогон не входят. |
| Logistics / NPC | `NewEdenLogisticsTests`, `NewEdenNpcRegistryTests` | 19/19 и 2/2. |
| Windows | `dotnet publish Server/EternalGalaxy.Server.csproj -c Release -r win-x64 --self-contained false` | Windows x64 сервер опубликован локально в отдельный временный каталог. Unity Windows Player не собран. |
| Android | GameCI, [успешный APK](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48513392351) | Базовый `175df47`, артефакт `NewEden-Offline-Android-APK`. Прогон предшествует интеграции #38–#40. |
| Unity Editor | Версия, manifest, build scenes, ссылки MonoBehaviour и метаданные | Статическая сверка выполнена. Для редакторной компиляции требуется 6000.0.77f1. Локально установлен 6000.6.12f1. Проект не обновлялся и не открывался другой версией. |
| Unity Play Mode | Запуск обеих preview-сцен | В текущей ревизии не проверялся. |
| Физический Android | Физический ARM64-телефон | Установка, управление и производительность не подтверждены. |
| Topology | Шесть команд геоданных из topology workflow и `python -m unittest discover -s scripts/world -p "test_*.py"` | 24/24 unit tests. 64 800 центров 1° без расхождений, обе маски воспроизводятся. Диагностика сохраняет 5 пересечений footprint Таргона и группы 5 в исходных данных. Relocation уменьшает конфликты в отдельной маске. |
| GitHub Actions | [PR #36 на исходном SHA аудита](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48517552747) | Серверные прогоны Linux и Windows прошли. CI ветки топологии на том же раннем SHA имеет [успех topology](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48513392390) и отдельный неуспешный серверный прогон другого PR. |

История предыдущей сетевой альфы и её проверок хранится в [отчёте LAN](../03_WORLD/NEW_EDEN/LAN_INTEGRATION_TEST_REPORT.md). Результаты этой альфы относятся к её SHA.

## Условия приёмки PR #36

1. Сверить машинные проверки с актуальным SHA и получить APK интеграционной ветки.
2. Запустить закреплённый Unity Editor, импорт DEM и обе preview-сцены в Play Mode. Отдельно решить судьбу трёх прежних сцен с отсутствующими скриптами.
3. Установить APK на физическое ARM64-устройство и проверить запуск, касания, зум и оба транспорта. При необходимости отдельно собрать Unity Player для Windows.
4. Рассмотреть #41 отдельно. Перед включением Beta проверить OAuth в целевой конфигурации и процедуру миграции.
5. Согласовать кандидатный слой физической карты перед работами, которые используют его как канон.
