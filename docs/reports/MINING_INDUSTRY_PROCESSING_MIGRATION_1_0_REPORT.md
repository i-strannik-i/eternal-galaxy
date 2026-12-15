# Отчёт: Mining & Industry processing/migration 1.0 и корабельное производство

**Дата:** 14 декабря 2026  
**Ветка:** `design/mining-industry-processing-migration-1-0`  
**База:** `design/mining-industry-ship-bom-0-2`

## Выполнено

1. Создана спецификация переработки и миграции:
   `docs/02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md`.
2. Закрыты базовые рецепты для 15 руд, 5 сплавов и 7 газов.
3. Добавлены переходные/побочные ItemId: `MAT_MINERAL_TAILINGS`, `MAT_URANIUM_CONCENTRATE`, `LEGACY_ORE_MIX`, `LEGACY_ALLOY_MIX`.
4. Зафиксирована миграция старых запасов 1:1 без угадывания состава, с учётом персонажей, районного рынка, мастерской, складов и незавершённых cargo batches.
5. Создана спецификация производства кораблей и рынка чертежей:
   `docs/02_GAMEPLAY/SHIP_PRODUCTION_AND_BLUEPRINT_MARKET_0_1.md`.
6. Создан документ аудита:
   `docs/02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_MIGRATION_AUDIT_1_0.md`.
7. Обновлены Resource Catalog, BOM, ROADMAP, STATUS и INDEX.

## Результат аудита

- 15/15 руд имеют рецепт переработки.
- Все 5 рецептов сплавов имеют 100 PU входа и 100 PU выхода.
- 7/7 газов имеют отдельные ID и выход 10 GU сырья → 8 GU продукта.
- 16 компонентных рецептов остаются связаны с BOM.
- 12/12 BlueprintId согласованы с производственной спецификацией.
- Не найдено ссылок BOM на отсутствующие ItemId.
- Legacy cargo со статусом ACCEPTED не учитывается повторно; непринятые партии сохраняют свой идентификатор и статус.

## Важное ограничение

Это закрывает проектную спецификацию, но не означает, что миграция уже произведена в живых сохранениях. Серверный Resource Ledger, compatibility adapter, migration runtime, processing API/tick, ship production и blueprint market пока не реализованы. Серверный код не менялся.

Unit tests/build/runtime/Unity/Android не запускались. PR/merge не создавались; main/integration не менялись. Unity остаётся последним этапом.

Следующий этап: серверный Resource Ledger и идемпотентная миграция; после их приёмки — производственный контур 12 кораблей и рынок чертежей.
