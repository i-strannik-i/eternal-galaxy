# ETERNAL GALAXY — карта документации

**Назначение:** единая точка входа для разработчика и Codex. Сначала открой этот индекс, затем только документы нужной подсистемы.

## Порядок чтения для любой задачи

1. [AGENTS.md](../AGENTS.md) — обязательные правила для Codex.
2. [Текущий статус](STATUS.md) — что реально реализовано и проверено.
3. [Журнал решений](../DECISIONS.md) — что пользователь утвердил.
4. [Обзор проекта](01_PRODUCT/PROJECT_OVERVIEW.md) — общая концепция.
5. [Дорожная карта](01_PRODUCT/ROADMAP.md) — очередность работ.
6. Документ конкретной подсистемы из разделов ниже.

[Каталог 3D-моделей кораблей](../Art/Ships/) — исходники Blender, экспорты и рендеры.

## Структура

```text
/
├── AGENTS.md                 # обязательные правила для Codex
├── README.md                 # краткое описание, запуск и ссылки
├── DECISIONS.md              # журнал утверждённых решений
├── CONTRIBUTING.md           # правила pull request и коммитов
├── docs/
│   ├── INDEX.md              # этот файл — карта документации
│   ├── STATUS.md             # реальный статус кода и проверок
│   ├── 01_PRODUCT/           # продукт, концепция, этапы
│   ├── 02_GAMEPLAY/          # персонаж, вход, стартовый игровой цикл
│   ├── 03_WORLD/             # галактика, планеты, Новая Эдем, NPC
│   ├── 04_TECHNICAL/         # Unity, сервер, архитектура, технические аудиты
│   ├── 05_TESTING/           # инструкции тестирования и QA
│   └── 90_ARCHIVE/           # только явно устаревшие материалы
├── Assets/                   # Unity client
├── Server/                   # сервер
└── scripts/                  # вспомогательные скрипты
```

## 01 — Product

- [Обзор ETERNAL GALAXY](01_PRODUCT/PROJECT_OVERVIEW.md) — основная концепция, галактика, прогрессия, корабли, экономика, EGO, политика и технические принципы.
- [Roadmap](01_PRODUCT/ROADMAP.md) — этапы, фактическое состояние альфы, ближайшие задачи и критерии готовности.
- [Полный аудит проекта от 15 декабря 2026](reports/FULL_PROJECT_AUDIT_2026-12-15.md) — готовность подсистем, проверенные сборки и приоритеты исправлений.
- [Интеграционный кандидат Flight Test 0.2.20](reports/FLIGHT_MODULE_INTEGRATION_2026-12-15.md) — решение конфликтов, результаты и команды локальной приёмки.

## 02 — Gameplay

