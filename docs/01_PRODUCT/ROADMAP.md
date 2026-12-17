# План разработки Eternal Galaxy

## Приёмка Alpha RC

**Статус на 17 декабря 2026 года — приёмка открыта.** Доступные сборки и границы проведённых проверок перечислены в [состоянии проекта](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md). Исходная сверка аудитов и решения по приёмке собраны в [задаче №66](https://github.com/i-strannik-i/eternal-galaxy/issues/66).

| Порядок | Действие | Критерий завершения |
| --- | --- | --- |
| 1 | Зафиксировать общий кандидат и пару APK/сервер с коммитом и SHA-256 | Команда может собрать и установить ту же пару и повторить приёмку |
| 2 | Пройти на физическом Android сценарии из проверенных Unity-кандидатов | Покупка чертежа, производство «Керна», стыковка, флот и поручения Эскина, посадка и грузовой рейс проходят в выбранном комплекте. Камера и интерфейс читаемы на телефоне. [Проверки Unity Player](https://github.com/i-strannik-i/eternal-galaxy/pull/68) · [Флот](https://github.com/i-strannik-i/eternal-galaxy/pull/69) · [Агенты](https://github.com/i-strannik-i/eternal-galaxy/pull/70) · [Поселения](https://github.com/i-strannik-i/eternal-galaxy/pull/71) |
| 3 | Проверить домашний HTTPS-стенд на физическом Android | Через мобильную сеть открываются вход и игровой мир, повторный вход восстанавливает персонажа. Результат зафиксирован вместе с версией сборки. [Сценарий проверки](../ALPHA_TEST.md#проверка-через-https-туннель) |
| 4 | Завершить общую приёмку сетевой альфы | Проверены совместная игра, восстановление после разрыва связи и перезапуска, резервное копирование, восстановление мира и работа под нагрузкой |

## История Flight Alpha

Ниже приведены этапы и оценки для ранних кандидатов.

[Городские и орбитальные рейсы «Керна» 0.2.8](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_KERN_ROUTES_0_2_8.md).

[Интерьер ангара «Меридиана» 0.2.5 и фотоотчёт](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/MERIDIAN_HANGAR_0_2_5.md).

[Детализация станции «Меридиан» 0.2.4 и фотоотчёт](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/MERIDIAN_VISUAL_0_2_4.md).

[Обзор городов и поселений 0.2.3 и фотоотчёт](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_SETTLEMENTS_0_2_3.md).

[Визуальное обновление 0.2.2 и фотоотчёт](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/HELIOS_NEW_EDEN_VISUAL_REFRESH_0_2_2.md).

### Приёмка Flight Alpha 0.2

- **VERIFIED** — живой обзор Гелиоса и орбитальный DEM в Unity Play Mode.
- **PARTIAL** — рендер планеты, визуальная модель «Меридиана» и клиентский интерфейс серверного реестра.
- **BLOCKED** — региональные маршруты, непрерывный серверный полёт «Кадета», физический подход к виртуальному слоту и товарный оборот станции через Ledger.

[Протокол 0.2](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_HELIOS_VISUAL_ACCEPTANCE_0_2.md).

### Порядок приёмки Flight Alpha 0.1

Новая Эдем остаётся главной планетой альфы. Её игровой контур зависит от орбитальной инфраструктуры, экономики и логистики.

| Этап | Состав | Статус на старте |
| --- | --- | --- |
| 1. Гелиос и орбитальная инфраструктура | Каноническая v4.1, серверная эфемерида и мировое время, орбиты, масса Meridian 0, виртуальные причалы, стыковка и отстыковка. | RUNTIME VERIFIED на локальном тестовом хосте |
| 2. «Меридиан» | Реестр, зоны, NPC, склады и терминал проверены на сервере. Соединение стыковки с Unity и игровая конфигурация требуют приёмки. | TESTS VERIFIED |
| 3. Экономика и логистика | Добыча, переработка, компоненты, один «Керн» и типизированный груз туда и обратно подтверждены на синтетической конфигурации. Утверждённая конфигурация игрового мира остаётся отдельной задачей. | TESTS VERIFIED |
| 4. Новая Эдем | Стартовый район, поселение и космопорт доступны в исходных сценах. Полная планета и переход от контролируемого полёта над поверхностью к орбите требуют реализации и проверки. | IN PROGRESS |
| 5. Unity и Android Alpha Flight Test | Editor, Windows Player и локальный учебный маршрут проверены. APK 0.1.2 запускается в BlueStacks App Player 4 и загружает Новую Эдем. Единый физический маршрут и Unity → серверная стыковка остаются открыты. | IN PROGRESS |

Статусы приёмки: `NOT STARTED`, `IN PROGRESS`, `SOURCE IMPLEMENTED`, `TESTS VERIFIED`, `BUILD VERIFIED`, `RUNTIME VERIFIED`, `BLOCKED`, `COMPLETED`. Подготовка независимых ассетов допустима до закрытия предшествующего серверного этапа. Текущий результат и следующий шаг ведутся в [PROJECT_DEVELOPMENT_STATE](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md). [Исходный аудит](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_MERIDIAN_PROJECT_AUDIT_0_1.md).

## Исторический срез · сетевая альфа 5,019

Готов игровой прототип стартового района и учебного выхода на орбиту. [Android Альфа 5,019](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v5.019) использует [сервер Windows Альфа 5,011](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v5.011) для входа, профилей, экономики и чата.

| Что есть | Что подтверждено и что осталось |
|---|---|
| Вход по нику, выбор мужского или женского облика, сохранение персонажа | Вход и создание персонажа проверены на сервере из релиза. В Альфе 5,017 у поля имени один системный редактор и кнопка очистки. Локальный тест доступен и после автоматического входа. Повторный вход и восстановление профиля нужно прогнать на телефоне сотрудника |
| Стартовый район, движение, обзор, компас и глазок Эскина | В Unity проверены диагональное движение джойстиком, область свайпа камеры и видимость вывесок с лицевой стороны. Маршрут и прежний интерфейс проверены в BlueStacks. Нужна проверка нового HUD, жестов и частоты кадров на телефоне |
| Окружение стартовой долины | Восточная река с уклоном и берегами, камыш, три объёмных хребта. В Unity Play Mode проверены 105 сечений русла и ракурсы высадки и берега. Следом идут материалы земли и зданий, детализация прибрежной зоны и замеры производительности на Android |
| NPC, диалоги с портретами, «Первый сигнал» и «Полевые образцы» | Задания доступны в игре. Прогресс заданий сейчас хранится в сеансе. Для закрытия этапа 3 нужно серверное сохранение и восстановление |
| Разрешение на добычу, квота, карьер, мастерская и рынок | Базовый серверный экономический цикл реализован: разрешение, добыча, переработка, общий фонд колонии, рынок с проверкой средств и NPC-мастерская. Остались сквозной API-тест и проверка повторного входа на живом сервере. Движение игроков и присутствие друг друга в сцене ещё не синхронизируются |
| Мастерская Льва и фоновый тик | В интеграционной ветке проверены UTC-смены, выпуск из складских запасов, казна, HTTP API, фоновые тики и повторная загрузка тестового JSON. Детали — в [документе мастерской](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/04_TECHNICAL/LEV_UTC_SHIFT_MVP.md). |
| Автопоиск сервера и проверка версии Android | В Unity проверена смена цвета кольца Эскина при ответе и потере связи. Сервер сообщает номер версии. Клиент спрашивает «Скачать?» и по согласию открывает GitHub |
| Подключение по четырём цифрам | В BlueStacks App Player 4 проверены автоматический поиск, выдача кода, ввод цифр в игре, вход по нику, создание персонажа и высадка с зелёным индикатором сервера. Для телефона нужно отдельно подтвердить HTTPS-подключение в Wi-Fi |
| Замена TLS-сертификата | Сервер запущен с новым сертификатом. Подписанный поиск проверен на LAN- и эмуляторном адресах, подменённый отпечаток отклоняется. В BlueStacks клиент без кода открыл список прежних персонажей и вошёл в мир |
| Чат колонии | Два тестовых клиента обменялись сообщениями через сервер. Сервер проверяет принадлежность персонажа, ограничивает частоту сообщений и отклоняет попытки писать в «Систему» |
| Академия ВКС, космопорт и орбита | Полёт по командам «Подойти», «Орбита», «Держать», «Стоп» и «Стыковка». Слева навигатор целей, справа действия. Радиус, скорость и дистанция выхода из варпа задаются жестом. Варп доступен в свободном полёте внутри Гелиоса. Пиктограммы щитов, брони и энергии открывают подсказки для учебного корабля. Камера свободно вращается вокруг корабля. «Меридиан» использует общий рынок. Зачёт хранится на устройстве, общая серверная симуляция полёта впереди |
| День, ночь и погода | В Unity проверены положение солнца, освещение, туман и включение дождя. В BlueStacks видны переход от ночи к рассвету и дождь. На телефоне ещё предстоит проверить читаемость HUD и частоту кадров |
| Ночное небо и орбита | В Unity сняты кадры ясной ночи, Грани с поверхности, орбиты и подхода к «Меридиану». Проверены ослабление звёзд в дождь и восстановление наземного неба при возвращении. Частоту кадров предстоит проверить на физическом Android |
| Измерение FPS | Счётчик вверху экрана показывает среднюю частоту кадров за полсекунды на поверхности и на орбите |
| Размещение HUD | Компас, карта, Эскин и компактный чат перемещаются и запоминают расположение. Задание слева внизу, время и погода слева вверху |
| Зум камеры | На поверхности два пальца меняют дистанцию камеры. В Unity проверены направление зума и пределы дистанции |
| Hot Update | Описан в проектном документе. Загрузка новой версии контента и откат при работающем мире ещё не реализованы |

## Работы прежней сетевой альфы

1. **Сквозная проверка экономики.** Пройти разрешение → добычу → продажу руды → переработку → торговлю сплавом → повторный вход; подтвердить сохранение баланса, общего фонда, складов и выпуска мастерской. Затем проверить тот же сценарий с двумя клиентами.
2. **Тест на Android.** Сотрудник запускает Windows-сервер и проходит маршрут по [инструкции тестирования](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/05_TESTING/ALPHA_TEST.md). Критерий готовности — с реального телефона можно войти, создать персонажа, высадиться, открыть Эскина, выполнить оба задания и провести первую сделку. Фиксируем модель телефона, проблемы с управлением и читаемостью, частоту кадров и восстановление профиля после повторного входа.
3. **Завершить наземный цикл.** Сохранять на сервере этапы обоих заданий и уже начисленные награды. После повторного входа игрок видит верную цель и продолжает с сохранённого шага. Повторное нажатие или переподключение не начисляет награду дважды.
4. **Проверить обновления без остановки мира.** Начать с параметров экономики Новой Эдем. Активная сессия сохраняется, новая операция получает актуальную версию правил, ошибочная конфигурация отклоняется, а предыдущую версию можно вернуть. Миграции кода, хранилища и протокола проектируются отдельно.
5. **Закрыть сетевую альфу.** Два клиента видят друг друга в одном районе. Сервер проверяет положение для действий, учитывает сделки в общем рынке и восстанавливает состояние после обрыва связи.

Учебный полёт уже доступен. Покупка собственного корабля относится к карьерному этапу.

## Этапы

| Этап | Результат | Критерий готовности |
|---|---|---|
| 0. Визуальная основа | Главный экран, концепт Новой Эдем, палитра и единые элементы интерфейса | Android-сборка запускается в альбомной ориентации. Текст читается, а кнопки доступны в безопасной области экрана |
| 1. Вход и персонаж | Регистрация по нику, ключ устройства, серверная сессия, создание и выбор персонажа | Повторный вход открывает тех же персонажей. Сервер проверяет уникальность имени и закрепляет «странник» за аккаунтом владельца |
| 2. Высадка | Один детально оформленный район Новой Эдем, персонаж, камера, движение и ориентиры | Игрок узнаёт площадку прибытия, мастерскую и медпункт по силуэту и освещению. Проверка на Android завершена |
| 3. Жизнь поселения | NPC, диалоги, квесты «Первый сигнал» и «Полевые образцы», сохранение | Новый игрок самостоятельно проходит оба задания. После повторного входа выполненные этапы сохраняются |
| 4. Сетевая альфа | Авторитетный сервер C#, общий район, синхронизация двух клиентов | Игроки видят друг друга. После обрыва связи сервер восстанавливает персонажей. Прогресс не начисляется повторно |
| 5. Учебный и собственный корабль | Бесплатный «Кадет» для курса и свободного полёта. Далее стартовый заработок и покупка подержанного корабля | Учебный маршрут ведёт от космопорта до станции и карты системы. Собственный корабль доступен после повторного входа |
| 6. Общая галактика | Расширение зон, промышленность, строительство, логистика и обновление контента на масштабе общего мира | Нагрузочные тесты, согласованный порядок сохранения мира и проверка обновлений при нескольких активных зонах |

На время альфы Яндекс ID отключён. Сервер поддерживает возвращение по сохранённому ключу устройства. Подключение Яндекс ID можно восстановить отдельной настройкой.

## Приёмка интеграционного кандидата

На снимке `72b21da` подтверждены серверные тесты, компиляция Unity 6000.0.77f1, импорт DEM, Play Mode обеих preview и запуск Windows Player. Android APK собран на `9bbd1ee` из тех же сборочных входов.

1. Проверить запуск APK на физическом ARM64-устройстве, касания, вращение, зум и оба режима транспорта.
2. Рассмотреть [Draft PR #42](https://github.com/i-strannik-i/eternal-galaxy/pull/42) с восстановлением `FlightPrototype` и завершить проверку управления полётом.
3. Определить зависимости для восстановления `PlanetStart` и `ArrivalTitle` и проверить запуск исторического маршрута после восстановления.
4. Рассмотреть Corporate Registry 0.1 в PR #41 и отдельно проверить живой Beta OAuth перед его включением.
5. Согласовать кандидатную физическую географию перед размещением городов и детализацией рельефа.

[Текущие результаты и ограничения](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/PROJECT_MANAGEMENT/INTEGRATION_AUDIT_1_0.md).

## Визуальный стандарт Новой Эдем

- **Стиль.** Правдоподобная гражданская колония на краю освоенного пространства. У зданий есть понятное назначение, видимые панели, стыки, освещение входов и читаемые силуэты.
- **Палитра.** Камень и тени — #0C1722 и #304454, металл — #708899, керамика — #C6D3CF, растительность — #667A64, рабочие фонари — #DEA865, активные элементы интерфейса — #79DFCE.
- **Свет.** Движущееся солнце, тёплые рассвет и закат, прохладная ночь. Дальние горы уходят в дымку. Маршрут и дверные проёмы читаются по свету и материалам.

На каждом визуальном этапе проверяем главный экран, обычный ракурс игры и самый загруженный экран интерфейса. Для первого Android-района целимся в стабильные 30 кадров/с на выбранном тестовом телефоне. BlueStacks используем для быстрой проверки APK и сценариев.

## Совместная работа

Утверждённые решения сверяем с [журналом решений](../../DECISIONS.md). На этап — отдельный коммит, для крупной системы — отдельный PR. В описании указываем, что реализовано и где проверено. Художественные ассеты добавляем с указанием источника. Статус IMPLEMENTED означает наличие реализации. Для VERIFIED указываем среду, проверку и результат.

Перед началом этапа сверяем объём работ с актуальной [проектной документацией](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/01_PRODUCT/PROJECT_OVERVIEW.md). После проверки этапа обновляем [README](../../README.md) и текущий статус в этой дорожной карте. Фиксируем завершённые работы, результаты проверки и следующий этап.


## Исторический снимок критического пути Helios / Meridian

Последнее утверждённое направление (EG-022) меняет прежнюю очерёдность «сначала полностью закрыть планету, потом система». Новая Эдем не объявляется завершённой до появления рабочего системного и станционного слоя. В ветке implementation/helios-meridian-working-system-0-1 параметры Helios/Triad сведены в v4.1 и численно проверены на 3 000 лет; текущий gate — сборка, тесты и интеграция серверной эфемериды.

Порядок работ:

1. **Helios/Triad v4.1 — данные и эфемерида.** Канонический JSON и серверная эфемерида добавлены в Git; Selena-II закреплена на 470 493,190 км / 34,44 суток; Aegis Hill radius — 14,56374 AU; барицентрические пары рассчитываются через общий относительный вектор. N-body stability check на 3 000 лет выполнен. Эфемерида уже подключена к UTC-мировому времени через NewEdenWorldTicker и авторизованный GET /system/helios. Осталось прогнать Release build/Server.Tests и проверить endpoint на свежем сервере/EGO. Старый Unity controller не считать готовой реализацией.
2. **Довести серверную станцию Meridian до рабочего состояния.** Орбита уже закреплена: геосинхронная, радиус 47 475,9766 км, масса станции 0. Серверный код поддерживает четыре функциональные зоны и динамические виртуальные причалы до 1 000 кораблей, без физической проверки габаритов и квот классов. Осталось прогнать сборку/тесты и fresh-server acceptance. Складская вместимость, typed item-volume metadata и route edges/travel durations остаются отдельными незаполненными конфигурациями; запасы из воздуха не создавать.
3. **Проверить станционный сценарий на свежем сервере.** Release build → все Server.Tests → startup → все 18 классов → динамический виртуальный слот → DOCKED → NPC обслуживание → отмена/отстыковка → освобождение слота → сохранение/restart → общий предел 1 000. После этого настроить warehouse и route edges, не меняя существующие route legs и LOAD/UNLOAD semantics. Логическая навигация пока не считается физическим движением.
4. **Только после системно-станционного слоя продолжить Issue #51.** Согласовать геологию Новой Эдем, конечные залежи 14 руд для «Керна», типизированную добычу, переработку, сплавы и 16 компонентных рецептов. Кандидатные городские якоря не считать координатами месторождений.
5. **Произвести первый «Керн» на Новой Эдем.** Настроить реальную площадку, накопить входы без синтетической выдачи, произвести компоненты и запустить существующий BP_INDUSTRIAL_KERN v1.
6. **После появления «Керна» открыть реальный грузовой контур New Eden ↔ Meridian.** Сначала обеспечить корректные единицы и объёмную конверсию PU/GU/EA ↔ м³, затем типизированные партии в существующем Ledger и маршруте. Нельзя планировать доставку на New Eden с Meridian до появления первого корабля.
7. **Unity — последний этап.** После серверной приёмки Helios/Triad, Meridian, планетарного производства, первого «Керна» и cargo route выполнить визуальную интеграцию станции, кораблей, физического перемещения и EGO UI, затем Android/Windows validation. Причалы остаются виртуальными.
8. **После доказанного цикла расширять планету и систему Гелиос.** Остальные планеты/станции не считаются готовыми игровыми локациями только по наличию орбитальных документов или моделей.

### Meridian — утверждённые ограничения и текущая проверка

- Неподвижная тороидальная станция; все корабли находятся внутри.
- Четыре функциональные зоны: малые/средние, крупные, тяжёлые (КБТ/авианосцы/дредноуты), грузово-промышленная.
- Причалы — виртуальные логические слоты; никаких внешних доков, физических габаритных проверок и swept-volume.
- До 1 000 кораблей одновременно — логический верхний предел, не доказанная физическая вместимость.
- Игрок взаимодействует через EGO и не выходит из корабля; станцией управляют NPC.
- Серверный код и тесты существуют. На SHA fcbbf89 локально заявлены Release build 0 warnings/0 errors, 130/130 целевых тестов и 187/187 Server.Tests. Это не live-host и не Unity acceptance.
- Пустая секция Meridian не preallocates berth slots и не создаёт складскую вместимость. При стыковке сервер динамически выделяет виртуальный слот для активного docking order; общий предел 1 000. Склад остаётся незаданным до typed cargo volume contract.
- Meridian geosynchronous orbit: 47 475,9766 км от центра Элизиума, высота 40 786,4266 км, период 26,6667 ч; масса станции 0 и в гравитации не участвует.
- Отдельный Unity blockout не является законченной станцией; Unity/Android validation не выполнена.

Критерий перехода к завершению Новой Эдем — работающая система Гелиос, конфигурируемый «Меридиан» и затем доказанный планетарный цикл: месторождение → производство → «Керн» → рейс → станционная логистика.

Полный перечень противоречий, численных проверок и ограничений: [полный аудит и согласование проекта](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md).

## Утверждённое направление — города, государство и логистика Гелиоса 1.0

Утверждена концепция социалистической республики Новой Эдем с общественной собственностью на стратегические ресурсы и инфраструктуру, государственным планированием, муниципальным и кооперативным секторами и регулируемой частной деятельностью. Столица проектируется как отдельный город, не автоматически совпадающий со стартовой колонией.

Целевая логистическая архитектура охватывает города и регионы планеты, космопорты, орбитальные склады и станции, верфи и межпланетные маршруты всей системы Гелиос. Грузы физически перемещаются и требуют транспорта, времени, складской ёмкости, персонала и ресурсов.

**Важно:** это утверждённое концептуальное направление, а не уже реализованные игровые функции. Текущая очерёдность закреплена решением EG-022: сначала проверка существующей системы Helios/Triad и рабочий «Меридиан», затем завершение планетарного производственного цикла Новой Эдем и первый «Керн», после чего — типизированная межпланетная логистика и дальнейшее расширение. Детали — в [спецификации](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/03_WORLD/NEW_EDEN/GOVERNMENT_CITIES_HELIOS_LOGISTICS_1_0.md) и [полном аудите](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md).


## Проектирование мира — города Новой Эдем

**Текущий результат:** подготовлена проектная схема городской сети 0.1 на основе существующих географических документов. Предложены восемь крупных городов-кандидатов (по два на материк), отдельная столица, специализации, региональные аэропорты, грузовые центры и межрегиональные транспортные коридоры.

**Следующие шаги:** согласовать масштаб и форму материков; уточнить речные бассейны и ресурсные районы; выбрать макрорегионы городов; утвердить/изменить названия; нанести автомобильные, железнодорожные, водные, воздушные и космические связи. Не считать кандидатные названия и маршруты утверждёнными до отдельного решения пользователя.

[Проект городов и региональной сети](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/03_WORLD/NEW_EDEN/CITIES_AND_REGIONAL_NETWORK_0_1.md).


## Meridian — consolidated baseline

The approved station scope, virtual-berth rule, server-source status, visual-prototype limitations and final Unity gate are consolidated in [MERIDIAN_CONSOLIDATED_BASELINE_0_1.md](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/MERIDIAN_CONSOLIDATED_BASELINE_0_1.md). This baseline supersedes conflicting historical descriptions of physical berth geometry or early Unity sequencing. Release build and local tests were reported at SHA fcbbf89: 130/130 targeted and 187/187 full Server.Tests; live-host and Unity validation remain pending.


### Meridian — EGO station overview API 0.1
Added an authenticated, read-only `GET /characters/{id}/meridian/overview` endpoint. It returns the requested character's registered ships, each ship's active docking order and inspection work orders, plus that character's cargo shipments/work orders. The AccountStore builds the response under one lock/read so the combined view is internally consistent. This is a server contract only; no Unity/EGO client wiring is claimed. The Issue #50 Release build and test results include the Meridian/Ledger/production target set (130/130) and full Server.Tests (187/187) at SHA fcbbf89; no live-host or Unity acceptance is claimed.


### Meridian NPC fleet bootstrap 0.1 · SOURCE IMPLEMENTED / RUNTIME PENDING

- Added startup configuration at `Meridian:NpcFleet:Vessels` for explicitly identified NPC-owned vessels.
- Fleet provisioning is persistent and idempotent across restarts. Existing vessel identity is checked before any write; conflicting manifests fail startup. Runtime mission progress is not reset by repeated bootstrap.
- Empty configuration creates no NPC vessels. No fleet count, class quota or initial population is selected by default.
- NPC vessels use the existing trusted ship registry and shared virtual-berth/NPC service lifecycle.
- Added a configurable server-side shipyard purchase workflow and directed logical navigation routes. Purchases debit the existing character Credits balance, decrement configured offer stock, generate the ship ID server-side and register the ship atomically in the authoritative registry. Navigation resolves a configured route, persists the order and advances by configured world-tick counts; location changes remain server-authoritative. No default offers, prices, stock or route travel ticks are populated. Unity physical movement and full orbital mechanics remain deferred.
- Release build and local tests were reported at SHA fcbbf89: 130/130 targeted and 187/187 full Server.Tests. This does not prove live startup with a populated production manifest; Unity remains the final integration stage.


### Meridian shipyard acquisition + server navigation 0.1 · SERVER TESTS VERIFIED

- Added authenticated shipyard offer and purchase APIs. A purchase atomically debits the existing character Credits ledger, consumes configured offer stock, creates a server-generated ship ID, registers the ship and stores an idempotent receipt in the same AccountStore snapshot.
- Shipyard offers are explicit startup configuration. Initial stock seeds a new offer once; restarts do not refill sold stock. Persisted offer class, price and delivery location cannot silently change.
- Added authenticated ship navigation request/status APIs. The server resolves a directed path from configured route edges, stores a route snapshot, marks the ship TRANSIT and advances each leg through configured world-tick counts. Arrival restores SPACE at the authoritative destination.
- Navigation and shipyard operations enforce account/character/ship ownership. A ship cannot be navigated while docked/in a station flow, already in transit, damaged or disabled. Trusted location updates are blocked during navigation.
- No offers, prices, initial stock, route edges or travel tick values are populated by default; no unapproved economic or travel values were invented. An omitted route list preserves the persisted graph; clearing it requires an explicit configuration flag. The current character Credits ledger is reused; no second wallet or exchange rate is introduced.
- These are logical server systems, not Unity ship movement or validated orbital mechanics. NPC fleet navigation is not yet routed through this player navigation order service.
- The Issue #50 Release suite includes acquisition, navigation and registry tests. Unity remains the final stage. [Release report](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).


## Транспортные и добывающие корабли — каталог 0.1

Подготовлен проектный каталог специализаций на основе существующих 18 canonical hull classes: универсальные грузовые корабли, рудовозы, газовозы, тяжёлый промышленный транспорт, разведочно-буровые, добывающие, газодобывающие, геологоразведочные, инженерно-сервисные и командно-снабженческие варианты. Новые canonical корпуса не добавлены: специализация оформляется как variant/loadout существующего класса. Чертежи проектируются как отдельные торгуемые активы; производство должно списывать реальные ресурсы и комплектующие и регистрировать готовый корабль в общем реестре. Количества материалов, цены, грузовые объёмы, топливо и сроки не придуманы — перед рецептами требуется сверка с Mining & Industry resource/component IDs. См. [каталог 0.1](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md) и [отчёт](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/TRANSPORT_AND_MINING_SHIP_CATALOG_0_1.md).

## Аудит ресурсов для корабельных чертежей 0.1 · исторический этап

Проверен существующий серверный контур New Eden economy: персональные/районные запасы `Ore` и `Alloy`, задача `alloy-smelting`, подтверждённое соотношение 2 ORE → 1 ALLOY за производственную партию. Это локальные поля экономики, не полный универсальный каталог canonical Resource/Item IDs. Типизированный перечень руд, газов, металлов, промышленных компонентов и корабельных модулей в проверенном исходнике не обнаружен. Поэтому BOM-рецепты с точными материалами и количествами пока не заполняются, чтобы не выдумывать ресурсы и не дублировать ledger. Подготовительная матрица затрат и границы аудита: [аудит ресурсов](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/SHIP_BLUEPRINT_RESOURCE_AUDIT_0_1.md).

## Mining & Industry 1.0 — восстановление ресурсной основы · исторический этап

Проверены журнал решений и канонический обзор проекта: решение EG-007 APPROVED; восстановлены утверждённые концептуальные категории материалов и общая цепочка «сырьё → переработка → металл → сплав → детали → компоненты → модули → корабль». Создан проектный типизированный каталог с отдельными категориями руд, очищенных металлов, сплавов и газов. Важно: item IDs и часть конкретных подвидов — проектные кандидаты, а не уже реализованные или поимённо утверждённые позиции. Составы сплавов, единицы, количества и рецепты не назначены. Старые New Eden `Ore`/`Alloy` балансы не мигрированы и не переименованы. См. [Mining & Industry Resource Catalog 1.0](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0.md) и [отчёт восстановления](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/MINING_AND_INDUSTRY_RESOURCE_CATALOG_1_0_REPORT.md). Следующий шаг выполнен на уровне проектного baseline: создан BOM 0.2 для 12 вариантов, пять марок сплавов, 16 компонентных рецептов и семь газовых ID. Внутренний аудит BOM пройден после исправлений, но серверная реализация заблокирована до проектирования миграции старых Ore/Alloy, единого ledger и рецептов добычи/переработки. См. [BOM 0.2](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_0_2.md) и [аудит BOM 0.2](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/MINING_INDUSTRY_SHIP_BLUEPRINT_BOM_AUDIT_0_2.md).


## Mining & Industry 1.0 — переработка и миграция запасов: спецификация закрыта

На ветке `design/mining-industry-processing-migration-1-0` подготовлена единая проектная спецификация переработки 15 типов руды, пяти марок сплавов и семи подготовленных газов. Стандартная переработка задаёт выходы `METAL_*/MAT_*` и отдельные `MAT_MINERAL_TAILINGS`; урановый концентрат выделен в специальный процесс. Уточнены единицы PU/GU/EA и связи с BOM всех 12 транспортных/добывающих вариантов.

Старые `Ore` и `Alloy` не переименовываются в конкретные новые материалы. Зафиксирована миграция 1:1 в `LEGACY_ORE_MIX` и `LEGACY_ALLOY_MIX`, включая персональные запасы, районный рынок, входы мастерской, склады и незавершённые партии. Принцип — единый ledger, идемпотентная миграция, резервная копия, сверка контрольных сумм и запрет двойного учёта. Спецификация: [переработка и миграция 1.0](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md).

Серверное ядро Resource Ledger, compatibility adapter и Meridian outbound/inbound логистика реализованы и прошли локальную Release-проверку. Отдельный gate безопасного backup/restore и runtime migration на контролируемых копиях сохранений пройден (Issue #49): backup, restore, изолированная миграция, rollback и runtime guard VERIFIED; Release build — 0 предупреждений и 0 ошибок; Meridian/Resource Ledger — 111 passed; полный Server.Tests — 168 passed, 0 failed, 0 skipped. Production migration остаётся DISABLED: пользовательские и production-сохранения не мигрировались. На этой базе выполнена [серверная реализация производства и рынка](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).

### Resource Ledger 0.1 — серверное ядро, compatibility adapter и логистика

Общее ядро Ledger хранит балансы с типом ресурса, владельцем, локацией, количеством и резервом; поддерживает идемпотентные CREDIT/RESERVE/RELEASE/CONSUME/TRANSFER и контроль инвариантов. Legacy Ore/Alloy отображаются в `LEGACY_ORE_MIX` и `LEGACY_ALLOY_MIX` без выдуманного разложения на новые материалы. Compatibility adapter подключён к экономике Новой Эдем, а существующий Meridian cargo workflow — к общему Ledger: outbound/inbound, те же утверждённые route legs, NPC LOAD/UNLOAD, повторы запросов, ожидание вместимости и восстановление состояния после перезапуска.

**Подтверждённая серверная проверка:** на ветке `test/resource-ledger-meridian-logistics-validation-0-1` Release build прошёл без предупреждений и ошибок; Meridian/Resource Ledger — 84 passed; полный Server.Tests на этой базе — 137 passed, 3 failed. Три ошибки были в экономике/HTTP Новой Эдем, не в Meridian. Затем на ветке `fix/new-eden-economy-server-regressions-0-1` исправлен общий дефект возврата устаревшей ревизии. Итог: Release restore/build успешны, Meridian/Resource Ledger — 84 passed, полный Server.Tests — 141 passed, 0 failed, 0 skipped. Подробности: [проверка Meridian](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md) и [исправление серверных регрессий](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md).

**Результат Issue #49 — migration safety gate VERIFIED:** backup с SHA-256 и метаданными, восстановление точных исходных байтов в отдельный файл, изолированная миграция, защита от повторного начисления, проверка rollback и обычного Production startup без автозапуска миграции подтверждены на синтетических фикстурах. Release build — 0 предупреждений/ошибок; migration gate tests — 27/27; Meridian/Resource Ledger — 111/111; полный Server.Tests — 168/168. Отчёт: [Resource Ledger backup/restore/migration gate](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/RESOURCE_LEDGER_BACKUP_RESTORE_MIGRATION_GATE_0_1_REPORT.md).

**Ограничение остаётся:** production migration DISABLED. Не проверены остановка конкурентной записи в живом сервере, независимое хранение backup и переключение рабочего хранилища; реальные пользовательские/production-сохранения не открывались и не мигрировались. Это не блокирует разработку серверного производства на Ledger, но не разрешает включать migration hook или применять миграцию к реальным сохранениям.


## Ship Blueprints 0.2 — расходуемые экземпляры

Утверждено: один экземпляр чертежа позволяет запустить строительство одного корабля и расходуется при атомарном переходе заказа в `IN_PROGRESS`. До старта он резервируется; отмена до старта возвращает тот же экземпляр. Новые стандартные экземпляры доступны через настраиваемые предложения NPC-верфей/торговых станций; дополнительные источники — рынок игроков, исследовательские центры, контракты/миссии и редкие экспедиционные находки. Исследования выпускают новые расходные экземпляры, а не многоразовые лицензии. Цены, запасы, сроки и награды остаются на отдельную балансировку. См. [спецификацию производства и рынка чертежей](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md) и [отчёт 0.2](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/CONSUMABLE_SHIP_BLUEPRINTS_0_2_REPORT.md).

В Issue #50 добавлены конфигурируемый NPC-каталог, покупка и escrow игроков, доверенные точки выдачи с provenance, резерв и расход экземпляра. [Серверная приёмка](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).


## Первый промышленный корабль — «Керн» 1.0

Проектирование первого промышленного корабля завершено: вариант `INDUSTRIAL_KERN` использует существующий корпус `INDUSTRIAL`, отдельный обычный отсек 100 м³ и промышленную ёмкость 4 000 м³. Подготовлены BOM `BP_INDUSTRIAL_KERN` v1, исходник Blender, экспорт GLB, материалы и обзорные изображения. Ассеты пока не импортированы в Unity.

На синтетических сохранениях проверены сборка «Керна» на Новой Эдем и выдача ровно одного корабля через действующий реестр. Для запуска игровой верфи требуются согласованные конфигурация площадки и снабжение. [Спецификация](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/INDUSTRIAL_KERN_1_0.md) · [Серверная приёмка](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/ISSUE_50_SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_REPORT.md).



## Resource Ledger logistics — Meridian outbound/inbound · SERVER TESTS VERIFIED

Существующий Meridian cargo workflow подключён к общему Resource Ledger без изменения утверждённых маршрутов workshop → regional air logistics → main spaceport → orbital cargo terminal → Meridian и обратного маршрута, а также без изменения семантики NPC LOAD/UNLOAD. Резервирование атомарно перемещает ресурс со склада-источника в баланс shipment; route legs перемещают тот же баланс между существующими узлами; завершённая приёмка переводит ресурс на склад назначения. При нехватке складской вместимости груз остаётся на терминальном балансе Ledger. Migration preflight/apply учитывает склад «Меридиана» и активные shipments без повторного учёта уже доставленных партий.

**Проверено локально на Windows 11 / .NET SDK 10.0.405:** Release build — 0 предупреждений и 0 ошибок; Meridian/Resource Ledger — 84 passed; полный Server.Tests после исправления New Eden economy regressions — 141 passed, 0 failed, 0 skipped. Это подтверждает серверные тесты на синтетических данных, но не является разрешением на миграцию игровых сохранений.

**Migration safety gate пройден (Issue #49):** backup/restore, изолированная миграция, rollback и runtime guard VERIFIED; Meridian/Resource Ledger — 111 passed; полный Server.Tests — 168 passed, 0 failed, 0 skipped. Production migration DISABLED, пользовательские сохранения не мигрировались. В Issue #50 тот же Ledger используется для полного резерва и расхода входов при старте сборки. См. [отчёт Meridian validation](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md), [отчёт New Eden regressions](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md), [отчёт migration gate](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/RESOURCE_LEDGER_BACKUP_RESTORE_MIGRATION_GATE_0_1_REPORT.md) и [PROJECT_DEVELOPMENT_STATE](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md).

## Issue #50 — серверное производство кораблей и рынок чертежей · COMPLETED

**SOURCE IMPLEMENTED / BUILD VERIFIED / TESTS VERIFIED.** Каталог содержит 12 BOM «Меридиана» версии `0.2` и `BP_INDUSTRIAL_KERN` версии `1` для Новой Эдем. Сервер сохраняет экземпляр, escrow, заказы, ответы RequestId и все изменения Ledger, Credits и реестра кораблей в AccountStore.

В Release прошли 187/187 тестов, из них 130 в целевой выборке по производству, Ledger и Meridian. Сквозная сборка проверена на «Керне» и `TRANSPORTER_GENERAL` с перезапусками. **RUNTIME VERIFIED** в Production TestServer на синтетическом состоянии для авторизации, API, фонового перехода в очередь, возобновления сборки «Керна» после пересоздания хоста и startup migration guard.

Issue #51 остаётся открытой, но её исполнение начинается после системно-станционного gate EG-022: аудит существующих орбитальных данных Helios/Triad → рабочая серверная конфигурация Meridian. Затем определить географию 14 необходимых типизированных руд, реализовать добычу, переработку и 16 компонентных рецептов, настроить планетарную верфь и произвести первый «Керн». Только после появления корабля выполнять его рейс на Meridian и typed cargo acceptance. Unity-приёмка станции, кораблей и физического движения остаётся последним этапом после серверной приёмки всех контуров. Повторное проектирование корабля и повтор Issue #50 не требуются. [Планетарный контур](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/KERN_PLANETARY_BOOTSTRAP_0_1.md) · [Issue #51](https://github.com/i-strannik-i/eternal-galaxy/issues/51) · [Полный аудит](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/FULL_PROJECT_AUDIT_AND_RECONCILIATION_2026-12-14.md). Production migration остаётся DISABLED.


## Критический путь к рабочей системе Helios → New Eden → Meridian

### 1. Helios/Triad v4.1 — модель и эфемерида
Канонические численные параметры закреплены в `Server/Data/helios_triad_v4_1.json`. Selena-II: 470 493,190 км / 34,44 суток. Исправлена барицентрическая схема AB и AB–C; Aegis Hill radius — 14,56374 AU. Серверный источник положения — `HeliosSystemEphemeris`. Независимая 3 000-летняя N-body проверка показала ограниченные орбиты десяти массивных тел и контрольных троянских трассеров. Сборка C# и тесты ещё должны пройти.

### 2. Meridian — серверная станция
Орбита зафиксирована как геосинхронная экваториальная, радиус 47 475,9766 км, высота 40 786,4266 км, период 26,6667 часа. Станция имеет нулевую массу. В серверном коде закреплены четыре зоны и динамические виртуальные причалы для всех 18 классов; общий предел 1 000 одновременных кораблей, без геометрической проверки. Следующий gate: Release build, targeted/full Server.Tests, свежий старт, стыковка/отстыковка/перезапуск и проверка предела 1 000.

### 3. Meridian cargo/logistics
Складская вместимость, метаданные объёма предметов и граф маршрутов пока не приняты. Количество PU/GU/EA остаётся целочисленным; объём перевозки должен задаваться в каталоге каждого предмета полем `volume_m3_per_unit`, а не выводиться универсальным преобразованием PU/GU/EA в м³. После утверждения каталога настроить склад, загрузку, разгрузку и маршруты, не меняя существующие LOAD/UNLOAD semantics.

### 4. New Eden — реальная планетарная промышленность (Issue #51)
После серверной приёмки Meridian: закрепить координаты и конечные запасы 14 типов руд, реализовать добычу, переработку, сплавы и 16 рецептов компонентов. Произвести первый `INDUSTRIAL_KERN` на Новой Эдем из реальных локальных ресурсов.

### 5. Первый рейс и сквозная логистика
Только после производства «Керна» на планете выполнить его маршрут на Meridian и проверить передачу типизированных партий без потерь, дублирования и синтетического поступления ресурсов. Meridian не может отправить компоненты на планету до появления первого корабля.

### 6. Unity — последний этап
После серверной приёмки Helios, Meridian, New Eden, первого Kern и cargo logistics: интегрировать визуальные модели станции/кораблей, физическое движение и интерфейс EGO. Unity не переносится вперёд ради тестового обхода серверных зависимостей.

## Ship modules, component blueprints and fitting · VERIFIED локально (0.2)

- Новая ветка `feature/ship-modules-fitting-production-0-1` основана на завершённой серверной ветке Issue #50. Она не объединяет и не переписывает ранее реализованные ship production / Resource Ledger системы.
- Добавлены 34 позиции модулей/аппаратов и 53 чертежа: 19 компонентных (16 существующих BOM recipes + 3 новых typed components) и 34 модульных.
- Входы используют существующие typed `ALLOY_*`, `METAL_*`, `MAT_*` и `COMP_*` из BOM 0.2. Новые модули не используют общий `ORE`/`ALLOY` или legacy mix как замену.
- Компонентное и модульное производство использует общий Blueprint Registry/market и Resource Ledger; выпуск компонента/модуля зачисляется на настроенный delivery location.
- Реализованы fitting-профили для всех 18 классов, серверные install/remove, проверка slot group/size/role/PWR/CPU/THR и Ledger movement.
- Реализованы загрузка/выгрузка дронов и истребителей с проверкой типа ангара и HCU. Развёртывание/боевое управление DC/FC остаётся отдельным этапом.
- `TRANSPORTER` остаётся одним универсальным корпусом; товарные/рудные/газовые секции — сменные модули, не новые ship class IDs.
- Серверная проверка 0.2 на Windows / .NET SDK 10.0.404: целевые Debug-тесты 38/38, полный Debug-набор 206/206, Release-сборка без предупреждений и ошибок, полный Release-набор 206/206.
- Production migration остаётся DISABLED. GitHub Actions не запускались. `main` и `integration` не менялись; PR/merge не создавался.
- Следующий серверный этап для игрового запуска — настройка площадки и снабжения на тестовом окружении. [Спецификация](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/02_GAMEPLAY/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1.md) · [отчёт реализации](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/SHIP_MODULES_FITTING_AND_PRODUCTION_0_1_REPORT.md).


## Module production output recovery · VERIFIED локально (0.2)

В исправляющей ветке `fix/module-production-output-recovery-0-1` устранён путь безвозвратной потери результата при ошибке финального зачисления модуля в Resource Ledger. Заказ теперь сохраняется в `OUTPUT_PENDING`; следующий производственный тик повторяет только идемпотентное зачисление результата. Уже израсходованные материалы и чертёж не расходуются повторно, а повторный тик после успешной выдачи не создаёт копию предмета. Добавлен регрессионный тест на конфликт категории склада, восстановление, сохранность входов и отсутствие дубликата.

На ветке `codex/module-production-output-recovery-validation-0-2` подтверждены повторная ошибка выдачи, сохранение прогресса, освобождение слота, восстановление из старого FAILED-сохранения и единственное зачисление результата. Серверный SHA `dc8d7f21d176eb52b3a0dd9ff3941e9925e51c72`. [Проверка 0.2](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/MODULE_PRODUCTION_RELEASE_VALIDATION_0_2_REPORT.md) · [история исправления 0.1](https://github.com/i-strannik-i/eternal-galaxy/blob/6ad70ea85167667d799058c28d2f492560481071/docs/reports/MODULE_PRODUCTION_OUTPUT_RECOVERY_0_1_REPORT.md).
 