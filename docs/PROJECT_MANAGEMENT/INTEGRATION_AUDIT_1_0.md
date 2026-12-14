# Аудит интеграции 1.0

**Дата** — 10 декабря 2026 года. **Снимок исходников** — `72b21da858f98a835da1199496bbbc8ff6a48c4a`, ветка `integration/eternal-galaxy-unified-review`. **Цель** — проверить состав Draft PR #36 и границы приёмки.

## Состав по истории и дереву файлов

| Компонент | Доказательство | Состояние |
| --- | --- | --- |
| New Eden foundation | `175df476cd293bd559e8c2a45e651b4f13624e5a` достижим из интеграции. Сохранены DEM, гидрология, GeoJSON, маски Resources и проектные настройки | Код и данные прототипа включены. Концепция физической компоновки 0.2 утверждена. Координатная геометрия 0.3, partition 0.7 и перенос группы 5 остаются кандидатами. 1° DEM даёт макрооснову. |
| New Eden economy | `7d233a7e` достижим, в дереве есть `Server/NewEdenEconomy.cs`, `Server/AccountStore.cs`, серверный цикл и тесты | Серверные операции и фоновый тик проверены тестами. Прежний Unity-клиент сетевой альфы относится к историческому срезу. |
| Authentication Alpha/Beta | #38, merge `2cbc5b1393111824b65a8e2b7ac25404ed7844a9`. Сверены изменения `Server/Program.cs` и `NewEdenApiIntegrationTests.cs` | Сервер ограничивает фазы. Ник в Alpha, Yandex endpoints предназначены для Beta. HTTP-тесты проходят. Живой OAuth и миграция остаются отдельными проверками. |
| Corporate System и Auth docs | #39, merge `235faa6caec75b2190dafc4e45c08ef4fd26ffb3`. В дереве [Corporate System](../02_GAMEPLAY/CORPORATE_SYSTEM.md) и [Alpha/Beta](../04_TECHNICAL/AUTHENTICATION_ALPHA_BETA_1_0.md) | Спецификации включены. В Corporate System согласованные правила и открытые параметры отмечены в первоисточнике. |
| Physical Logistics 1.0 | #40, merge `0dc216efd134bf0a2e1d59099057b6ac2c6824b3`. Есть `NewEdenLogistics.cs`, `NewEdenNpcRegistry.cs`, дополнения API/экономики, 21 логистический и NPC-тест | Серверный маршрут симулируется от карьера до принятия на склад и входного буфера. Визуальные контейнеры, физическое движение и проверка LAN остаются открытыми. #37 расходится и конфликтует с текущей веткой. |
| Corporate Registry 0.1 | #41, head `ae56e1b632ebc298f9bda237fd972e61fcce406a` вне истории. Сравнение от общего предка выявило семь файлов, включая `Server/CorporateSystem.cs`, API, тесты и описание реализации. В интеграционном дереве отсутствуют файл реестра и новые registry endpoints | Кандидат в открытом PR. `git merge-tree --write-tree` на снимке завершился без конфликтов. Merge не выполнен. |
| Unity importer | `Assets/Editor/World/NewEdenTerrainGridImporter.cs`, `NewEdenTerrainGridAsset.cs`, [спецификация](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md) | В Unity 6000.0.77f1 два выполнения `EternalGalaxy.Editor.World.NewEdenTerrainGridImporter.Import` записали 64 800 ячеек в один ScriptableObject. Хеш `.meta` сохранился. |
| New Eden preview | `NewEdenPlanetPreview.unity`, `NewEdenPlanetPreview_Group5RelocationCandidate.unity`, `NewEdenPlanetTopologyPreview.cs`, `NewEdenPlanetTransportTest.cs` | Базовая и отдельная relocation preview-сцены присутствуют. Технический прототип глобуса с временным транспортом, без интеграции сетевой альфы. |
| Offline Android pipeline | `.github/workflows/new-eden-offline-android.yml`, `Assets/Editor/World/NewEdenAndroidBuild.cs` и `EditorBuildSettings.asset` | Unity 6000.0.77f1, ARM64/IL2CPP, в Build Settings выбрана на relocation preview. APK пишется в `Build/`. Шаг освобождения диска уже присутствует. |
| Дополнительные примитивы | `CityDefinition.cs`, `PopulationAccounting.cs`, `PopulationLedger.cs`, `LanPairingCode.cs`, `LanServerProof.cs` | Учет населения и городов в виде подготовительных компонентов. Общие LAN-исходники связаны с серверным .csproj. Присутствие исходников не подтверждает сквозной игровой сценарий. |