- [Космический бой и поле обломков 0.1](02_GAMEPLAY/SPACE_COMBAT_SCENE_REFERENCE_0_1.md) — описание двух кадров, скриншоты и критерии будущей сцены.
- [Mining & Industry Resource Catalog 1.0](02_GAMEPLAY/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0.md) — восстановленная концептуальная основа EG-007 и типизированный проектный каталог руд, металлов, сплавов, газов и промышленных материалов; кандидаты ItemId ещё требуют фиксации.
- [Настройка планетарной добычи 0.1](02_GAMEPLAY/PLANETARY_MINING_UI_REFERENCE_0_1.md) — четыре скриншота и сценарий от выбора планеты до вывоза сырья.
- [«Керн» — промышленный корабль 1.0](02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md) — комплектация, грузовые отсеки, 3D-модель и блокеры запуска верфи.
- [Ship Blueprint BOM 0.2](02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md) — пять марок сплавов, 16 компонентных рецептов и BOM 10 актуальных чертежей «Меридиана» и планетарного «Керна».
- [Ship Blueprint BOM Audit 0.2](02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_AUDIT_0_2.md) — внутренние проверки и блокеры единого ресурсного ledger, миграции и переработки.
- [Mining & Industry Processing and Legacy Migration 1.0](02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md) — рецепты получения 15 видов рудных продуктов, пяти сплавов и семи газов; миграция старых Ore/Alloy 1:1 без потери запасов.
- [Mining & Industry Processing and Migration Audit 1.0](02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_MIGRATION_AUDIT_1_0.md) — документная сверка рецептов, единиц, ресурсов и legacy migration.
- [Ship Production and Blueprint Market 0.1](02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md) — серверный жизненный цикл 10 текущих чертежей «Меридиана» и «Керна», рынок, резервирование ресурсов, производство и регистрация корабля. [Отчёт Issue #50](reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).
- [Аудит ресурсов корабельных чертежей 0.1](02_GAMEPLAY/SHIP_BLUEPRINT_RESOURCE_AUDIT_0_1.md) — проверка существующего New Eden Ore/Alloy ledger и подготовка к точным BOM.

- [Концепция Эскина 1.0](02_GAMEPLAY/ESKIN_CONCEPT_1_0.md) — роль, память, поручения, полномочия, стадии реализации и точки приёмки.
- [Иерархия меню Эскина 0.1](02_GAMEPLAY/EGO_MENU_HIERARCHY_0_1.md) — структура разделов, переходы и [действующий экран рынка](02_GAMEPLAY/EGO_MENU_HIERARCHY_0_1.md#рынок-в-эскине).
- [Вход и персонажи](02_GAMEPLAY/ACCOUNT_ENTRY.md) — альфа-вход, аккаунт, создание персонажа, серверная сессия.
- [Corporate Registry 0.1](04_TECHNICAL/CORPORATE_REGISTRY_IMPLEMENTATION_0_1.md) — серверная регистрация организаций, Organization ID, учредитель-владелец и доступ по членству; не включает кошелёк и корпоративное управление.
- [Старт на планете](02_GAMEPLAY/PLANET_START.md) — стартовый маршрут, управление, NPC, задания и Эскин.
- [Physical Logistics 1.0](03_WORLD/NEW_EDEN/PHYSICAL_LOGISTICS_1_0.md) — серверные партии груза, добыча, диспетчеризация и доставка в мастерскую.

- [Corporate System 1.0](02_GAMEPLAY/CORPORATE_SYSTEM.md) — каноническая спецификация. Реестр 0.1 рассматривается в PR #41.

## 03 — World

### Галактика и система Гелиос
- [Фотоотчёт и приёмка за 15 декабря 2026](reports/DAILY_ACCEPTANCE_2026-12-15.md).
- [Природа, планетарный полёт и посадка 0.2.14](reports/PLANET_SURFACE_0_2_14.md).
- [Свободный полёт по Новой Эдем 0.2.12](reports/PLANETARY_FLIGHT_0_2_12.md).
- [Свободный полёт «Керна» над долиной и подъём к «Меридиану» 0.2.11](reports/VALLEY_FLIGHT_0_2_11.md).
- [Масштаб офлайн-Гелиоса 0.2.10](reports/HELIOS_OFFLINE_SCALE_0_2_10.md).
- [Города, перевозки «Керна» и офлайн-перелёты 0.2.8](reports/NEW_EDEN_KERN_ROUTES_0_2_8.md).
- [Звёздное освещение Гелиоса и фотоотчёт 0.2.6](reports/HELIOS_STARLIGHT_0_2_6.md).
- [Паспорт Гелиоса / Триады](03_WORLD/HELIOS_SYSTEM.md) — тройная архитектура, Elysium / Новая Эдем, Selena-II / Селена и объекты системы. [Аудит орбитальных параметров и Unity](reports/HELIOS_TRIAD_STELLAR_SYSTEM_1_0_REPORT.md).

### Новая Эдем
- [Альфа-правила и экономика](03_WORLD/NEW_EDEN/ALPHA_RULES.md) — текущие правила игровой альфы; не путать с будущей полной симуляцией.
- [География](03_WORLD/NEW_EDEN/GEOGRAPHY.md).
- [Атлас](03_WORLD/NEW_EDEN/ATLAS.md).
- [Гидрография — проект 0.1](03_WORLD/NEW_EDEN/HYDROGRAPHY_DESIGN_PROPOSAL_0_1.md) — предварительная структура рек, озёр, водоразделов, морей и водных ресурсов четырёх материков.
- [Природные зоны и распределение биомов 0.1](03_WORLD/NEW_EDEN/BIOME_DISTRIBUTION_PROPOSAL_0_1.md) — предварительная экологическая мозаика четырёх материков, согласованная с климатом и гидрографией.
- [Единая физико-географическая основа карты 0.1](03_WORLD/NEW_EDEN/PHYSICAL_GEOGRAPHY_MAP_BRIEF_0_1.md) — сводный текстовый бриф по компоновке материков, океанов, рельефу, водосборам, климату и биомам; без городов и инфраструктуры.
- [Геометрическая компоновка материков и океанов 0.1](03_WORLD/NEW_EDEN/CONTINENTAL_LAYOUT_PROPOSAL_0_1.md) — предварительное взаимное расположение четырёх материков, двух океанических бассейнов, морей, проливов и архипелагов; без координат, масштабов, городов и инфраструктуры.
- [Проверка географической согласованности 0.1](03_WORLD/NEW_EDEN/GEOGRAPHY_CONSISTENCY_REVIEW_0_1.md) — сверка рельефа, гидрографии, упрощённого климата и биомов четырёх материков.
- [Утверждённая концептуальная физическая карта 0.2](03_WORLD/NEW_EDEN/PHYSICAL_MAP_SPATIAL_SKELETON_0_2.md) — утверждённая базовая компоновка четырёх материков, морей, архипелагов и открытых водных проходов.
- [Физическая карта 0.3 — координатная геометрия](03_WORLD/NEW_EDEN/PHYSICAL_MAP_0_3_COORDINATE_GEOMETRY.md) — назначенная проектная сетка широты/долготы, диапазоны материков и правила координат.
- [GeoJSON физической карты 0.3](03_WORLD/NEW_EDEN/NEW_EDEN_PHYSICAL_MAP_0_3.geojson) — полигоны материков и островов, схематичные речные оси и пролив.
- [Топологический аудит Таргона и островной группы 5 0.1](03_WORLD/NEW_EDEN/TARGON_ISLAND_GROUP_5_TOPOLOGY_AUDIT_0_1.md) — аудит связности и пересечений Таргона с группой 5; содержит проверенный отдельный кандидат переноса по предложению 0.2. Базовые геоданные не перезаписывались, кандидат не утверждён.
- [Контрольные координаты карты 0.3](03_WORLD/NEW_EDEN/NEW_EDEN_MAP_COORDINATES_0_3.csv) — таблица координатных точек берегов, островов и рек.
- [Гидрография и продольные профили рек 0.2](03_WORLD/NEW_EDEN/HYDROGRAPHY_GEOMETRY_AND_RIVER_PROFILES_0_2.md) — водные полигоны внутренних морей и озера, пролив, шесть речных профилей.
- [Продольные профили рек 0.1](03_WORLD/NEW_EDEN/NEW_EDEN_RIVER_LONGITUDINAL_PROFILES_0_1.csv) — 29 высотных контрольных станций шести речных систем.
- [Сетка высот и батиметрии 0.1](03_WORLD/NEW_EDEN/ELEVATION_BATHYMETRY_GRID_0_1.md) — описание первого процедурного поля высот/глубин и его ограничений.
- [Физический рельеф четырёх материков 0.1](03_WORLD/NEW_EDEN/PHYSICAL_RELIEF_PROPOSAL_0_1.md) — предварительная схема горных систем, равнин, плато, долин, котловин и береговых форм.
- [Готовность региональных данных Таргона 1.0](03_WORLD/NEW_EDEN/TARGON_REGIONAL_DATA_READINESS_1_0.md) — аудит данных для Кардона, Вейра, гидрологии, DEM и будущего транспортного коридора.
- [Города и региональная транспортная сеть 0.2](03_WORLD/NEW_EDEN/CITIES_AND_REGIONAL_NETWORK_0_1.md) — восемь предварительных городских якорей с проверкой по макросетке; названия и площадки не утверждены.
- [Мастерплан городской сети 1.0](03_WORLD/NEW_EDEN/NEW_EDEN_CITY_NETWORK_MASTERPLAN_1_0.md) — проектные профили восьми городов и пяти малых поселений, распределение бюджета 1 000 NPC, снабжение и этапы.
- [Города и население 0.1](03_WORLD/NEW_EDEN/CITY_POPULATION_FRAMEWORK_0_1.md) — предварительные диапазоны численности восьми городов и пяти поселений, структура демографического учёта и этапы реализации.
- [Кандидатный слой пяти малых поселений 0.1](03_WORLD/NEW_EDEN/NEW_EDEN_SETTLEMENTS_CANDIDATE_0_1.geojson) — пять региональных якорей, проверенных по DEM 1°; не канон и не точные площадки.
- [Скрининг площадок малых поселений 0.1](03_WORLD/NEW_EDEN/SETTLEMENT_SITE_SCREENING_0_1.md) — обоснование и ограничения пяти кандидатных точек.
- [Картографический слой городов и поселений 0.2](03_WORLD/NEW_EDEN/NEW_EDEN_CITIES_AND_SETTLEMENTS_0_1.geojson) — уточнённые якоря восьми городов-кандидатов.
- [Скрининг и уточнение городских площадок 0.1](03_WORLD/NEW_EDEN/CITY_SITE_SCREENING_AND_REFINEMENT_0_1.md) — проверка близости к рекам, берегам, высот и ограничений разрешения DEM.
- [Аудит готовности планеты 0.1](03_WORLD/NEW_EDEN/PLANET_READINESS_AUDIT.md) — фактический разрыв между текущей альфой и полноценной планетой, критерии завершения.
- [Биомы, флора и фауна](03_WORLD/NEW_EDEN/BIOMES.md).
- [Каталог видов](03_WORLD/NEW_EDEN/SPECIES_CATALOG.md).
- [Поселения и инфраструктура](03_WORLD/NEW_EDEN/SETTLEMENTS_INFRASTRUCTURE.md).
- [Государство, города и логистика Гелиоса 1.0](03_WORLD/NEW_EDEN/GOVERNMENT_CITIES_HELIOS_LOGISTICS_1_0.md) — социалистическая республика, городская система и поэтапная логистика от планеты до всей системы.

### NPC, экономика и социальные системы
- [Стартовый состав NPC](03_WORLD/NEW_EDEN/NPC/STARTING_ROSTER.md).
- [Цивилизация и экономика NPC](03_WORLD/NEW_EDEN/NPC/CIVILIZATION_ECONOMY.md).
- [Экономическая симуляция NPC](03_WORLD/NEW_EDEN/NPC/ECONOMY_SIMULATION.md).
- [Социальная жизнь NPC](03_WORLD/NEW_EDEN/NPC/SOCIAL_LIFE.md).
- [Репутация](03_WORLD/SOCIAL/REPUTATION_SYSTEM.md).

### Визуальное направление
- [Природа стартовой долины и фотоотчёт 0.2.7](reports/NEW_EDEN_VALLEY_NATURE_0_2_7.md).
- [Визуальная библия Новой Эдем](03_WORLD/NEW_EDEN/VISUAL/VISUAL_BIBLE.md) — художественный стандарт и качество.
- [Visual Development 1.0](03_WORLD/NEW_EDEN/VISUAL/VISUAL_DEVELOPMENT.md) — конкретный вертикальный срез стартовой долины.

## 04 — Technical

- [Authentication Alpha/Beta 1.0](04_TECHNICAL/AUTHENTICATION_ALPHA_BETA_1_0.md) — требования и состояние серверных ограничений.

- [Unity visual audit](04_TECHNICAL/UNITY_VISUAL_AUDIT.md) — версия Unity, фактическая структура сцены, существующие шейдеры и статус визуальных изменений.
- [Импорт топологии Новой Эдем 0.1](04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md) — проверка и импорт макросетки 1° в Unity; статус candidate и ограничения данных.
- [Unity Validation & Scene Repair 1.0, Draft PR #42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) — отдельная ветка восстановления `FlightPrototype` и проверки сборок.
- [Unity Scene Repair 1.2](PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md) — восстановление `PlanetStart` и `ArrivalTitle`, проверка Inspector и офлайн-переходов.
- Технические архитектурные спецификации добавлять сюда по подсистемам: клиент, сервер, сеть, данные, безопасность, производительность, сборка и обновления.

## 05 — Testing

- [Тест альфы](05_TESTING/ALPHA_TEST.md) — запуск Windows-сервера и проверка Android-клиента.

## Аудит и управление репозиторием

- [Ветки и PR](PROJECT_MANAGEMENT/REPOSITORY_BRANCH_AUDIT_1_0.md)
- [Фактическая интеграция и матрица проверок](PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md)
- [PROJECT_DEVELOPMENT_STATE](PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md) — обязательная контрольная точка: активная ветка, SHA, статус этапов, проверки и следующий шаг.
- [Итоговый отчёт ревизии](PROJECT_MANAGEMENT/REPOSITORY_CLEANUP_REPORT_1_0.md)
- [Unity Validation & Scene Repair 1.0](PROJECT_MANAGEMENT/UNITY_VALIDATION_FINAL_REPORT_1_0.md)

## 90 — Archive

Сюда помещаются только документы, которые заменены или больше не применяются. Каждый архивный документ должен иметь отметку `DEPRECATED`, дату и ссылку на актуальную замену. Не переносить сюда действующие спецификации.

## Как выбрать источник

| Вопрос | Канонический источник |
|---|---|
| Что пользователь утвердил? | `DECISIONS.md` |
| Что сейчас действительно работает? | `STATUS.md`, `ROADMAP.md`, код и результаты проверок |
| Какой продукт строим? | `PROJECT_OVERVIEW.md` |
| Как работает альфа-вход? | `ACCOUNT_ENTRY.md` |
| Как устроен стартовый район? | `PLANET_START.md` и `NEW_EDEN/ALPHA_RULES.md` |
| Какая планета должна быть визуально? | `VISUAL_BIBLE.md` |
| Как строить первый визуальный срез? | `VISUAL_DEVELOPMENT.md` |
| Как устроена экономика NPC? | `ECONOMY_SIMULATION.md` |
| Что проверять на телефоне? | `ALPHA_TEST.md` |

## Правила актуальности

- Не создавай новый документ, если нужная тема уже имеет канонический файл.
- Перед изменением сверяйся с журналом решений и статусом.
- Если документ устарел — обнови его на месте. Если он действительно заменён, пометь DEPRECATED и укажи замену.
- После переноса документов проверь все относительные ссылки.
- Не считай спецификации мира подтверждением реализации в Unity или на сервере.


## Гидрография: геометрия, водные маски и профили 0.3

GeoJSON дополнен шестью осями рек как `river_centerline` и 29 точками продольных профилей. Внутреннее море Эдема, озеро Верхней котловины и Южное море Ауриса обозначены отдельными водными объектами; их поверхности отделены от батиметрии. Выполнена базовая проверка самопересечений полигональных колец: в 14 проверенных кольцах пересечений не обнаружено. При этом водные полигоны пока пересекаются с внешними контурами материков как overlay-слой; топологическое разделение суши и воды, GIS-валидация и проверка пролива ещё не выполнены. Документы: `03_WORLD/NEW_EDEN/HYDROGRAPHY_TOPOLOGY_AND_WATER_MASKS_0_3.md`, `03_WORLD/NEW_EDEN/NEW_EDEN_WATER_MASK_0_1.csv`.

- [Водосборы и приоритеты пойм](03_WORLD/NEW_EDEN/DRAINAGE_BASINS_AND_FLOODPLAIN_PRIORITIES_0_1.md) — макрорегистр семи водосборов; границы и поймы пока концептуальные.

- [Единая сетка рельефа и стока 0.2](03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_0_2.md) — DEM 2°, водные маски, батиметрия, Priority-Flood, D8 и накопление стока.
- [CSV сетка рельефа и гидрологии 0.2](03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_0_2.csv) — 16 200 ячеек.
- [Проверка сетки рельефа и стока 0.2](03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_VALIDATION_0_2.md).

- [Водосборы и поймы 0.2](03_WORLD/NEW_EDEN/DRAINAGE_BASINS_AND_FLOODPLAIN_PRIORITIES_0_2.md) — первые 14 растровых классов водосборов; не финальные векторные границы.
- [Сводка растровых водосборов](03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_0_1.csv).

- [Сетка рельефа и гидрологии 1°](03_WORLD/NEW_EDEN/TERRAIN_HYDROLOGY_GRID_1DEG_0_1.md) — уточнённая сетка 64 800 ячеек с речными руслами, D8 и растровыми водосборами.
- [CSV сетка рельефа и гидрологии 1°](03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv).
- [Сводка водосборов 1°](03_WORLD/NEW_EDEN/NEW_EDEN_DRAINAGE_BASIN_RASTER_1DEG_0_1.csv).

- [GIS и гидрологическая проверка 1.0](03_WORLD/NEW_EDEN/NEW_EDEN_GIS_HYDROLOGY_VALIDATION_1_0.md) — проверка колец GeoJSON, графа D8 1°, непрерывности шести русел и известных ограничений топологии.

- [Аудит береговой топологии 0.4](03_WORLD/NEW_EDEN/COASTAL_TOPOLOGY_AUDIT_0_4.md) — межполигональные конфликты материков, островных групп и водных объектов; геометрия не исправлялась автоматически.

- [Подготовка разделения суши и воды 0.1](03_WORLD/NEW_EDEN/LAND_WATER_PARTITION_PREPARATION_0_1.md) — выполнено Boolean Difference: внутреннее море и озеро вырезаны из Эдема, Южное море — из Ауриса; островные конфликты и пролив оставлены открытыми.

- [Береговая топология — предложение 0.2](03_WORLD/NEW_EDEN/COASTAL_TOPOLOGY_PROPOSAL_0_2.md) — отдельный кандидат-слой с предложенными переносами островных групп 2, 4 и 5 и водным коридором восточного выхода Внутреннего моря; не утверждённый канон.
- [GeoJSON кандидатов береговой топологии 0.2](03_WORLD/NEW_EDEN/NEW_EDEN_COASTAL_TOPOLOGY_PROPOSAL_0_2.geojson).

- [Единый кандидат разделения суши и воды 0.3](03_WORLD/NEW_EDEN/LAND_WATER_PARTITION_CANDIDATE_0_3.md) — производные полигоны четырёх материков, связное Внутреннее море с коридором пролива, озеро, Южное море и предложенные острова.
- [GeoJSON единого кандидата суши и воды 0.3](03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_3.geojson).

- [Геодезическая оценка и сверка DEM/гидрологии 0.1](03_WORLD/NEW_EDEN/GEODESIC_AREA_AND_DEM_RECONCILIATION_AUDIT_0_1.md) — сферические оценки площадей/периметров и аудит расхождений с 1° сеткой.

- [Полный набор островных групп и топологическая проверка 0.4](03_WORLD/NEW_EDEN/ISLAND_GROUPS_TOPOLOGY_AND_DEM_RECONCILIATION_0_4.md) — инвентарь всех семи групп и проверка пересечений.
- [GeoJSON land/water candidate 0.4](03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_4.geojson) — четыре материка, водные полигоны и все семь островных групп.

- [Повторная сверка семи островных групп с DEM 1° — аудит 0.5](03_WORLD/NEW_EDEN/ISLAND_DEM_RECONCILIATION_AUDIT_0_5.md) — 125 остаточных несовпадений, снижение с 229 после включения всех групп.

- [Raster-aligned island clusters and coastal reconciliation 0.6](03_WORLD/NEW_EDEN/RASTER_ALIGNED_ISLANDS_AND_COASTAL_RECONCILIATION_0_6.md) — шесть растровых островных кластеров и повторная сверка 64 800 ячеек.
- [GeoJSON land/water candidate 0.6](03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_6.geojson) — технический кандидат с растровыми контурами островной суши.

- [Coastal boundary reconciliation 0.7](03_WORLD/NEW_EDEN/COASTAL_BOUNDARY_RECONCILIATION_0_7.md) — локальная корректировка побережья Ауриса; 64 800/64 800 центров land/water согласованы.
- [GeoJSON land/water candidate 0.7](03_WORLD/NEW_EDEN/NEW_EDEN_LAND_WATER_PARTITION_CANDIDATE_0_7.geojson) — технический кандидат с нулём несовпадений центров растровых ячеек.

- [Связность городов и малых поселений 0.1](03_WORLD/NEW_EDEN/CITY_SETTLEMENT_SPATIAL_CONNECTIVITY_0_1.md) — расстояния до ближайших городов, региональная обособленность поселений и ограничения для будущей транспортной сети.

- [Региональные требования малых поселений 0.1](03_WORLD/NEW_EDEN/SETTLEMENT_REGIONAL_REQUIREMENTS_0_1.md) — функциональные зоны, инфраструктурные требования и природоохранные ограничения пяти поселений.


- [Аудит речного региона Эдема 0.1](03_WORLD/NEW_EDEN/EDEN_RIVER_REGION_SPATIAL_HYDROLOGY_AUDIT_0_1.md) — сверка стартовой колонии, Речного форпоста и Заводи по DEM 1°, D8, накоплению стока и профилю главной реки; координаты не менялись.

- [Физико-географическое уточнение долины главной реки Эдема 0.1](03_WORLD/NEW_EDEN/EDEN_MAIN_RIVER_VALLEY_PHYSICAL_REFINEMENT_0_1.md) — продольная и поперечная структура долины, критерии выбора площадок Новой Эдем, Речного форпоста и Заводи; без изменения координат и DEM.

- [Спецификация локального топографического картирования речной долины Эдема 0.1](03_WORLD/NEW_EDEN/EDEN_RIVER_LOCAL_TOPOGRAPHY_MAPPING_SPEC_0_1.md) — уровни разрешения, приоритетные зоны, слои DEM/гидрографии/паводков и критерии приёмки; без создания синтетических высот.


## Корабли: оснащение, компоненты и чертежи

- [Унифицированная система оснащения 0.1](02_GAMEPLAY/UNIFIED_SHIP_FITTING_0_1.md) — 18 canonical hull classes, пять групп слотов и базовая матрица.
- [Размеры модулей, бюджеты и ангары 0.1](02_GAMEPLAY/SHIP_FITTING_LIMITS_AND_HANGARS_0_1.md) — размеры S/M/L, PWR/CPU/THR, HCU и DC/FC.
- [Модули, компонентные чертежи и fitting 0.1](02_GAMEPLAY/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1.md) — 26 модулей/аппаратов, 45 blueprint definitions, производство, общий рынок, установка/снятие и хранение в ангарах.
