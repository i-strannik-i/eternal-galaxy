# Targon Regional Data Readiness 1.0 · отчёт

**Назначение** — показать исходные данные, границы их применения и результаты воспроизводимых проверок для Таргона.

**Версия** — 1.0. **Статус** — аудит источников завершён, инженерная готовность **BLOCKED**. **Дата** — 12 декабря 2026 года. [Документ готовности](../03_WORLD/NEW_EDEN/TARGON_REGIONAL_DATA_READINESS_1_0.md)

## Снимок и границы работы

Рабочая ветка `design/new-eden-targon-regional-data-readiness-1-0`. В начале локальная и удалённая целевая ветка совпали с базовым `e390ac0ce5ac98baebffd08fbdaf8b5a787a165d` из мастерплана. Рабочая копия была чистой. Источники других веток читались по SHA. Сеансы Unity, сервер, CI и платформенные сборки для аудита не запускались.

Изменены два новых документа о готовности и три разрешённых источника документации. В журнал решений добавлен EG-020, в STATUS и мастерплане отражена постоянная цель **1 000 NPC на всю планету** от 12 декабря 2026 года. Пропорция **790/150/60** осталась **PROVISIONAL PROPOSAL**. Игровая численность, исходные данные, координаты, маски, физическая география, ROADMAP и реализация L1 не менялись.

## Проверенные файлы и исходники

| Контекст | Файлы |
|---|---|
| Правила и статусы | [AGENTS.md](../../AGENTS.md), [INDEX](../INDEX.md), [STATUS](../STATUS.md), [DECISIONS](../../DECISIONS.md), [обзор проекта](../01_PRODUCT/PROJECT_OVERVIEW.md), [ROADMAP](../01_PRODUCT/ROADMAP.md), [мастерплан](../03_WORLD/NEW_EDEN/NEW_EDEN_CITY_NETWORK_MASTERPLAN_1_0.md), [городская сеть](../03_WORLD/NEW_EDEN/CITIES_AND_REGIONAL_NETWORK_0_1.md). |
| География и варианты берега | [Атлас](../03_WORLD/NEW_EDEN/ATLAS.md), [География](../03_WORLD/NEW_EDEN/GEOGRAPHY.md), [компоновка 0.2](../03_WORLD/NEW_EDEN/PHYSICAL_MAP_SPATIAL_SKELETON_0_2.md), [контракт координат 0.3](../03_WORLD/NEW_EDEN/PHYSICAL_MAP_0_3_COORDINATE_GEOMETRY.md), [физический GeoJSON](../03_WORLD/NEW_EDEN/NEW_EDEN_PHYSICAL_MAP_0_3.geojson), [опорный CSV](../03_WORLD/NEW_EDEN/NEW_EDEN_MAP_COORDINATES_0_3.csv), [partition 0.7](../03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson), [береговое предложение 0.2](../03_WORLD/NEW_EDEN/NEW_EDEN_COASTAL_TOPOLOGY_PROPOSAL_0_2.geojson), [аудит Group 5](../03_WORLD/NEW_EDEN/TARGON_ISLAND_GROUP_5_TOPOLOGY_AUDIT_0_1.md), [базовая маска](../../Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_0_5DEG_0_1.json), [маска переноса](../../Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json). |
| Макрорельеф и региональные входы | [Сетка 1°](../03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_1DEG_0_1.md) и [CSV 1°](../03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv), [сетка 2°](../03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_0_2.md) и [CSV 2°](../03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_0_2.csv), [сводка бассейнов 1°](../03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv), [сводка 2°](../03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv), [профили рек](../03_WORLD/NEW_EDEN/NEW_EDEN_RIVER_LONGITUDINAL_PROFILES_0_1.csv), [гидрография 0.2](../03_WORLD/NEW_EDEN/HYDROGRAPHY_GEOMETRY_AND_RIVER_PROFILES_0_2.md), [GIS/hydrology validation](../03_WORLD/NEW_EDEN/NEW_EDEN_GIS_HYDROLOGY_VALIDATION_1_0.md), [проект рельефа](../03_WORLD/NEW_EDEN/PHYSICAL_RELIEF_PROPOSAL_0_1.md), [биомы](../03_WORLD/NEW_EDEN/BIOMES.md) и [распределение](../03_WORLD/NEW_EDEN/BIOME_DISTRIBUTION_PROPOSAL_0_1.md), [локальная спецификация картирования Эдема](../03_WORLD/NEW_EDEN/EDEN_RIVER_LOCAL_TOPOGRAPHY_MAPPING_SPEC_0_1.md). |
| Якоря и код базы | [Реестр городов](../../Assets/Resources/World/new_eden_city_registry_0_1.json), [городской GeoJSON](../03_WORLD/NEW_EDEN/NEW_EDEN_CITIES_AND_SETTLEMENTS_0_1.geojson), [скрининг площадок](../03_WORLD/NEW_EDEN/CITY_SITE_SCREENING_AND_REFINEMENT_0_1.md), [пространственная связность](../03_WORLD/NEW_EDEN/CITY_SETTLEMENT_SPATIAL_CONNECTIVITY_0_1.md), [Unity-импортёр](../../Assets/Editor/World/NewEdenTerrainGridImporter.cs), [описание импорта](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md), [валидатор](../../scripts/world/validate_new_eden_topology.py), [генератор базовой маски](../../scripts/world/build_new_eden_topology_mask.py), [генератор переноса](../../scripts/world/build_new_eden_group5_relocation_candidate.py), [аудит пересечений](../../scripts/world/audit_targon_island_group_5.py) и [аудит связности](../../scripts/world/audit_new_eden_topology_connectivity.py). |