[Аудит веток и PR](REPOSITORY_BRANCH_AUDIT_1_0.md) содержит полный инвентарь. PR #36 открыт Draft и на момент снимка направлен в `main`.

[Draft PR #42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) основан на `72b21da`. На его head `5ce7287` прошли четыре CI. Восстановление `FlightPrototype`, изменения импортёра и Windows workflow входят в #42. В снимке #36 всё ещё три исторические сцены с Missing Script. [Матрица проверки #42](https://github.com/i-strannik-i/eternal-galaxy/blob/5ce72878e72c9c0222e7f97faa19e4dd63aecf24/docs/PROJECT_MANAGEMENT/UNITY_VALIDATION_FINAL_REPORT_1_0.md).

## Матрица проверок

| Компонент | Проверка | Результат |
| --- | --- | --- |
| Server | `dotnet build Server/EternalGalaxy.Server.csproj -c Release` | Локально Windows, SDK 10.0.405. Успешно, 0 ошибок, 0 предупреждений. |
| Server.Tests | `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release` | 55/55, без пропусков. |
| Economy | `NewEdenEconomyTests` | 31/31 внутри общего прогона. |
| API | `NewEdenApiIntegrationTests` | 3/3 в локальном HTTP TestServer. Живой Yandex ID и LAN в этот прогон не входят. |
| Logistics / NPC | `NewEdenLogisticsTests`, `NewEdenNpcRegistryTests` | 19/19 и 2/2. |
| Windows Server | `dotnet publish Server/EternalGalaxy.Server.csproj -c Release -r win-x64 --self-contained false` | Windows x64 сервер опубликован локально. |
| Windows Player | Unity 6000.0.77f1, `BuildPipeline` во временной копии `72b21da` | Собраны обе preview-сцены. При запуске Player через Direct3D 11 лог подтвердил построение базовой планеты. |
| Android | GameCI, [интеграционный APK](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520417380/artifacts/16394025580) | Успех на `9bbd1ee`. Путь до `72b21da` меняет два отчёта. Архив скачан и сверен по SHA-256. В APK присутствует `libil2cpp.so`, единственный ABI — `arm64-v8a`. APK с проверкой манифеста также собран на отдельном `5ce7287` в #42. |
| Unity Editor | Компиляция и открытие пяти сцен в Unity 6000.0.77f1 | Ошибок компиляции нет. Два предупреждения об устаревших API. Подтверждены три Missing Script в исторических сценах. |
| Unity Play Mode | Базовая preview, relocation preview и повторная загрузка базовой на `72b21da` | В каждом коротком прогоне прошло 12 кадров с камерой, 19 мешами и 1 036 800 вершинами. |
| Физический Android | Физический ARM64-телефон | Установка, управление и производительность не подтверждены. |
| Topology | Шесть команд геоданных из topology workflow и `python -m unittest discover -s scripts/world -p "test_*.py"` | 24/24 unit tests. 64 800 центров 1° без расхождений, обе маски воспроизводятся. Диагностика сохраняет 5 пересечений footprint Таргона и группы 5 в исходных данных. Relocation уменьшает конфликты в отдельной маске. |
| GitHub Actions | [PR #36 на `72b21da`](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520827085) | Серверный CI Linux и Windows прошёл. [Topology CI](https://github.com/i-strannik-i/eternal-galaxy/actions/runs/48520412542) прошёл на `9bbd1ee`. |

История предыдущей сетевой альфы и её проверок хранится в [отчёте LAN](../03_WORLD/NEW_EDEN/LAN_INTEGRATION_TEST_REPORT.md). Результаты этой альфы относятся к её SHA.

## Условия приёмки PR #36

1. Повторить машинные проверки после изменений кода или состава принятого кандидата.
2. Рассмотреть #42, определить объём восстановления исторических сцен и завершить проверку управления полётом.
3. Установить APK на физическое ARM64-устройство и проверить запуск, касания, зум и оба транспорта.
4. Рассмотреть #41 отдельно. Перед включением Beta проверить OAuth в целевой конфигурации и процедуру миграции.
5. Согласовать кандидатный слой физической карты перед работами, которые используют его как канон.

## Дополнение к интеграционному аудиту — 10 декабря 2026, после PR #42

Текущая интеграционная вершина: `f11305d44ce92bd4b7d6997d2a08ef5a668eec08`.

| PR | Результат | Merge commit | Примечание |
| --- | --- | --- | --- |
| #41 Corporate Registry 0.1 | MERGED в integration | `afd6bb7fc3c6f22037b43dcff9a3892b7e4779b8` | Реализация реестра включена; прежняя запись об открытом отдельном кандидате устарела. |
| #43 Unity Scene Repair 1.1 | MERGED в integration | `5e8f8e6a31d22a9ec14189e9598a6a2a97d5dc6c` | Восстановлены исходный FlightPrototype и GUID; отчёт фиксирует оставшиеся Missing Script в PlanetStart и ArrivalTitle. |
| #42 Unity Validation & Scene Repair 1.0 | MERGED в integration | `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Добавлены уникальные проверки импортёра/мешей, Unity Validation, Windows x64 CI, Android APK manifest/ABI validation и отчёты. FlightPrototype из #42 уже был восстановлен через #43; повторное восстановление не требовалось. |
| #36 Unified Integration Candidate | OPEN, Draft | head `f11305d44ce92bd4b7d6997d2a08ef5a668eec08` | Единственный текущий интеграционный кандидат на рассмотрение относительно main; не одобрен к слиянию. |

### Проверка актуального интеграционного коммита

- GitHub compare: integration опережает `main` на 547 коммитов и не отстаёт (`behind_by=0`).
- PR #36 открыт, Draft; GitHub сообщает `mergeable=true` на момент обновления. Это техническая оценка возможности merge, не решение о готовности.
- На коммите `f11305d` обнаружен PR workflow **New Eden economy validation** со статусом `in_progress`. Для этого SHA отдельные push workflow runs и combined status не вернули записей. Поэтому CI на новом интеграционном коммите нельзя объявлять полностью завершённым.
- Исторические результаты локальных Unity/.NET/topology проверок, перечисленные выше, относятся к указанным в таблице/тексте SHA. Они не подменяют повторный прогон на `f11305d`.

### Оставшиеся условия приёмки

1. Дождаться завершения CI на `f11305d` и проверить все workflow, применимые к интеграционному кандидату.
2. Установить APK на физическое ARM64 Android-устройство: запуск, касания, вращение, зум и оба режима транспорта.
3. Согласовать кандидатный слой географии до использования его как канона. Partition 0.7 и preview masks остаются кандидатами.
4. Уточнить/восстановить исторические сцены PlanetStart и ArrivalTitle; по одному Missing Script в каждой остаётся известным ограничением.
5. Провести отдельную проверку живого OAuth и миграции перед включением Beta.
6. Получить отдельное явное разрешение владельца на merge PR #36 в `main`.

PR #36 остаётся Draft. `main` не изменялся.



## Повторный аудит GitHub — 11 декабря 2026

### Текущая вершина и PR #45

- `integration/eternal-galaxy-unified-review`: `ff07d1163e730aed5fa6a1865742b7ffec0f8877`.
- `main`: `c688fccb56e6476d94784d0bd896ff5b001ebf0f`, не изменён.
- Сравнение integration → main на снимке `ff07d11`: 565 commits ahead, 0 behind.
- PR #45 **MERGED** в integration; merge commit `61d5e9a4f5f114cb9311d25dd1fef528cc48a579`. Изменены только `.github/workflows/new-eden-offline-android.yml`, `.github/workflows/unity-validation-windows.yml` и `Assets/Editor/World/NewEdenAndroidBuild.cs`. Offline Android build теперь проверяет наличие и включает сначала `ArrivalTitle`, затем `PlanetStart`. PR-run на head `f49f750767e22140ffde237c09a9ae9023b2add2`: topology, economy, Unity Windows Player и Android APK — SUCCESS.
- После merge GitHub автоматически запустил push workflows на merge SHA: topology run `48714652567`, Android run `48714652451`, Windows Unity run `48714652560`. Все завершились FAILURE примерно за 3 секунды; jobs вернули `steps=null`, логи недоступны. Combined status на merge SHA пуст. Причина неизвестна; это не доказывает ошибку исходников и не подтверждает успешную проверку текущего HEAD. GitHub Actions вручную не запускались.

### PR #46 — блокирован, не принимать

- Head: `f3361a3347f50a28923033045b87fbbe297f54ae`; прежняя base SHA — `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6`.
- На снимке `ff07d11` PR #46 отставал от integration на 7 коммитов после merge #45 и последующих audit-doc commits; более поздние коммиты этого аудита также меняли только документы. GitHub сообщает `mergeable=false`.
- До merge #45 сравнение PR #46 с integration показывало 93 commits ahead и 21 изменённый файл. Его история включает head PR #45; фактически PR #46 уже содержит Android scene/build изменения #45.
- PR #46 — не только mobile controls: затронуты четыре workflows, Android build, `PlanetStart`, погодные/ландшафтные/визуальные исходники, четыре shader-файла, новый wildlife script, ROADMAP, PLANET_READINESS_AUDIT, VISUAL_DEVELOPMENT и STATUS.
- На точном head #46 все четыре PR workflows завершились FAILURE: economy `48629083452`, topology `48629083337`, Android `48629083393`, Windows Unity `48629083332`. Jobs не вернули шагов; логи через доступный endpoint не получены. Не объявлять это ни доказанной ошибкой C# кода, ни успешной проверкой. PR остаётся Draft; merge запрещён до выяснения причины, синхронизации с integration и повторной проверки.
- После #45 merge #46 не обновлялся и не сливался.

### Разбор старых и дублирующих веток

- PR #29 и #37 используют одну ветку и один head `5ed2fbd21d10f5bc0b0b64fadb8c31cee5f41924`; оба показывают один и тот же набор из 15 файлов. #37 направлен в новую integration, но GitHub сообщает `mergeable=false`. Серверная логистика была выборочно перенесена и принята через #40; #40 намеренно не переносил старый Unity-файл `PlanetStart.Settlement.cs` и визуальную идентичность NPC. Не делать слепой merge #29/#37; рассматривать их как superseded кандидаты после сверки остаточных отличий.
- PR #30 и #33 — старые исходные ветки спецификаций, документация выборочно перенесена через #39. PR #34 — исходная реализация stage gating, выборочно перенесённая через #38. PR #31 и #32 сами помечены SUPERSEDED. Их уникальные патчи не следует сливать поверх актуальной integration.
- PR #28 — прежняя integration-ветка; её история является предком текущей интеграции. Не сливать обратно в main: текущий интеграционный кандидат оформлен через #36.
- PR #35 и старые stacked PR #1, #2, #16, #18–27 не содержат новых commit-вершин относительно текущей integration (сравнение показывает, что их head уже позади интеграции). Это исторические источники, а не самостоятельные кандидаты на повторный merge.
- PR #14 и #15 имеют уникальные патчи, отсутствующие в текущей integration. Оставить на отдельном содержательном ревью; не переносить автоматически. #14 затрагивает старый Unity/planet atlas код и 18 путей; #15 — AGENTS, docs index и отдельный visual production brief, которого пока нет в текущем дереве.
- Всего на момент снимка GitHub: 53 ветки и 46 PR (27 открытых до дальнейшей очистки; 19 merged). Сводная таблица и точные состояния — в аудите веток.

### Итоговые ограничения

- #36 остаётся Draft; не переводить в Ready и не сливать в `main` до содержательной CI-проверки и отдельного явного разрешения владельца.
- #46 остаётся Draft и заблокирован: stale base, широкий scope и отсутствие проверок кода из-за pre-runner failure.
- #14/#15 закрыты без merge после содержательного аудита; их ветки сохранены.
- #29/#37 и superseded PR не сливать.
- Успешные PR-run #45 не подменяют push-проверку merge SHA.
- Не запускать GitHub Actions вручную без отдельного решения пользователя.


### Результат очистки PR — 11 декабря 2026

- #45 — merged в integration, merge SHA `61d5e9a4f5f114cb9311d25dd1fef528cc48a579`.
- Закрыты как устаревшие/дублирующие: #1, #2, #16, #18–35 и #37. Содержимое их commit heads либо уже находится в истории текущей integration, либо выборочно перенесено через #38/#39/#40; повторный merge не выполнялся. Для #29/#37 исходный код логистики уже выборочно заменён PR #40; для #30/#33 документы — PR #39; для #34 stage gating — PR #38.
- На момент первичной очистки были открыты #14, #15, #36 и #46. После содержательного аудита #14/#15 закрыты без merge; сейчас открыты только #36 и #46. #36 остаётся Draft → main; #46 — Draft, stale base, четыре workflow failures до назначения runner.
- Снимок исходников до финальных документационных обновлений: `ff07d1163e730aed5fa6a1865742b7ffec0f8877`; compare integration → main на этом снимке: 565 ahead / 0 behind. Последующие коммиты этого прохода меняют только STATUS и аудиторские документы.
- Рабочая ветка `feature/new-eden-planetary-world-1-1`: актуально 21 ahead / 20 behind integration на снимке `6f2cd00`, 11 изменённых файлов. Изменения не переносились.



Промежуточный снимок после первичного обновления аудита: `7784c1c4289d39e8f11822de6288a59335e96ad8` (568 ahead / 0 behind). Последующие коммиты этого прохода меняли только STATUS и аудиторские документы; кодовые исходники, сцены и ресурсы не менялись.


## Содержательный аудит PR #14 и #15 — 11 декабря 2026

Оба PR закрыты без merge после проверки состава и базы. Ветки сохранены.

| PR | База / head | Сравнение с integration HEAD `7373f8a` | Решение |
|---|---|---|---|
| #14 — Orbital atlas / valley routes | base `codex/new-eden-economy` (`acf216a`), head `codex/new-eden-planet-atlas` (`eab684a`) | 2 ahead / 530 behind; merge-base `acf216a`; 18 файлов | CLOSED, NOT MERGED |
| #15 — World visual & simulation brief | base `codex/new-eden-economy` (`acf216a`), head `codex/world-visual-simulation-brief` (`cff79a6`) | 3 ahead / 530 behind; merge-base `acf216a`; 3 файла | CLOSED, NOT MERGED |

**PR #14.** Патч затрагивает старый PlanetStart-клиент, два shader, новый include, орбитальный атлас, навигацию и документацию. Атлас задаёт собственные условные формы/положения четырёх материков; это не подтверждённая физическая география. Мост, расширенные границы прогулки и ориентиры используют координаты стартовой долины без согласования с актуальной физической основой. Локальная дымка и ветровые эффекты требуют отдельной проверки на соответствие утверждённому упрощённому климату и мобильной производительности. Пакет не переносился. Отдельные идеи не запрещены, но могут стать новыми задачами после сверки с текущей сценой, географией и ROADMAP.

**PR #15.** Добавляет `WORLD_VISUAL_PRODUCTION_BRIEF.md`, меняет `AGENTS.md` и `docs/INDEX.md`. Brief объявляет себя APPROVED без отдельного утверждения пользователя, дублирует существующие Visual Bible / Visual Development / географию / NPC-экономику / HELIOS_SYSTEM и каноническую ROADMAP, а погодные требования (штормы и локальные атмосферные явления) шире утверждённой упрощённой климатической модели. P0–P4 не заменяют канонический порядок ROADMAP. Документ и правила не перенесены.

Для обоих PR в GitHub оставлены поясняющие комментарии; PR закрыты как устаревшие кандидаты, не merged. Ветки не удалялись.

## Финальный снимок после закрытия #14/#15 — 11 декабря 2026

- Integration HEAD после обновления документов: `6f2cd0096efc7794656a530316e92ea9b1b17d7d`; `main`: `c688fccb56e6476d94784d0bd896ff5b001ebf0f`; compare: 578 ahead / 0 behind.
- PR #36 остаётся Draft → main; его head следует integration HEAD. Merge не выполнялся.
- PR #46 остаётся Draft и заблокирован: 93 ahead / 20 behind, 21 changed file, GitHub `mergeable=false`. Четыре workflow на его точном head ранее завершились failure с недоступными шагами/логами; Actions вручную не запускались.
- Планетарная ветка `feature/new-eden-planetary-world-1-1`: 21 ahead / 20 behind, 11 changed files. Не ребейзилась и не переносилась.
- GitHub PR inventory: 20 merged / 24 closed unmerged / 2 open; всего 46 PR и 53 ветки. #14/#15 закрыты без merge, их ветки сохранены.
- Изменения после исходникового снимка `7373f8a` ограничены `docs/PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md`, `docs/PROJECT_MANAGEMENT/REPOSITORY_BRANCH_AUDIT_1_0.md` и `docs/STATUS.md`. Код, сцены, ресурсы и workflow не менялись.

## Финальная проверка PR #36 и повторная диагностика PR #46 — 11 декабря 2026

### PR #36 — интеграционный кандидат, пока не готов к merge

Проверен точный head `6ef006ee273644fb6b1d11a30c5d3c085b32b2b8`, совпадающий с integration на момент проверки:
- Base `main`: `c688fccb56e6476d94784d0bd896ff5b001ebf0f`.
- 581 commits в PR; 306 changed files; +123,868 / −839.
- Compare integration → main: 581 ahead / 0 behind.
- GitHub сообщает `mergeable=true`, но `mergeable_state=unstable`.
- Нет review submissions и inline review threads; PR остаётся Draft.
- Все четыре PR workflows завершились FAILURE: Unity Windows `48726438021`, Android `48726438028`, topology `48726438014`, economy `48726438026`. В economy workflow два job, всего проверено пять jobs.

**Диагностика:** все пять jobs завершились примерно за 1–2 секунды; у каждого `runner_id=0`, пустой `runner_name`, `runner_group_id=0`, `steps=[]`. Получение job logs вернуло 404 BlobNotFound. Ни один checkout/build/test step не стартовал. Это pre-runner failure, а не доказанная ошибка исходников. Однако успешной проверки кода нет. PR #36 оставлен Draft; не переводить в Ready и не сливать до восстановления CI и получения содержательных проверок. Merge требует отдельного явного разрешения владельца.

### PR #46 — оставить заблокированным

Повторное сравнение точного head `f3361a3347f50a28923033045b87fbbe297f54ae` с integration `6ef006ee273644fb6b1d11a30c5d3c085b32b2b8`:
- 93 commits ahead / 23 behind; merge base `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6`.
- 21 changed file; +1,443 / −81.
- GitHub сообщает `mergeable=false`, `mergeable_state=dirty`.
- Четыре PR workflow: economy `48629083452`, topology `48629083337`, Android `48629083393`, Unity Windows `48629083332`.

Все jobs #46 также завершились через 2–3 секунды с `runner_id=0`, пустым `runner_name`, `runner_group_id=0`, `steps=[]`; логи недоступны (404 BlobNotFound). Аналогичная картина на текущем head #36 указывает на общий сбой назначения GitHub Actions runner. Следовательно, это не доказательство ошибки C#/Unity/Android/topology кода, но и не успешная проверка исходников.

Пакет #46 содержит не только мобильный ввод: меняет PlanetStart, погоду/сезоны/ветер, растительность, shaders, добавляет локальную wildlife-систему и меняет Android build. Климатические/ветровые изменения требуют сверки с упрощённой климатической моделью; Android build частично перекрывает уже слитый #45 и содержит дополнительные настройки. Не переносить пакет целиком. Оставить Draft и заблокированным; не сливать и не ребейзить. Возможное продолжение — отдельное согласование и выделение мобильного ввода в самостоятельный небольшой patch на актуальной базе.

### Сводное состояние

- Открыты только PR #36 и #46; #14/#15 закрыты без merge, ветки сохранены.
- PR inventory: 20 merged / 24 closed unmerged / 2 open; всего 46 PR и 53 ветки.
- `main` не менялся. Планетарная ветка `feature/new-eden-planetary-world-1-1` остаётся 21 ahead / 23 behind на контрольном SHA `6ef006e`, 11 файлов; не ребейзилась и не сливалась.
- GitHub Actions вручную не запускались; rerun не запрашивались.
- Изменения этого аудиторского прохода — только документация и комментарии PR; код, сцены, ресурсы и workflow не менялись.

## Уточнение сравнений Git refs — 11 декабря 2026

Повторная сверка GitHub Compare API уточнила значения для точных снимков (не переносить показатели одного SHA на другой):
- `6f2cd0096efc7794656a530316e92ea9b1b17d7d`: integration 578 ahead / 0 behind относительно main; PR #46 93 ahead / 20 behind; planetary feature 21 ahead / 20 behind.
- `6ef006ee273644fb6b1d11a30c5d3c085b32b2b8`: integration 581 ahead / 0 behind; PR #46 93 ahead / 23 behind; planetary feature 21 ahead / 23 behind.
- `12e77b96ec4e7ecee2c7333ac2f986c46c75ebfd`: integration 584 ahead / 0 behind; PR #46 93 ahead / 26 behind; planetary feature 21 ahead / 26 behind.
- Эти расхождения — только история/документационные коммиты integration; feature-ветки не обновлялись. Исходники в текущем аудиторском проходе не менялись.