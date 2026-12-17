# Сквозные сценарии

## Производство в Эскине

Полная приемка владельцем в APK зафиксирована в [Issue №66](https://github.com/i-strannik-i/eternal-galaxy/issues/66), **OWNER-CONFIRMED**. Для сопоставления проверены треки Stage 01, Issue №62, рынка, свежего RC и все доступные удалённые heads по Unity Assets/Packages. В статическом поиске по клиентским деревьям непустые совпадения ship-production проходят через Market. Список маршрутов сравнен с регистрацией HTTP на сервере. Старый отчёт о просмотре выборочных partial-файлов не использован как доказательство отсутствия функции.

| Шаг | Фактический путь | Статус на указанном уровне |
| --- | --- | --- |
| Открыть Эскин → Рынок → Чертежи → Купить/Продать/Мои ордера | PlanetStart.Eskin активирует RefreshEskinMarket → [EskinMarket](../../../Assets/Scripts/PlanetStart.EskinMarket.cs#L146) → [ArrivalServer.Market](../../../Assets/Scripts/ArrivalServer.Market.cs#L84) | API/INTEGRATION WIRED |
| Купить экземпляр от NPC либо из лота, увидеть владение и выставить/снять лот | [Клиент](../../../Assets/Scripts/PlanetStart.EskinMarket.cs#L470) → offers/purchase или listings → [регистрация](../../../Server/ShipProductionEndpoints.cs#L12) → AccountStore.Blueprints, переход владельца и сохранение | TEST VERIFIED |
| Подготовить материалы и площадку, просмотреть BOM и остатки | [GET preview](../../../Server/ShipProductionEndpoints.cs#L37) → [проверки владения и площадки](../../../Server/AccountStore.ShipProduction.cs#L53) → BOM, входной склад, work ticks, дефициты. Профиль kern-alpha-rc подключается в Program | TEST VERIFIED |
| Заказать, смотреть статус и очередь, отменить допустимый заказ | [POST/GET orders, cancel](../../../Server/ShipProductionEndpoints.cs#L41) → AccountStore.ShipProduction → idempotency, ledger reserve/release, очередь и persisted order | TEST VERIFIED |
| Дождаться завершения и получить один ShipId | [Фоновый тик](../../../Server/Program.cs#L590) → [RegisterCompletedBuild](../../../Server/AccountStore.ShipProduction.cs#L274) → регистр судов, сохранённый результат, восстановление | TEST VERIFIED |
| Связать полный APK путь с точным клиентом и вызвать preview/orders из Unity | Серверные вызовы и клиентскую витрину можно проследить на базе. Для остальной цепочки APK нет идентифицированного commit, SHA-256 и записи прохождения операций. Аудит не нашёл такого вызова по картам C# и строковым маршрутам на проверенных heads | BLOCKED · нужна идентификация уже принятого APK и его исходной ревизии |
| Самостоятельно получить первый Kern blueprint в чистом RC | [ShipProduction:Offers](../../../Server/Program.cs#L42) задаётся конфигурацией. Отдельный профиль подключает Industry, Cargo и Site. В предлагаемом снимке оффера для стартовой выдачи нет в профильном JSON | NOT TESTED · владелец подтверждает общий APK путь, но конкретный чистый профиль в Unity пока не подтверждён |

## Остальные маршруты

| Сценарий | Цепочка | Проверенная граница |
| --- | --- | --- |
| Вход, профиль и reconnect | ArrivalTitle → ArrivalServer.RegisterByNickname → /auth/alpha/register → AccountStore → /characters → PlanetStart.Spawn. World arrival создаёт присутствие и возвращает кадры | См. прогон Unity и [исторический Stage 06](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_06_ISSUE_62_WORLD_REPLICATION.md) |
| Рынок оборудования и материалов | Эскин → GET market + goods requests → EskinMarketEndpoints → reserve → платёж и transfer reserved → обновление витрины | TEST VERIFIED. Рабочий [отчёт рынка](../ESKIN_MARKET_AUDIT_2026-12-16.md) привязан к своей ветке |
| Добыча → склад → переработка → Kern | industry extract/process → finite deposits → Ledger typed accounts/recipes → production site → ShipId | Исторический RUNTIME VERIFIED для изолированного профиля [Issue №62](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_02_ISSUE_62_KERN_PROFILE.md). Полный путь добычи и игрокового заказа одним Unity-сеансом не подтверждён |
| Новая Эдем → Meridian → Новая Эдем, один произведённый ShipId | cargo load/reserve → dispatch → AccountStore.KernCargo → hold/segment/receipt → unload + Ledger balances → возврат | Исторический RUNTIME VERIFIED для сервера на [ca1a657](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_03_ISSUE_62_KERN_RETURN.md). Учебный груз в Unity покрывает другой сценарий |
| Стыковка и освобождение слота | Survey/flight → ArrivalServer.SendMeridianOrder → /ships/{shipId}/docking → MeridianDocking → virtual slot/release → EGO/hangar | TEST VERIFIED для сервера. Исторический [BlueStacks](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_01_HELIOS_MERIDIAN_ACCEPTANCE.md). В Unity отдельно проверен учебный режим |
| Карта, полёт, академия, планетарная и орбитальная сцены | PlanetStart → PlanetMap/ValleyFlight/PlanetCruise/Academy → orbital visual slice → camera/terrain/collision/scenario state | См. точный прогон Unity, офлайн-сценарии и фотоприложение |
| Два клиента, статус рейса, исчезновение и reconnect | CharacterId/World POST → WorldReplication → remote avatar/ship label → тайм-аут → повторный вход | Исторический RUNTIME VERIFIED для стартового района на Windows, client da1705e. Рендер самостоятельного корабля, непрерывные координаты, столкновения, AOI и capacity отдельно не подтверждены |
| Чат, права, организация и контракты | Эскин/Chat → ColonyChat → account ownership. Organization endpoints → CorporateSystem. Contracts UI → список курьерских рейсов | API/INTEGRATION WIRED. Полный социальный и юридический циклы — NOT TESTED |
| Сохранение и восстановление | AccountStore/ResourceLedger → snapshots/checkpoint/backup → загрузка сохранения → проверки баланса, заказов, регистрации | TEST VERIFIED для набора сервера. Доказательства исторического восстановления не описывают текущее production окружение |
