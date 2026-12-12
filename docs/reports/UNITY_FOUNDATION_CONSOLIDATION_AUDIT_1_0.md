# Unity Foundation Consolidation Audit 1.0

**Дата** — 12 декабря 2026 года. **Статус — PARTIAL.** Независимый аудит дерева и плана завершён. Базовые C#-тесты сервера и проверки геоданных прошли. Свежая приёмка Unity заблокирована отсутствием закреплённого редактора.

**Решение.** Использовать текущую `integration/eternal-galaxy-unified-review` как источник будущей отдельной интеграционной ветки. Сначала подтвердить единый игровой старт и повторяемую сборку на закреплённой версии, затем переносить выбранные подсистемы. Сквозная рабочая планета сейчас не подтверждена. Сцену высадки, сферическую диагностику, макрорельеф, L1 и орбитальный прототип необходимо связать через общий контракт данных и переходов.

## 1. База и метод

Базовая ветка `integration/eternal-galaxy-unified-review`, SHA `11f31edb706f27e01f460fdd9008d75b41007b4d`. Удалённая вершина совпала перед созданием новой ветки `audit/new-eden-unity-foundation-consolidation-1-0`. Отдельная рабочая копия начиналась чистой.

Сначала прочитаны [AGENTS](../../AGENTS.md), [INDEX](../INDEX.md), [STATUS](../STATUS.md), [DECISIONS](../../DECISIONS.md), [обзор проекта](../01_PRODUCT/PROJECT_OVERVIEW.md), [канонический ROADMAP](../01_PRODUCT/ROADMAP.md), [готовность планеты](../03_WORLD/NEW_EDEN/PLANET_READINESS_AUDIT.md) и [аудит интеграции](../PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md). Затем сверены [Unity Visual Audit](../04_TECHNICAL/UNITY_VISUAL_AUDIT.md), [Topology Import](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md), [Scene Repair 1.2](../PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md), [Physical Logistics](../03_WORLD/NEW_EDEN/PHYSICAL_LOGISTICS_1_0.md) и отчёты отдельных доноров под фиксированными SHA.

Список удалённых heads взят через `git ls-remote --heads origin`. Неглубокий локальный граф дополнен `git fetch --unshallow --filter=blob:none --no-tags --no-auto-maintenance --refmap= origin <refs>`. После команды репозиторий не shallow. Команды `git merge-base`, `git rev-list --left-right --count integration...tip` и `git ls-tree -r` сравнивают вершины без слияния и переключения целевых веток. `Вперёд/позади` в таблице указано относительно базы аудита. Git-ветка не записывает имя исходной ветки при создании. В таблице отмечены доказуемые общие коммиты и названия донорских веток там, где старт подтверждается путём родителей.

Для Unity-счётчиков сравнивались снимки `Assets/`, `Packages/` и `ProjectSettings/` от общего коммита до вершины. В дельту входят `.meta` и удаления. **Совпало** означает тот же путь и объект на вершине integration, **параллельно** — обе стороны меняли путь и результат отличается, **добавить/изменить** — собственная дельта ветки при неизменном пути integration от общего коммита. Это классификация путей, а не доказательство текстового конфликта. Для уже включённых веток дельта относительно точки пересечения равна нулю. Детали остальных снимков приведены в приложении.