**Отдельные снимки.** Пространственного контракта V1 и файлов регионального L1 в базовом дереве нет. Прочитаны [контракт V1](https://github.com/i-strannik-i/eternal-galaxy/blob/38376e5af802bc9daf847b549ce5d5c134748186/docs/03_WORLD/NEW_EDEN/NEW_EDEN_SPATIAL_DATA_CONTRACT_1_0.md), [Orbital Visual Slice V1](https://github.com/i-strannik-i/eternal-galaxy/blob/cd26a7c67aedf349f6a9091bc895205e18487504/docs/reports/NEW_EDEN_ORBITAL_VISUAL_SLICE_V1_REPORT.md), [Refinement V1.1](https://github.com/i-strannik-i/eternal-galaxy/blob/17f98f4689b2de663cea497f9c6ba1075434e365/docs/reports/NEW_EDEN_ORBITAL_VISUAL_REFINEMENT_V1_1_REPORT.md), [Relief & Coast Detail Strategy](https://github.com/i-strannik-i/eternal-galaxy/blob/17f98f4689b2de663cea497f9c6ba1075434e365/docs/reports/NEW_EDEN_RELIEF_AND_COAST_DETAIL_STRATEGY_1_0.md) и [L1 с исправленными доказательствами](https://github.com/i-strannik-i/eternal-galaxy/blob/e04278fef7514265fcc323282c1833c640bdc0dc/docs/reports/NEW_EDEN_L1_REGIONAL_STREAMING_PILOT_1_0_REPORT.md). Реализация проверена по [каталогу и чтению](https://github.com/i-strannik-i/eternal-galaxy/blob/2153f46d44bc15d4a924fa1dda13da47c65bc017/Assets/Scripts/World/Streaming/NewEdenL1PatchSource.cs), [контроллеру потоковой загрузки](https://github.com/i-strannik-i/eternal-galaxy/blob/2153f46d44bc15d4a924fa1dda13da47c65bc017/Assets/Scripts/World/Streaming/NewEdenL1Streaming.cs) и бинарному файлу окна того же коммита.


## Фактически выполненные проверки

Команды выполнялись из рабочей копии Таргона. Внешние локальные скрипты аудита и полные журналы находятся в `%LOCALAPPDATA%/EGAudit/targon-regional-data-readiness-1-0/`. Режимы `--check` сверяют производные файлы без перезаписи источников.

| Проверка | Команда | Результат |
|---|---|---|
| Тесты геоданных | `python -m unittest discover -s scripts/world -p 'test_*.py'` | Exit 0, 24/24. |
| Partition и центры 1° | `python scripts/world/validate_new_eden_topology.py` | Exit 0. 64 800 уникальных координат, 11 801 land, 248 русловых, 0 несовпадений центров и 0 ошибок. |
| Воспроизводимость обеих масок | `python scripts/world/build_new_eden_topology_mask.py --check` и `python scripts/world/build_new_eden_group5_relocation_candidate.py --check` | Оба exit 0 и MATCH. Варианты сохранены раздельно. |
| Пересечения островных footprint | `python scripts/world/audit_targon_island_group_5.py` | Exit 0. Из 154 land-ячеек ISLAND пять footprint частично пересекают Таргон, их центры лежат вне его контура. |
| Связность 0,5° | `python scripts/world/audit_new_eden_topology_connectivity.py <mask>` отдельно для двух масок из таблицы источников | Оба exit 0. Базовая маска имеет изолированную ячейку открытой воды у 89,75° в. д., 29,75° ю. ш. Кандидат переноса восстанавливает одну компоненту открытой воды. Компоненты суши Таргона и перенесённой группы раздельны, 15 780 и 116 ячеек. |
| Пространственная сверка и хеши | `python <out>/check_targon.py` | Exit 0. Якоря совпали в реестре и GeoJSON, входят в оба полигона Таргона, обе маски дают четыре L-центра на каждом макроквадрате. Якоря вне северного streaming-окна и южного окна Group 5 из диагностического контракта. Заголовок L1 совпал с константами каталога. Ещё раз подтверждена одинаковая геометрия полигона Таргона в 0.3 и partition 0.7. |
| Пересчёт D8 | `python <out>/check_d8.py` | Exit 0. Для 1° обработаны все 11 801 land-ячейка, для 2° все 2 947. В обеих сетках 0 циклов и 0 расхождений суммы входящих ячеек с `flow_accumulation_cells`. Граф завершает участки суши у классов ocean, water и lake, включая исторически открытый вопрос выхода из озера. |
| Изменения и ссылки | `git diff --cached --check`, `git diff --check <base> HEAD` и локальная сверка Markdown | Проверено, что diff состоит из пяти разрешённых Markdown-файлов. Проверены 75 локальных ссылок, структура таблиц, уникальность EG-020 и сумма 1 000 NPC. Геоданные и код побайтово совпадают с Git-базой по объектам репозитория. |

По макроячейкам Таргона выявлены **3 944** land-центра в 1° и **986** в 2°. Изменённые анализом отметки `conditioned_elevation_m` численно отличаются от рельефа в трёх ячейках Таргона 1° и одной 2°. В Таргоне 48+30 русловых ячеек в 1° и 24+15 в 2° по RIVER_04/RIVER_05. Сравнение двух масок дало 204 различающиеся ячейки покрытия. Процедурная связность не доказывает речную проходимость, положение физического берега либо расчёт паводков.

### Контрольные SHA-256

| Данные | SHA-256 Git-байтов | SHA-256 рабочей копии |
|---|---|---|
| CSV 1° | `dee7fff80d3aed63d097ff9e2c4cffeaa9bb28d1afc70124580436ade60f84b0` | `fd4890c361f352dd8bdce92b8032db7484ff7ac9422e5b809c1b44e8c0dd281e` |
| CSV 2° | `4bf63fb8a551892ea58074e42ac5d38a5719ea7c4ddde9fdf21e3c9624ec26d3` | `db00ee7193a52d01af59983987ac8ae69f7b88a72e45b3dc7df2aa63b331e4e9` |
| L1 `test-window.bytes`, 648 байт | `ca2112cee35f969a236b0284cc8403b93f21d560191d6d17def633eaa412d80` | Использован напрямую Git blob пилота. В его заголовке ожидается SHA-256 рабочей копии CSV 1°. |

Разницу SHA для CSV создаёт преобразование окончаний строк LF/CRLF, содержательная сверка ведётся по исходным полям. Для новой поставки нужно явно фиксировать представление байтов, на котором выполняется хеширование.

## Ограничения и следующий шаг

**BLOCKED** — инженерное подтверждение площадок и выбор коридора. Нет самостоятельного регионального рельефа с необходимым покрытием, физического высотного датума, геологии/грунтов, сезонной гидрологии и требований выбранного транспорта. Из материалов репозитория нельзя подтвердить полезные ископаемые, пригодный водозабор, осевые нагрузки, портовую глубину и безопасный подход.

**NOT TESTED** — Unity, сервер, Android, инженерная съёмка, фактическое движение транспорта, проектирование дорог и строительство в этом проходе. Проверки Windows в отчётах L1 и Orbital относятся к прежним задачам. Находки о NoData, датуме и детализации регионального пакета являются условиями будущей приёмки.

**Следующий незавершённый шаг** — согласовать карту зон поиска и источник первого пакета, запросить его паспорт с системой координат, вертикальной опорой, происхождением, покрытием и точностью. Затем принять или отклонить небольшой пакет соседних тайлов для визуального L1, сохранив отдельные инженерные условия для Кардона, Вейра и коридора.