Кандидатные слои сохранены раздельно. EG‑018 утверждает компоновку 0.2 на уровне концепции. Геометрия 0.3 — проектная, partition 0.7 и Group 5 Relocation — разные кандидаты. Утверждённая цель — **1 000 NPC на всю Новую Эдем**, не число текущих runtime-объектов. Запись EG‑020 прочитана в более поздней [ветке Таргона](https://github.com/i-strannik-i/eternal-galaxy/blob/78d311bd1afde6910ecc163c9556dd30ad9c3197/DECISIONS.md), в базе аудита этой записи ещё нет. Схемы распределения населения, площадки городов и региональные трассы остаются проектными.

## 2. Сравнение существенных веток

| Ветка | Базовая связь | HEAD | Вперёд / позади | Unity-пути | Уникальность, риски и решение |
| --- | --- | --- | ---: | --- | --- |
| `integration/eternal-galaxy-unified-review` | Проверяемая основа | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 0 / 0 | 0 | Исторические игровые сцены и серверная совместимость, два topology preview и импортёр. Игровая основа |
| `prototype/new-eden-l1-regional-streaming-pilot-1-0` | От relief/coast `17f98f4689b2de663cea497f9c6ba1075434e365`. Общий с integration — её HEAD | `e04278fef7514265fcc323282c1833c640bdc0dc` | 13 / 0 | 48 собственных, 13 добавлений и 1 изменение поверх Orbital V1.1 | L1 state machine, снимок окна, отдельная сцена и shader. Есть прямой прирост от V1.1, включая врезку в тот же макромеш. Пригоден после приёмки L0, с текущим окном только как диагностика |
| `feature/new-eden-planetary-world-1-1` | Общий `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6`. Перенос старого world начинается `39f08ea3814d2e8100b0b6cdebb7a1d0e5fb60e5` | `da1980a9552b64b211b4b9e6d9145849715d05c5` | 21 / 30 | 5 собственных | Ранний макромеш, HUD транспорта и изменения полей городского реестра. Дублирует семейство макромеша, порядок переноса HUD проверять против стабилизации. Реестр не переносить в техническом проходе |
| `design/new-eden-targon-regional-data-readiness-1-0` | Мастерplan `e390ac0ce5ac98baebffd08fbdaf8b5a787a165d` после HEAD integration | `78d311bd1afde6910ecc163c9556dd30ad9c3197` | 4 / 0 | 0 | Требования и ограничения данных. Источники годятся для планирования, Unity-кода для переноса нет |
| `integration/physical-logistics-reconcile` | Общий commit равен HEAD reconcile, это исторический предок integration | `9a7ca681557940400eead6202e140c184a79f5d2` | 0 / 66 | 0 | Уже в истории integration. Серверные партии, фоновый тик, реестры и тесты используют текущую серверную версию. Перенос не нужен |
| `feature/new-eden-world-android-integration-1-0` | От `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6` | `f49f750767e22140ffde237c09a9ae9023b2add2` | 3 / 30 | 1 совпал | `NewEdenAndroidBuild.cs` уже побайтно равен integration. Ветка также меняла два workflow. Повторный перенос entry point и workflow не нужен |
| `feature/new-eden-global-macro-relief-preview-0-1` | От HEAD integration. Внутри ветки также есть 0.2 | `44bc06cf9fd8b1a405e250d99b7068aaea430dd9` | 8 / 0 | 8 собственных | Автономная сцена макрорельефа, нормали, FPS и управление касанием. Донор standalone-сцены и проверок. Различающийся C# с тем же GUID нельзя добавлять второй копией |
| `feature/new-eden-orbital-visual-slice-v1` | От V1 Data Contract `38376e5af802bc9daf847b549ce5d5c134748186` после integration | `cd26a7c67aedf349f6a9091bc895205e18487504` | 7 / 0 | 33 собственных | Исходный независимый орбитальный комплект, целиком унаследован V1.1/L1. Исторический визуальный эталон |
| `feature/new-eden-orbital-visual-refinement-v1-1` | От Orbital V1 `cd26a7c67aedf349f6a9091bc895205e18487504` после integration | `6d90cba85d94c1fb02ec1dbb37c0c0124ec17b4c` | 9 / 0 | 35 собственных | Предпочтительный донор рендера. V1.1 наследует V1, L1-пилот наследует V1.1. Использовать после проверки общего макромеша |
| `audit/new-eden-relief-coast-detail-strategy-1-0` | От Orbital V1.1 `6d90cba85d94c1fb02ec1dbb37c0c0124ec17b4c` | `17f98f4689b2de663cea497f9c6ba1075434e365` | 10 / 0 | 35, унаследованы | Граница требований к рельефу и берегу, собственного Unity-кода поверх V1.1 нет |
| `feature/new-eden-planetary-world-1-0` | От rebuild `175df476cd293bd559e8c2a45e651b4f13624e5a` | `9ee376fe9b1b7929f07f0fb7d83b81739c87b13c` | 22 / 90 | 2 собственных, 1 параллельный | Макрокласс совпадает с world 1.1, транспорт расходится с текущим. Источник истории, повторно не переносить |
| `feature/new-eden-mobile-controls-1-0` | От gameplay Android `f49f750767e22140ffde237c09a9ae9023b2add2`. Общий `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6` | `f3361a3347f50a28923033045b87fbbe297f54ae` | 93 / 30 | 12 собственных, 1 параллельный | Одновременно input, spawn, Android entry point, погода/шейдеры и wildlife. Только точечные кандидаты после воспроизведения дефекта. Дизайн флоры, фауны и смены окружения требует отдельной приёмки |
| `feature/new-eden-physical-logistics` | Общий `integration/new-eden-consolidation`, `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | `5ed2fbd21d10f5bc0b0b64fadb8c31cee5f41924` | 64 / 406 | 3 собственных | Сборка `SettlementNpcIdentity.cs` + изменение `PlanetStart.Settlement.cs`. Серверные файлы в integration развивались отдельно. Реестр ID — кандидат точечного переноса, не повторная интеграция сервера |
| `codex/new-eden-planet-atlas` | Общий `codex/new-eden-economy`, `acf216a762fc9bd2bdd750572f532a4c7b03cb5f` | `eab684ac0b88ca3423ed08a64915273d979715a0` | 2 / 543 | 8 собственных, 5 параллельных | Отдельный UI атласа и изменения PlanetStart/воды/неба. Структура карты может служить референсом, старый набор partial-классов не возвращать |
| `fix/new-eden-planet-test-stabilization-1-0` | Удалённая ветка равна базе; локальный потомок из worktree | remote `11f31edb706f27e01f460fdd9008d75b41007b4d` / local `3ed5e3b69628068dc1d55c275c285489c58f4905` | 0 / 0; local 1 / 0 | local 3 собственных | Раздельный Planet Test, ошибка суша/вода исправлена в локальном кандидате, безопасная зона HUD. Локальный SHA не считать опубликованным |
| `fix/android-il2cpp-physics-preservation` (только локальная) | От HEAD integration | `5ecccfae0186475f63f260a6040981d10db98760` | 2 / 0 | 2 собственных | Минимальный по типам linker descriptor для legacy Android. Сборка и BlueStacks подтверждены ранее на реализации `09a532c82655c212304ad2b5199ef0a0009b9c1e`. Физический Android не проверен |
| Scene Repair 1.0 / 1.1 / 1.2 и rebuild topology | Исторические предки integration | SHA и отставание в приложении | 0 уникальных | 0 | Восстановление исходных GUID, bootstrap и валидатор уже включены. Не повторять перенос |

При сверке файлов подтверждено, что `NewEdenOrbitalVisualSlice.cs` и все орбитальные шейдеры на L1-tip побайтно совпадают с V1.1. L1 меняет общий файл макрорельефа и добавляет 13 путей вместе с `.meta`. Самостоятельная ветка Macro 0.2 содержит другой файл макрорельефа и другой контроллер камеры. World 1.0 и 1.1 совпадают по макроклассу. Эти ветки нельзя оценивать только по счётчику впереди/позади.


## 3. Сцены, старт и зависимости

Сканер прочитал 72 отслеживаемых файла Assets без `.meta`, 87 GUID из `.meta` (включая папки) и шесть файлов Unity YAML (пять сцен и Build Settings). Дубликатов GUID, осиротевших `.meta` или файлов Assets без своего `.meta` не найдено. Все ненулевые внешние ссылки сцен разрешились в дерево репозитория. Все шесть `m_Script` связаны с существующими C#-файлами, пустых `m_Script` нет. Это проверка ссылок в YAML. Успешный импорт MonoScript, соответствующие типы и runtime-объекты требуют Editor.

| Сцена | Bootstrap и YAML | Build Settings / явные сборки | Роль |
| --- | --- | --- | --- |
| [ArrivalTitle](../../Assets/Scenes/ArrivalTitle.unity) | `ArrivalTitle.cs`, 1 script ref, GUID `f4c4ee9404534facbf6576539fb67bfc` | Ручной список: вторая. Windows validation: четвёртая. Legacy Android: первая | Канонический игровой вход и переход по имени `PlanetStart` |
| [PlanetStart](../../Assets/Scenes/PlanetStart.unity) | `PlanetStart.cs`, 1 script ref, GUID `c809f45586854d16a443639a08d29ddc` | Ручной список: третья. Windows validation: пятая. Legacy Android: вторая | Каноническая стартовая поверхность и учебная орбита |
| [FlightPrototype](../../Assets/Scenes/FlightPrototype.unity) | `FlightPrototype.cs`, 1 script ref, GUID `e138a904b5db4901a9bc502e7254e6ab` | Только Windows validation из этих профилей, третья | Изолированная регрессия управления кораблём |
| [NewEdenPlanetPreview](../../Assets/Scenes/NewEdenPlanetPreview.unity) | `NewEdenPlanetTopologyPreview`, 1 script ref, GUID `6c2d9e4f1a7b4c8d9e0f123456789abc` | Windows validation: первая. Ручной список и Legacy Android не включают её | Диагностика partition 0.7, маска через Resources fallback |
| [NewEdenPlanetPreview_Group5RelocationCandidate](../../Assets/Scenes/NewEdenPlanetPreview_Group5RelocationCandidate.unity) | 2 script refs, общий preview и `NewEdenPlanetTransportTest` GUID `72e8a43c91b64f1fa8d2e7c5b9a04163`. Ещё 2 ссылки на TextAsset маски | Ручной список: первая. Windows validation: вторая. Legacy Android не включает. Локальный Planet Test: единственная | Отдельная кандидатная диагностика транспорта и берега |

**Конфликт точки входа.** Три разных списка имеют разные первые сцены. Ручной билд по [EditorBuildSettings](../../ProjectSettings/EditorBuildSettings.asset) стартует из Group 5, [UnityValidation.BuildWindows](../../Assets/Editor/World/UnityValidation.cs) из базового preview, [NewEdenAndroidBuild](../../Assets/Editor/World/NewEdenAndroidBuild.cs) из ArrivalTitle. Исторический Windows x64 PASS включает пять сцен, но сам запуск процесса с первым preview не подтверждает игровой Windows-старт. Игровой и диагностические профили нужно фиксировать отдельно. Текущий валидатор Windows делает BuildPlayer до вызова `Validate()`, а импорт DEM находится внутри `Validate()`. Если добавить сцену, требующую сгенерированный DEM, понадобится импорт перед BuildPlayer.

**Пакеты и шейдеры.** [Manifest](../../Packages/manifest.json) содержит пять модулей: AI, AndroidJNI, IMGUI, JSON, UnityWebRequest. Отслеживаемых `packages-lock.json`, `GraphicsSettings.asset`, `QualitySettings.asset` и `ProjectSettings.asset` нет. Подтверждена ориентация на Built-in по шейдерам `UnityCG.cginc` и `AutoLight.cginc`, собственный `CelestialSky.cginc` присутствует для всех трёх подключений. Приёмка должна фиксировать фактические runtime-настройки Unity по чистому checkout. `Shader.Find("Standard")` и fallback `Unlit/Color` в диагностических сценах требуют проверки доступности в Player. Наличие имён в исходнике не гарантирует, что варианты шейдера попали в билд. Изменять render pipeline не требуется.

Из 23 буквальных вызовов `Resources.Load` для разных путей 20 разрешены. Три отсутствующих `Arrival/ServerEndpoint`, `Arrival/LocalServerCertificateSha256` и `Arrival/TrustedLanServer` предусмотрены как опциональные входы с проверкой null. Офлайн-тест может идти без них. LAN должен проверяться на тестовом сервере, конфигурации и сертификате. Динамические имена `Colonists/{model}` и `{model}Color` сверены с мужской/женской моделью, текстурами и `Eyes` в Resources. LFS pointer вместо бинарного актива не найден. Импорт FBX, генерация материалов, фактическое небо и shader variants требуют запуска.

**Данные и Editor.** [NewEdenTerrainGridImporter](../../Assets/Editor/World/NewEdenTerrainGridImporter.cs) читает [CSV 1°](../03_WORLD/NEW_EDEN/NEW_EDEN_TERRAIN_HYDROLOGY_GRID_1DEG_0_1.csv), создаёт `NewEdenTerrainGrid_1deg_0_1.asset` через `AssetDatabase` и при повторном импорте обновляет существующий объект. [NewEdenTerrainGridAsset](../../Assets/Scripts/World/Topology/NewEdenTerrainGridAsset.cs) задаёт схему, а сгенерированный ScriptableObject в базе не хранится. Отсутствие сгенерированного ресурса нормально для чистого checkout базы, но блокирует запуск донорского macro/orbital/L1 без нужного импорта. Проверка повторного GUID применима к одному checkout, где импортируемый asset уже существует. В соседних чистых копиях нельзя полагаться на одинаковый локально сгенерированный GUID.

## 4. Фактическое состояние систем

| Система | Реализация на текущей базе | Граница проверки и необходимая связь |
| --- | --- | --- |
| Старт, поверхность, гора, река | [PlanetStart.Awake](../../Assets/Scripts/PlanetStart.cs) создаёт camera/light/sky и запускает `BuildOutpost`. [Landscape](../../Assets/Scripts/PlanetStart.Landscape.cs) строит mesh и MeshCollider, использует процедурное поле высоты, растительность и бассейн. [VisualDevelopment](../../Assets/Scripts/PlanetStart.VisualDevelopment.cs) строит хребты, речные сечения, берега, камни и камыш | Локальные Unity-координаты и процедурная речная сетка. Привязка высадки к глобальному DEM или G отсутствует. Исторические Play Mode-данные отделены от текущего статического статуса |
| Колония, управление, погода | [Settlement](../../Assets/Scripts/PlanetStart.Settlement.cs), [Architecture](../../Assets/Scripts/PlanetStart.Architecture.cs), [Eden](../../Assets/Scripts/PlanetStart.Eden.cs) строят район, точки услуг и HUD. `CharacterController`, старый `Input`, клавиатура, сенсорный джойстик, свайп, pinch и камера в `PlanetStart.cs`. [Weather](../../Assets/Scripts/PlanetStart.Weather.cs) и [Celestial](../../Assets/Scripts/PlanetStart.Celestial.cs) ведут свет, небо и дождь | Прототип стартового района. Физический Android, полный HUD-цикл на текущем клиенте, сохранение заданий и совместный живой сеанс требуют приёмки. Наличие исходников pinch не подтверждает жесты на устройстве |
| Сферическая поверхность | [TopologyPreview](../../Assets/Scripts/World/Topology/NewEdenPlanetTopologyPreview.cs) группирует маску O/S/W/K/L в меши на постоянном радиусе 100. Валидация задаёт 19 UInt16-мешей, 1 036 800 вершин и 5 материалов на вариант. [Pipeline импорта](../04_TECHNICAL/NEW_EDEN_TOPOLOGY_IMPORT_PIPELINE_0_1.md) описывает независимый DEM | Статически подключена сфера классов. Высота определяется постоянным радиусом, DEM и depth не двигают её. Карта района связана с локальными объектами, всепланетарной игровой карты и перехода к локальному mesh нет |
| DEM и макрорельеф | На базе присутствует 64 800 центров 1°, гипсометрия, depth, гидрологический слой и импорт. Непосредственная геометрия рельефа существует в отдельных донорских макро/орбитальной/L1 ветках | Авторский модельный макрорельеф, без физического датума. У доноров общие вершины и нормали по ячейкам, замкнутый шов, отдельные полюса. Радиус и масштаб preview не измеряют планету. Не выводить пригодность площадок из 1° |
| Стартовая орбита | [PlanetStart.Orbit](../../Assets/Scripts/PlanetStart.Orbit.cs), [Spaceport](../../Assets/Scripts/PlanetStart.Spaceport.cs), [FlightSchool](../../Assets/Scripts/PlanetStart.FlightSchool.cs) строят учебную орбиту, станцию, подход, возвращение и портал. Вид на планету — сфера с `EdenSurface.jpg`, облаками, атмосферой и светом. Цели заданы в локальных координатах | Игровой связующий маршрут уже выражен в коде. Сфера с текстурой, локальный полёт и возвращение не подключены к физическому DEM, общим высотам или региональной подгрузке |
| Население и логистика | `PopulationAccounting/PopulationLedger` и `CityDefinition/registry` присутствуют как модели. Местные NPC, цикл мастерской/рынка и API логистики существуют. [NewEdenLogistics.cs](../../Server/NewEdenLogistics.cs) и серверные тесты ведут партии/товары | У модели нет доказанной планетарной симуляции 1 000 NPC. Визуализация грузов на основании серверных партий и двухклиентская синхронизация впереди. Не превращать декоративных жителей в авторитетный реестр |

### Региональный L1

Проверен код `2153f46d44bc15d4a924fa1dda13da47c65bc017`, отчёт и состояние ветки `e04278fef7514265fcc323282c1833c640bdc0dc`. [Отчёт с Evidence Correction](https://github.com/i-strannik-i/eternal-galaxy/blob/e04278fef7514265fcc323282c1833c640bdc0dc/docs/reports/NEW_EDEN_L1_REGIONAL_STREAMING_PILOT_1_0_REPORT.md).

- `NewEdenL1PatchSource.cs` фиксирует окно **66–70° в. д., 45–49° с. ш. G** и хеш входного CSV. `NewEdenL1PilotTools.cs` проверяет хеш, строит исходные пары позиций/нормалей, сохраняет бинарный снимок из 25 пар в каталоге отчёта, а при отдельной Windows-сборке копирует его в `_Data/NewEdenL1TestWindow.bytes`. Снимок отслеживается на ветке, обычный билд по Build Settings его так не копирует. Для Android размещение payload и API доступа должны быть спроектированы и проверены отдельно.
- `NewEdenL1Pilot.cs` отдаёт вырезанный макроучасток отдельным L0-родителям и выбирает четыре квадранта по камере (вход 32, выход 42 условных Unity units). Источник L1 — интерполяция того же DEM 1° и отдельная синтетика для проверки стыков. 65×65 вершин патча не означают дополнительные измерения. По границе используются исходные позиции и нормали, морфинг переводит детей между состояниями. Визуальную/геодезическую эквивалентность на новой сетке предстоит проверять.
- `NewEdenL1Streaming.cs` ведёт ревизии запросов, одну рабочую задачу с `CancellationToken`, read/validation, отказ от устаревших результатов, максимум один upload за кадр и совместную публикацию готового пакета. При сбое сохраняет родителей. На выгрузке обращает morph и возвращает L0, перед разрушением детей включает родителя. `Dispose()` отменяет работу и очищает ссылки/ресурсы. Эта архитектура — донор подгрузки. Она не предоставляет универсальный каталог, покрытие городов, асинхронный мобильный I/O и бюджет для многих регионов.
- Ранее на отдельном Windows Player подтверждены завершённое возвращение к L0 и запрос из локального файла при пустом кэше приложения. «Холодный» здесь не означает сброшенный файловый кэш ОС. Счётчики активного покрытия 258 452 → 275 316 согласованы: четыре ребёнка добавляют 16 900 вершин и заменяют 36 вершин родителей. Эти результаты принадлежат отдельному инструментированному Player.
- Тестовое окно лежит отдельно от обоих городских ориентиров. [Готовность Таргона](https://github.com/i-strannik-i/eternal-galaxy/blob/78d311bd1afde6910ecc163c9556dd30ad9c3197/docs/03_WORLD/NEW_EDEN/TARGON_REGIONAL_DATA_READINESS_1_0.md) и [проверка земного DEM](https://github.com/i-strannik-i/eternal-galaxy/blob/445c202921562fc6f8a111adba43f2397d4fe0d0/docs/reports/TARGON_EARTH_ANALOG_COVERAGE_FEASIBILITY_AUDIT_1_0.md) дают границы задачи, но не предоставляют авторский детальный регион Таргона. Реальная региональная геометрия G, переход на функциональный PlanetStart и физическая привязка высот остаются блокерами расширения L1.

### Орбитальные варианты

Оставить `PlanetStart.Orbit` владельцем живого перехода и игровой логики маршрута. Рендер-донор — **Orbital V1.1**, кодовый SHA `90f868a5e8df96fe4b0b8f795703e3c420e496c5` после V1. V1 построил сферическую геометрию по DEM, отдельные материалы суши/воды, атмосферу, облака, освещение и диагностические контуры. V1.1 добавил оптическую текстуру высоты/глубины и общую оценку берега, сгладил видимый переход, сохранил шов, полюса, смену дня и ночной обод. Контуры «DEM shore», Partition 0.7 и Group 5 остаются независимыми представлениями. У V1.1 есть Editor/Win64 evidence на отдельном снимке, GPU-время и Android там не подтверждены. Камера near/far и часть «L0/L1» в названии orbital slice означают режимы наблюдения, а подгрузку патчей ведёт именно L1 pilot. [Orbital V1.1](https://github.com/i-strannik-i/eternal-galaxy/blob/6d90cba85d94c1fb02ec1dbb37c0c0124ec17b4c/docs/reports/NEW_EDEN_ORBITAL_VISUAL_REFINEMENT_V1_1_REPORT.md).

Переносить рендер через один экземпляр общего макромеша, с изолированной диагностической орбитальной сценой до приёмки. При будущей игровой связке `PlanetStart.Orbit` должен передавать ему согласованные ориентацию, свет и данные карты. Обратный переход возвращает тот же профиль, позицию и управление в стартовой сцене. Регион за границей готового игрового окна остаётся обзорным до своего источника данных. Двойной рендер DEM + overlay не должен молча менять столкновения или кандидата берега.


## 5. Конфликты и блокеры по приоритету

| Приоритет | Найденное состояние | Что требуется до объединения |
| --- | --- | --- |
| P0 · воспроизводимость | Закреплённая `6000.0.77f1` отсутствует по зарегистрированному пути и в проверенных каталогах. Компиляция и Play Mode текущего исходника не запускались | Доступный Editor нужной ревизии, чистый импорт, открытие пяти сцен, успешный игровой маршрут на Windows. Для Android нужны те же Editor и версия SDK/NDK/JDK, аппаратный ARM64 в отдельной приёмке |
| P0 · стартовые профили | Три разных первых сцены, `BuildWindows` импортирует DEM после сборки. Изолированные донорские сцены требуют отдельного импорта или снимка | Фиксировать явные и проверяемые списки сцен. Legacy Client начинает в ArrivalTitle, Planet Test в кандидатной сцене. Перед глобальным билдом импорт и проверка версии DEM выполняются до BuildPlayer |
| P0 Android · рантайм IL2CPP | В базе нет `Assets/link.xml` и ограниченного Planet Test linker hook. В `PlanetStart.Part()` строка 601 разыменовывает Collider. Исторический APK на отдельной проверке потерял тип `CapsuleCollider` при `Minimal`, из-за чего генерация высадки остановилась. Удаление SphereCollider подтверждалось в output, отдельный runtime-вызов SphereCollider причиной сбоя не установлен | При воспроизведении на legacy проверить точечный descriptor `09a532c82655c212304ad2b5199ef0a0009b9c1e`. У Planet Test — ограниченный на Application ID hook из `3ed5e3b69628068dc1d55c275c285489c58f4905`. Проверять итоговую регистрацию типов и старт с полным logcat. Глобальный stripping сохранить |
| P1 · два рулевых интерфейса и физическая граница | Base `NewEdenPlanetTransportTest.cs` вносит долготу до land-check. Это позволяет изменять долготу даже при отклонении следующей широты. `RoundToInt` расходится с правилом выбора ячейки из spatial contract на точной границе. Исправление `MoveTo` и floor есть в локальном кандидате, а world 1.1 отдельно меняет HUD того же класса | Условие суши должно применяться к обеим координатам до изменения состояния. Сохранить GUID, тесты на четырёх направлениях, переходах L→O и ±180°, переключение air/ground, safe area и pinch |
| P1 · один тип макрорельефа | Один и тот же класс `NewEdenPlanetMacroTerrainPreview` в World 1.0/1.1, Macro standalone, Orbital V1, V1.1 и L1. Общий GUID `8c0c6b7b2c4a4b0d9e3f5a6c7d8e9012`, но разные blobs `79fbd320… / d25ea475… / 66ea2f04… / d3a08d42… / ae207bb6…`. У `NewEdenMacroOrbitControls` такой же риск: standalone и остальные варианты делят `f93367c2ec98439083a76096a6fab44a`, blobs `250b06c2…` и `c5bd049d…` | Один C# и один `.meta` на тип. Сначала взять общую реализацию из V1.1, затем применить только изменение выделения окна из L1. Standalone-сцену адаптировать к тому же типу. Выбрать один ввод и проверять сериализованные свойства |
| P1 · две семантики берега | Меш DEM 1°, водная глубина и маски 0,5° могут выражать разные береговые линии. Группа 5 имеет историческую коллизию на базовой маске. Предрелизный сценарий не закрепляет географический вариант | Сохранить явные версии и статус. Сравнение слоёв в Editor без общего автоматического исправления. Для физических столкновений и берега нужно решение владельца. Технический preview работает до такого решения без канонизации |
| P2 · детали Таргона и кадр G | Макрорельеф 1°, исходные позиции Unity и цифровая сфера не дают региональный datum, масштаб, проекцию и переход к PlanetStart. Земные окна проверены только для источников/каталога и выборочных пикселей | Определить формат регионального пакета и принятую систему преобразований. Утвердить зональные источники в отдельной задаче. Сохранять проектные якоря отдельно от диагностического окна, синтетики и отметок DEM 1° |
| P2 · сквозной игровой маршрут | В живом коде есть стыковка/сцена входа/старт, независимая орбитальная сцена и независимый L1. Их состояние, позиция, свет и управление не связаны. Клиентские квесты, LAN двух клиентов, объекты логистики и NPC несут разные уровни готовности | Сначала офлайн высадка и восстановление HUD, затем задания, сохранение, серверная сессия и проверка по ROADMAP. Орбитальный адаптер сохраняет старый маршрут. Население и логистика получают серверные источники после приёмки игрового среза |

### Что подтверждено и что не запускалось

| Проверка | Статус данного прогона | Доказательство |
| --- | --- | --- |
| База, ветки, файлы, сцены и GUID | VERIFIED на уровне исходников | Git, Python 3.11.9, Unity YAML и meta. Пять сцен, шесть script refs, ноль неразрешённых script GUID и дубликатов GUID в базе |
| DEM/полигон 0.7, маски и топология | VERIFIED | Локальные Python-проверки из шагов workflow, все exit 0. 64 800 строк и уникальных координат 1°. Обе маски воспроизводятся, анализ связности отдельно для каждой |
| Python-тесты проекта | VERIFIED | `python -m unittest discover -s scripts/world -p 'test_*.py'` — 24 пройдено, 0 ошибок |
| Сервер | VERIFIED | .NET SDK 10.0.405, `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --logger "console;verbosity=minimal"` — 56 пройдено, 0 ошибок, 0 пропусков. Restore и Release-выходы сервера и тестов получены в этой команде |
| Unity `6000.0.77f1` (`88f89d0d8b31`) | BLOCKED | Проверка по навыку unity-cli (editors-install.md) и реестру Unity Hub. Запись Hub указывает на отсутствующий `%LOCALAPPDATA%/Unity/EternalGalaxyValidation/6000.0.77f1/Editor/Unity.exe`. Проверены пользовательская установка и каталог Hub. Доступны `6000.6.12f1` и `6000.7.0f1`. Другой редактор не запускался |
| C# и shader compilation в Unity, открытие сцен, Inspector, Play Mode | BLOCKED | Требуется закреплённый Editor. Новый Unity log отсутствует, C# сервера проверялся отдельно |
| Windows Player и Android ARM64/IL2CPP из этой ветки | BLOCKED | Сборка и запуск не выполнялись из-за Editor. Физическое устройство не использовалось. GitHub Actions не запускались вручную |
| Игровые проверки HUD, Unity↔Kestrel, Android и двухклиентский LAN | NOT TESTED | На отдельном [аудите экономики того же базового SHA](https://github.com/i-strannik-i/eternal-galaxy/blob/dfbdf24a5efe874da7bb746809bb8d7444ce2f4f/docs/reports/NEW_EDEN_CURRENT_ECONOMY_CLIENT_ACCEPTANCE_1_0_REPORT.md) подтверждён серверный цикл с рестартом. Клиент и HUD тогда также были заблокированы |

Запущенные команды топологии: `validate_new_eden_topology.py`, `build_new_eden_topology_mask.py --check`, `audit_new_eden_topology_connectivity.py`, `audit_targon_island_group_5.py`, `build_new_eden_group5_relocation_candidate.py --check` и повтор `audit_new_eden_topology_connectivity.py Assets/Resources/World/NEW_EDEN_TOPOLOGY_MASK_GROUP5_RELOCATION_CANDIDATE_0_1.json`. Префикс всех команд — `python scripts/world/`. Статусы остались `candidate_not_approved` и `candidate_relocation_not_approved`. Для 0.1 проверены коды O=207 250, L=47 186, W=390, K=80, S=4 294. Аудит Group 5 базовой геометрии сохранил результат `intersects_and_overlaps_targon_continent_unresolved`.

Исторические свидетельства с другим SHA: [Scene Repair 1.2](../PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md) — Unity/Windows/Play Mode и возврат между историческими сценами на версии до текущей базовой вершины, включая проверку GUID и импорта. Дополнение о collider находится только в локальном `5ecccfae0186475f63f260a6040981d10db98760`, файл `docs/PROJECT_MANAGEMENT/UNITY_SCENE_REPAIR_1_2_REPORT.md`. На коде `09a532c82655c212304ad2b5199ef0a0009b9c1e` исторически подтверждены ARM64/IL2CPP и тестовый офлайн-старт в BlueStacks, без физического телефона. Для будущего эмуляторного прогона использовать существующий BlueStacks App Player 4 по указанию владельца. Показатели Windows/Editor не характеризуют Android.


## 6. Целевая архитектура и последовательность

**Целевая основа.** Текущая integration задаёт сериализованные сцены, существующее игровое состояние и серверный контракт. Игровая линия — `ArrivalTitle → PlanetStart ↔ локальная орбита/Меридиан`. Будущий планетарный слой использует один импортируемый снимок данных для общего проектного кадра G, одну реализацию макромеша, отдельные сравнимые береговые overlays и единую систему регионального стриминга. Управление стартового района и идентичность игрока остаются у игрового bootstrap. Сцены диагностики запускаются явно через свой профиль и сохраняют исходные сценарии.

**Отдельные прототипы до приёмки.** `FlightPrototype`, базовое и Group 5 topology preview, `NewEdenPlanetMacroReliefPreview`, `NewEdenOrbitalVisualSliceV1` и `NewEdenL1StreamingPilot`. Сцены и исторические ассеты сохраняются. Офлайн-транспорт на макромаске и местное управление персонажем не имеют одной физической поверхности. Орбитальная камера и подгрузка L1 имеют разные задачи. Одна реализация макромеша и один spatial snapshot нужны обеим.

| Этап | Донор, SHA и границы работы | Ворота приёмки |
| --- | --- | --- |
| **0. Закрепить чистый baseline** | Основа `11f31edb706f27e01f460fdd9008d75b41007b4d`. Восстановление уже есть из `50a178f5b59a35ecfaf0c973b2b3c67c727c7e43` и `4fdb6feef7b52a551affee05829cb3156b4187dc`. Android-порядок уже есть из `61d5e9a4f5f114cb9311d25dd1fef528cc48a579`. Первыми проверять `ProjectSettings/ProjectVersion.txt`, `EditorBuildSettings.asset`, `Assets/Editor/World/UnityValidation.cs` и `NewEdenAndroidBuild.cs`. Новые явные профили сборки потребуют отдельного изменения | Unity 6000.0.77f1 из чистой копии. 0 ошибок C#/shader compilation, 0 Missing Script во всех пяти сценах, повторяемый импорт, legacy Windows стартует из ArrivalTitle, высадка и возврат. Отдельно запустить обе маски и FlightPrototype. Сохранить build/Editor/Player logs и полный список сцен по профилям |
| **1. Устранить Android и transport-регрессии** | Для legacy локальный `09a532c82655c212304ad2b5199ef0a0009b9c1e` — `Assets/link.xml` и `.meta` при подтверждённом stripping. Для отдельного Planet Test локальный `3ed5e3b69628068dc1d55c275c285489c58f4905` — `Assets/Editor/World/NewEdenPlanetTestAndroidBuild.cs` и `.meta`, узкие изменения `NewEdenPlanetTransportTest.cs`. Точечные решения HUD World 1.1 `a8ae9bcf93348ac64aaf81b09aba12f5b6f67259` и `e568fdabcea49e72ab750acc02525a8b89df9a86` сравнить с локальным кандидатом, применять только устраняющие воспроизведённые перекрытия. Workflow из доноров не нужен для локального прогона | Раздельные APK, имена и Application ID: legacy `com.eternalgalaxy.neweden.offline`, test `com.eternalgalaxy.neweden.planettest`. Установка одновременно, ABI arm64, подтверждённое сохранение коллайдера в linker output, старт без исключений. Проверить четыре направления, L→O, ±180°, переключение режимов, 16:9 и 1600×900, свайп, pinch и полный logcat. Для аппаратной приёмки — физическое ARM64 устройство |
| **2. Закрепить глобальную геометрию и макрорельеф** | Использовать один `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs` с исходным `.meta`, цепочка `d0defdc7adeaa0dcddb57f52d6b929e6df6480ad` → `90f868a5e8df96fe4b0b8f795703e3c420e496c5`. Проверить scoped импорта `NewEdenOrbitalPreviewImport.cs` и условия `Resources.Load`. Для отдельной макросцены кандидат `40b0332fbefb75ce25b73e395d1517b577dec2fc` — `Assets/Scenes/NewEdenPlanetMacroReliefPreview.unity` и её `.meta` после сверки сериализации. Из `b717d20ccfa78d30172ab15340a94144104fd816` проверять только нужные изменения touch controls в `NewEdenMacroOrbitControls.cs`. Существующий `TopologyPreview` и обе маски оставить диагностическими | Оба варианта topology отдельно, сверка масок и 64 800 центров. Один renderer mesh input, общий антимеридиан, полюса, одинаковые нормали на границах, воспроизводимый импорт/билд. Высоты/глубины и land/water классификация сохраняют явные роли. Открыть макро и orbital smoke test в том же Editor и Windows |
| **3. Подключить L1 технически, подготовить один детальный игровой регион** | После L0 принять узкий пакет `2153f46d44bc15d4a924fa1dda13da47c65bc017`. `Assets/Scripts/World/Streaming/NewEdenL1PatchSource.cs`, `NewEdenL1Streaming.cs`, `NewEdenL1Pilot.cs`, `Assets/Editor/World/NewEdenL1PilotTools.cs`, `Assets/Shaders/NewEdenL1Streaming.shader`, `Assets/Scenes/NewEdenL1StreamingPilot.unity` и соответствующие `.meta`. Применить адаптацию окна/снятия родительских вершин к одному существующему макроклассу. Для доказуемого старого прогона использовать ровно `docs/reports/NEW_EDEN_L1_REGIONAL_STREAMING_PILOT_1_0/test-window.bytes` из того же SHA. Production-каталог и детальная поверхность требуют нового кода/данных, в ветках их нет | Cold app read, warm cache, отмена и переупорядочение, stale results, fallback отсутствующего/повреждённого файла, 20 циклов, возврат к 0 детей/4 родителя, равенство стыков и нормалей, профиль памяти и времени upload. Для игрового региона — отдельное подтверждение координатного контракта, покрытия, нормалей и коллизий. Базовый PlanetStart оставлять работоспособным при отсутствии регионального пакета |
| **4. Связать поверхность и орбиту** | Рендер-пакет из `d0defdc7adeaa0dcddb57f52d6b929e6df6480ad` и `90f868a5e8df96fe4b0b8f795703e3c420e496c5`: `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs`, `NewEdenOrbitalCoastlines.cs`, `NewEdenOrbitalShells.cs`, `NewEdenOrbitalDemOptics.cs`, `Assets/Shaders/NewEdenOrbital/`, их `.meta` и изолированная `NewEdenOrbitalVisualSliceV1.unity`. Интеграционный адаптер к `PlanetStart.Orbit.cs`, `PlanetStart.Spaceport.cs` и состоянию сессии ещё предстоит написать | Дневная/ночная сторона, атмосфера/облака, отключение оболочек, viewport, шов, полюса, согласованный свет и ориентация. Тест жилого маршрута поверхность→станция→поверхность без сброса персонажа, задач и камеры. Игровая сцена пользователя сохраняет собственную логику полёта |
| **5. Игровая приёмка, NPC и логистика** | Сервер integration уже содержит reconcile и авторитетную экономику. Для визуальных стабильных ID можно взять `b68c82be8bfd63acb2364f79db12d95f28614a82` (`SettlementNpcIdentity.cs` и `.meta`) и адаптировать хунк привязки жителей `24f7396b58ebb112972a025b9a626b31e0f7e995` в `PlanetStart.Settlement.cs` после сверки с текущим `Server/NewEdenNpcRegistry.cs`. Кодовые ветки финансов/мастерской и старый сервер целиком не переносить. Из mobile только после воспроизведения, например, хунки `2c257674421bececabcefeb905d7ed0e6e31595a` (spawn) и `8f92bd034ca52aad236a82d393a42fd3214d24a9` (touch gate), после проверки их связанных методов `PlanetStart.cs` | До расширения проверить задания и серверное сохранение, HUD с реальным Kestrel, вход/выход/рестарт, двоих клиентов и сохранение авторитетного состояния. Затем приёмка маршрута карьер→перевозчик→склад→буфер по серверным ID, без создания ресурсов клиентом. Планетарная цель 1 000 NPC, распределение требует решения владельца |
| **6. Мобильная приёмка и оптимизация** | Использовать принятые профили, узкие аппаратные изменения по результатам измерений. Транспорт, legacy клиент и сцена рельефа получают отдельные измерения. Ветки целиком не перенести | Win64 регрессия, физический Android ARM64, 15–30 минут реального сценария с frame time/памятью/нагревом и восстановлением после background. Сверить параметры на одном устройстве, затем на минимальном целевом. Прогон BlueStacks — дополнительная совместимость |

Технические шаги 2–4 разрешают проверять визуальные слои в изоляции после baseline. В игровом выпуске остаётся очередь ROADMAP: визуальная основа → вход/персонаж → высадка → жизнь поселения и сохранение → сетевая альфа → учебный маршрут и собственный корабль → расширение экономики и логистики. Планетарный рендер не закрывает ранние ворота прохождения и сеанса. Ветку PR #36 и ветку PR #46 не использовать как способ быстрой консолидации.

## 7. Приложение · трассировка сравнения

Ниже — 68 удалённых heads и два локальных Android-кандидата. В строках с нулевой собственной Unity-дельтой происхождение проверяется по общей истории. Ветка с нулём изменённых Unity-файлов всё ещё может содержать самостоятельные документы или серверные изменения. Точные полные SHA включены в таблицу.


| Ref | Точный HEAD | Общий commit с integration | Вперёд / позади | Собственные / параллельные / совпало | Unity в файле версии |
| --- | --- | --- | ---: | ---: | --- |
| `audit/new-eden-planetary-visual-system-v0` | `57108f1f4f20e6e0112dcf9ac18c14090fa61fbc` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 3 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `audit/new-eden-planetary-visual-system-v1-data-contract` | `38376e5af802bc9daf847b549ce5d5c134748186` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 5 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `audit/new-eden-relief-coast-detail-strategy-1-0` | `17f98f4689b2de663cea497f9c6ba1075434e365` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 10 / 0 | 35 / 0 / 0 | 6000.0.77f1 |
| `codex/alpha-download-links` | `959eb64a7d1ec4faeff9e2eeeb815edc1fe77a5e` | `654f7a0b231f693c8f56a63af25be48e44830844` | 1 / 622 | 0 / 0 / 0 | Нет файла |
| `codex/alpha-readme-status` | `9b6a9cb0edb70b47924732f9315803a01b0d7048` | `77516c33599884dc63b9d9c76c815dc90d0cf892` | 1 / 620 | 0 / 0 / 0 | Нет файла |
| `codex/alpha2-download-links` | `7d5a2f463eacfcfe99cc2c7cb646e13d2883f6e0` | `ff1089b788170bc48bb29cffdfebbc8193bdf2ea` | 1 / 618 | 0 / 0 / 0 | Нет файла |
| `codex/alpha3-download-links` | `9ac64de3d176758d3f7fc30685346be00433d904` | `6e5b390b77bd74878febb86e84fbbb135bb18cc7` | 1 / 617 | 0 / 0 / 0 | Нет файла |
| `codex/alpha4-download-links` | `837b68213d7fed1163350c8930b361c3e660c1f7` | `36d35e4ee02e75689982d97e28baf44591ee9bcd` | 1 / 616 | 0 / 0 / 0 | Нет файла |
| `codex/alpha5-download-links` | `1f0a0d3be30a6aa123d549af6c5caa7ecbb201cb` | `67e546988600d8cd8ba35322f64864ad73ae25c4` | 1 / 615 | 0 / 0 / 0 | Нет файла |
| `codex/alpha6-download-links` | `931119e52034bbcde635f32b1a53fcba5d51b21a` | `75aa6e5f51e7c790b491ee136d07be6fe24ad46b` | 1 / 614 | 0 / 0 / 0 | Нет файла |
| `codex/alpha7-download-links` | `54f0a283714a1e942598d0fc05341e4055f9f109` | `689c72df36fc52c8913ae8b0d751e8c4df769306` | 1 / 613 | 0 / 0 / 0 | Нет файла |
| `codex/android-5019-download-links` | `d001b4b4a7673fc3b35ae4ad98858873b7f4ef74` | `f1c71150e8f3ed145bddc02649da95ddb66f75ab` | 1 / 589 | 0 / 0 / 0 | Нет файла |
| `codex/docs-reorganization` | `ddb789dec3dd11ce205d779589c1a4b411035e5c` | `0108b2ab9ae3e4c0e6353623333f22bdf102795d` | 10 / 545 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/flight-prototype` | `b2144aa745c3106b9b98b6d71991d18fd9de8e8d` | `b2144aa745c3106b9b98b6d71991d18fd9de8e8d` | 0 / 618 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-autonomous-world-tick` | `5e258a35e016995da5871be7b8b6b8160251636a` | `5e258a35e016995da5871be7b8b6b8160251636a` | 0 / 464 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-economy` | `acf216a762fc9bd2bdd750572f532a4c7b03cb5f` | `acf216a762fc9bd2bdd750572f532a4c7b03cb5f` | 0 / 543 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-economy-mvp-finish` | `c3b9474a91e10f5e730910b4f457286655310861` | `c3b9474a91e10f5e730910b4f457286655310861` | 0 / 470 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p0-visual-pass` | `d35cb2905656f09e5dc800d310e8a3e066ce966a` | `d35cb2905656f09e5dc800d310e8a3e066ce966a` | 0 / 522 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-autonomous-workshop` | `2acc9e865cec3b8dda0a2b9063525c1d275bcbb4` | `2acc9e865cec3b8dda0a2b9063525c1d275bcbb4` | 0 / 514 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-lev-unity-sync` | `2267130e069da5e9f033c128fafa37e7de1968a3` | `2267130e069da5e9f033c128fafa37e7de1968a3` | 0 / 491 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-lev-utc-shifts` | `36329bddda6723a50fe1d7037ff1173bff10f48e` | `36329bddda6723a50fe1d7037ff1173bff10f48e` | 0 / 502 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-lev-workshop-role` | `ea5c3ad4fe58a623a2a3c475f3943bfd0ccd928b` | `ea5c3ad4fe58a623a2a3c475f3943bfd0ccd928b` | 0 / 507 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-resident-routines` | `86eaa2e86bea27b9fefb5038cd0246b590c95563` | `86eaa2e86bea27b9fefb5038cd0246b590c95563` | 0 / 518 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-workshop-employee` | `098526c8505d640569b48815cd27fff28471769f` | `098526c8505d640569b48815cd27fff28471769f` | 0 / 510 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-workshop-shifts` | `579cf99b2f909f1f1de1ac0571636d27ae7f8776` | `579cf99b2f909f1f1de1ac0571636d27ae7f8776` | 0 / 511 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-p1-workshop-staffing` | `026c21ca3b3d0f42c7069a99be07af85bf4251b8` | `026c21ca3b3d0f42c7069a99be07af85bf4251b8` | 0 / 510 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/new-eden-planet-atlas` | `eab684ac0b88ca3423ed08a64915273d979715a0` | `acf216a762fc9bd2bdd750572f532a4c7b03cb5f` | 2 / 543 | 8 / 5 / 0 | 6000.0.77f1 |
| `codex/planet-start` | `f3f94d102bbff571578fb994296fe6fdad2cce3d` | `f3f94d102bbff571578fb994296fe6fdad2cce3d` | 0 / 614 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/project-docs-index` | `e29d5112a61601c835964118690733f38ae35a8d` | `f3f70d844da5f4039532817bdf736c84a120643e` | 1 / 621 | 0 / 0 / 0 | Нет файла |
| `codex/readme-stage-updates` | `01aaec532dcae2c492a62a5ed97e85648d8cec14` | `d3887bd47fa39185d048e1ca469332c15abf5880` | 1 / 619 | 0 / 0 / 0 | Нет файла |
| `codex/restart-visual-foundation` | `6d2bbbc92198cf457f641962729248dcd8f3481c` | `6d2bbbc92198cf457f641962729248dcd8f3481c` | 0 / 599 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/world-development-1-0-new-eden-v0-1` | `5c1bc941d898deecc39eb287f300d27b4b53d211` | `5c1bc941d898deecc39eb287f300d27b4b53d211` | 0 / 552 | 0 / 0 / 0 | 6000.0.77f1 |
| `codex/world-visual-simulation-brief` | `cff79a6b6fc4c89ca05f55a3b69d192a0c664e2e` | `acf216a762fc9bd2bdd750572f532a4c7b03cb5f` | 3 / 543 | 0 / 0 / 0 | 6000.0.77f1 |
| `design/helios-triad-stellar-system-1-0` | `3fc56f94d1c67425dfa845bf5817dca6c8a35845` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 5 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `design/new-eden-city-network-masterplan-1-0` | `e390ac0ce5ac98baebffd08fbdaf8b5a787a165d` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 1 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `design/new-eden-targon-regional-data-readiness-1-0` | `78d311bd1afde6910ecc163c9556dd30ad9c3197` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 4 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/auth-alpha-nickname-beta-yandex` | `d688c4840f14221c4d518e8b5f8f2cf8b649a250` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 4 / 406 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/client-server-security-update-1.0` | `d4938b7fc3bc6a774173d26214430dfd98246992` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 3 / 406 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/corporate-system-1.0` | `1bf6fbe7eacc27e20d4fc06db173efee21837307` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 3 / 406 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/initial-documentation` | `3dc2339ebc125ff8c7be8028bf8578fa32be047e` | `3dc2339ebc125ff8c7be8028bf8578fa32be047e` | 0 / 620 | 0 / 0 / 0 | Нет файла |
| `docs/new-eden-government-helios-logistics-1.0` | `f21be9a479c1e170bcf244c17fd4f6f6672d7382` | `f21be9a479c1e170bcf244c17fd4f6f6672d7382` | 0 / 233 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/new-eden-planetary-visual-system-1-0` | `fa8894df959ab7ee2fbc10660666928f9629c03f` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 2 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `docs/world-development-1.0` | `7fc0f8975e63c727a2c7e8cb3cc6cd9c006d78d5` | `5f9635a445d8c4197c582580fd1cce5355b055b8` | 14 / 592 | 0 / 0 / 0 | Нет файла |
| `feature/account-auth-1.0` | `b77f3306e1bf51e5fed7c8080780871f5a28ea79` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 11 / 406 | 0 / 0 / 0 | 6000.0.77f1 |
| `feature/auth-alpha-beta-gating` | `4f7bdcbce91ff04d4cfb9174eaddcf01c78d3700` | `4f7bdcbce91ff04d4cfb9174eaddcf01c78d3700` | 0 / 403 | 0 / 0 / 0 | 6000.0.77f1 |
| `feature/corporate-registry-mvp` | `ae56e1b632ebc298f9bda237fd972e61fcce406a` | `ae56e1b632ebc298f9bda237fd972e61fcce406a` | 0 / 56 | 0 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-global-macro-relief-preview-0-1` | `44bc06cf9fd8b1a405e250d99b7068aaea430dd9` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 8 / 0 | 8 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-mobile-controls-1-0` | `f3361a3347f50a28923033045b87fbbe297f54ae` | `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6` | 93 / 30 | 12 / 1 / 0 | 6000.0.77f1 |
| `feature/new-eden-orbital-visual-refinement-v1-1` | `6d90cba85d94c1fb02ec1dbb37c0c0124ec17b4c` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 9 / 0 | 35 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-orbital-visual-slice-v1` | `cd26a7c67aedf349f6a9091bc895205e18487504` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 7 / 0 | 33 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-physical-logistics` | `5ed2fbd21d10f5bc0b0b64fadb8c31cee5f41924` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 64 / 406 | 3 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-planetary-world-1-0` | `9ee376fe9b1b7929f07f0fb7d83b81739c87b13c` | `175df476cd293bd559e8c2a45e651b4f13624e5a` | 22 / 90 | 2 / 1 / 0 | 6000.0.77f1 |
| `feature/new-eden-planetary-world-1-1` | `da1980a9552b64b211b4b9e6d9145849715d05c5` | `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6` | 21 / 30 | 5 / 0 / 0 | 6000.0.77f1 |
| `feature/new-eden-world-android-integration-1-0` | `f49f750767e22140ffde237c09a9ae9023b2add2` | `61037f8e82b9c3bc47c1fb54506ce6f4b3de6cc6` | 3 / 30 | 0 / 0 / 1 | 6000.0.77f1 |
| `feature/unity-scene-repair-1-1` | `2a55f2b4a6313d80a09be99eccae2783e469c791` | `2a55f2b4a6313d80a09be99eccae2783e469c791` | 0 / 46 | 0 / 0 / 0 | 6000.0.77f1 |
| `feature/unity-scene-repair-1-2` | `7b5553d353d82f6669aca9b1cbd960fe83b27f8a` | `7b5553d353d82f6669aca9b1cbd960fe83b27f8a` | 0 / 31 | 0 / 0 / 0 | 6000.0.77f1 |
| `feature/unity-validation-scene-repair-1-0` | `5ce72878e72c9c0222e7f97faa19e4dd63aecf24` | `5ce72878e72c9c0222e7f97faa19e4dd63aecf24` | 0 / 60 | 0 / 0 / 0 | 6000.0.77f1 |
| `fix/new-eden-planet-test-stabilization-1-0` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 0 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `integration/docs-corporate-auth-review` | `26327ac0bff7e0731def4940f9de0128e90543af` | `26327ac0bff7e0731def4940f9de0128e90543af` | 0 / 88 | 0 / 0 / 0 | 6000.0.77f1 |
| `integration/eternal-galaxy-unified-review` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 0 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `integration/new-eden-consolidation` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | `7d233a7e3bc6e79a225cd1586dea3b1952e182f4` | 0 / 406 | 0 / 0 / 0 | 6000.0.77f1 |
| `integration/physical-logistics-reconcile` | `9a7ca681557940400eead6202e140c184a79f5d2` | `9a7ca681557940400eead6202e140c184a79f5d2` | 0 / 66 | 0 / 0 / 0 | 6000.0.77f1 |
| `main` | `c688fccb56e6476d94784d0bd896ff5b001ebf0f` | `c688fccb56e6476d94784d0bd896ff5b001ebf0f` | 0 / 588 | 0 / 0 / 0 | Нет файла |
| `prototype/new-eden-l1-regional-streaming-pilot-1-0` | `e04278fef7514265fcc323282c1833c640bdc0dc` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 13 / 0 | 48 / 0 / 0 | 6000.0.77f1 |
| `rebuild/new-eden-topology-foundation` | `175df476cd293bd559e8c2a45e651b4f13624e5a` | `175df476cd293bd559e8c2a45e651b4f13624e5a` | 0 / 90 | 0 / 0 / 0 | 6000.0.77f1 |
| `research/new-eden-targon-external-geodata-sources-1-0` | `2d224d348a09c1e4e20bb8314583fc41c6bbb88f` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 5 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `research/targon-earth-analog-coverage-feasibility-audit-1-0` | `445c202921562fc6f8a111adba43f2397d4fe0d0` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 5 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `verification/new-eden-economy-client-acceptance-1-0` | `dfbdf24a5efe874da7bb746809bb8d7444ce2f4f` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 1 / 0 | 0 / 0 / 0 | 6000.0.77f1 |
| `fix/android-il2cpp-physics-preservation (local)` | `5ecccfae0186475f63f260a6040981d10db98760` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 2 / 0 | 2 / 0 / 0 | 6000.0.77f1 |
| `fix/new-eden-planet-test-stabilization-1-0 (local)` | `3ed5e3b69628068dc1d55c275c285489c58f4905` | `11f31edb706f27e01f460fdd9008d75b41007b4d` | 1 / 0 | 3 / 0 / 0 | 6000.0.77f1 |

### Конкретные пути веток с собственной Unity-дельтой

Буквы A/M/D означают добавление, изменение и удаление в сравнении с общим предком. Дельты потомков включают изменения их предков. Файлы ниже перечислены по состоянию вершины, включая `.meta`. Параллельные изменения и совпадения указаны отдельно.


<details>
<summary>audit/new-eden-relief-coast-detail-strategy-1-0</summary>

- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs`
- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs.meta`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity.meta`
- A `Assets/Scripts/World/Orbital.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- A `Assets/Shaders.meta`
- A `Assets/Shaders/NewEdenOrbital.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc.meta`

</details>

<details>
<summary>codex/new-eden-planet-atlas</summary>

- M `Assets/Resources/Colony/ColonySurface.shader`
- M `Assets/Resources/Colony/NewEdenRiver.shader` · параллельное изменение
- A `Assets/Resources/Colony/ValleyAtmosphere.cginc`
- A `Assets/Resources/Colony/ValleyAtmosphere.cginc.meta`
- M `Assets/Scripts/PlanetStart.Eden.cs` · параллельное изменение
- M `Assets/Scripts/PlanetStart.Landscape.cs` · параллельное изменение
- M `Assets/Scripts/PlanetStart.Navigation.cs`
- M `Assets/Scripts/PlanetStart.Orbit.cs`
- A `Assets/Scripts/PlanetStart.PlanetAtlas.cs`
- A `Assets/Scripts/PlanetStart.PlanetAtlas.cs.meta`
- M `Assets/Scripts/PlanetStart.VisualDevelopment.cs` · параллельное изменение
- M `Assets/Scripts/PlanetStart.Weather.cs`
- M `Assets/Scripts/PlanetStart.cs` · параллельное изменение

</details>

<details>
<summary>feature/new-eden-global-macro-relief-preview-0-1</summary>

- A `Assets/Scenes/NewEdenPlanetMacroReliefPreview.unity`
- A `Assets/Scenes/NewEdenPlanetMacroReliefPreview.unity.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`

</details>

<details>
<summary>feature/new-eden-mobile-controls-1-0</summary>

- M `Assets/Editor/World/NewEdenAndroidBuild.cs` · параллельное изменение
- M `Assets/Resources/Colony/ColonyRain.shader`
- M `Assets/Resources/Colony/ColonySky.shader`
- M `Assets/Resources/Colony/ColonySurface.shader`
- M `Assets/Resources/Colony/NewEdenRiver.shader`
- A `Assets/Scripts/NewEdenWildlife.cs`
- A `Assets/Scripts/NewEdenWildlife.cs.meta`
- M `Assets/Scripts/PlanetStart.Celestial.cs`
- M `Assets/Scripts/PlanetStart.Landscape.cs`
- M `Assets/Scripts/PlanetStart.Settlement.cs`
- M `Assets/Scripts/PlanetStart.VisualDevelopment.cs`
- M `Assets/Scripts/PlanetStart.Weather.cs`
- M `Assets/Scripts/PlanetStart.cs`

</details>

<details>
<summary>feature/new-eden-orbital-visual-refinement-v1-1</summary>

- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs`
- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs.meta`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity.meta`
- A `Assets/Scripts/World/Orbital.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- A `Assets/Shaders.meta`
- A `Assets/Shaders/NewEdenOrbital.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc.meta`

</details>

<details>
<summary>feature/new-eden-orbital-visual-slice-v1</summary>

- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs`
- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs.meta`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity.meta`
- A `Assets/Scripts/World/Orbital.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- A `Assets/Shaders.meta`
- A `Assets/Shaders/NewEdenOrbital.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc.meta`

</details>

<details>
<summary>feature/new-eden-physical-logistics</summary>

- M `Assets/Scripts/PlanetStart.Settlement.cs`
- A `Assets/Scripts/SettlementNpcIdentity.cs`
- A `Assets/Scripts/SettlementNpcIdentity.cs.meta`

</details>

<details>
<summary>feature/new-eden-planetary-world-1-0</summary>

- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- M `Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs` · параллельное изменение

</details>

<details>
<summary>feature/new-eden-planetary-world-1-1</summary>

- M `Assets/Data/World/new_eden_city_registry_0_1.json`
- M `Assets/Scripts/World/Cities/CityDefinition.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- M `Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs`

</details>

<details>
<summary>feature/new-eden-world-android-integration-1-0</summary>

- M `Assets/Editor/World/NewEdenAndroidBuild.cs` · уже совпадает с integration

</details>

<details>
<summary>prototype/new-eden-l1-regional-streaming-pilot-1-0</summary>

- A `Assets/Editor/World/NewEdenL1PilotTools.cs`
- A `Assets/Editor/World/NewEdenL1PilotTools.cs.meta`
- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs`
- A `Assets/Editor/World/NewEdenOrbitalPreviewImport.cs.meta`
- A `Assets/Scenes/NewEdenL1StreamingPilot.unity`
- A `Assets/Scenes/NewEdenL1StreamingPilot.unity.meta`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity`
- A `Assets/Scenes/NewEdenOrbitalVisualSliceV1.unity.meta`
- A `Assets/Scripts/World/Orbital.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalCoastlines.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalDemOptics.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalShells.cs.meta`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs`
- A `Assets/Scripts/World/Orbital/NewEdenOrbitalVisualSlice.cs.meta`
- A `Assets/Scripts/World/Streaming.meta`
- A `Assets/Scripts/World/Streaming/NewEdenL1PatchSource.cs`
- A `Assets/Scripts/World/Streaming/NewEdenL1PatchSource.cs.meta`
- A `Assets/Scripts/World/Streaming/NewEdenL1Pilot.cs`
- A `Assets/Scripts/World/Streaming/NewEdenL1Pilot.cs.meta`
- A `Assets/Scripts/World/Streaming/NewEdenL1Streaming.cs`
- A `Assets/Scripts/World/Streaming/NewEdenL1Streaming.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroFrameRateDisplay.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs`
- A `Assets/Scripts/World/Topology/NewEdenMacroOrbitControls.cs.meta`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs`
- A `Assets/Scripts/World/Topology/NewEdenPlanetMacroTerrainPreview.cs.meta`
- A `Assets/Shaders.meta`
- A `Assets/Shaders/NewEdenL1Streaming.shader`
- A `Assets/Shaders/NewEdenL1Streaming.shader.meta`
- A `Assets/Shaders/NewEdenOrbital.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalAtmosphere.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalClouds.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalLand.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalOcean.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalShell.cginc.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSpace.shader.meta`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc`
- A `Assets/Shaders/NewEdenOrbital/OrbitalSurface.cginc.meta`

</details>

<details>
<summary>fix/android-il2cpp-physics-preservation (local)</summary>

- A `Assets/link.xml`
- A `Assets/link.xml.meta`

</details>

<details>
<summary>fix/new-eden-planet-test-stabilization-1-0 (local)</summary>

- A `Assets/Editor/World/NewEdenPlanetTestAndroidBuild.cs`
- A `Assets/Editor/World/NewEdenPlanetTestAndroidBuild.cs.meta`
- M `Assets/Scripts/World/Topology/NewEdenPlanetTransportTest.cs`

</details>

## 8. Итог и следующий шаг

**Широкую консолидацию Unity-кода сейчас начинать рано.** Сначала нужны (1) закреплённый Editor и чистый проход пяти сцен, (2) воспроизводимый игровой старт и раздельные профили сборки, (3) приёмка ARM64/IL2CPP коллайдеров и ввода, (4) выбор одного макрокласса и проверка его импорта. Для реального регионального L1 затем требуются согласованный кадр G, детальная поверхность и подтверждённая привязка. Эти зависимости не связаны с утверждением нового берега, координат городов или распределения NPC.

**Следующий небольшой этап** — на отдельной копии от базового SHA выполнить Unity Validation и два Windows smoke run с закреплённым Editor: текущий preview и игровой маршрут `ArrivalTitle → PlanetStart → ArrivalTitle`. Получить build/Editor/Player logs, список сцен и результат запуска. После успешного baseline принять узкий исправляющий срез Android/transport, затем перейти к одному глобальному макроклассу.

Код, сцены, Assets, ROADMAP, решения и проектные данные не изменялись. Проверены Markdown, относительные ссылки, итоги графа и `git diff --check`. Ветка содержит только этот отчёт. PR, merge и ручные запуски GitHub Actions не выполнялись.
