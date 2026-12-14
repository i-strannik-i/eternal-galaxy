# PROJECT DEVELOPMENT STATE — ETERNAL GALAXY

**Обновлено:** 14 декабря 2026 года  
**Рабочая ветка:** `feature/resource-ledger-logistics-write-path-0-1`  
**Контрольный HEAD после аудиторских записей:** `8166b4a54eb2560d8ca61ce66176ac73581b8a98`  
**Последний исходный кодовый коммит:** `efacfced8a6e5d7bee011d9d4b7f2bc5f808060e`

## Активная задача

Завершить ledger-backed логистику руды от Новой Эдем до терминала «Меридиана» и обратный маршрут, используя уже существующие server-side shipment/work-order процессы. Не перепроектировать систему Гелиос и не менять утверждённые адреса маршрута.

## Состояние

| Участок | Статус | Примечание |
|---|---|---|
| Quarry production → Ledger buffer | SOURCE IMPLEMENTED / NOT VERIFIED | Идемпотентный credit в `NEW_EDEN_QUARRY_BUFFER`; тестовый исходник добавлен, но не запускался. |
| Buffer → cargo batch reservation | SOURCE IMPLEMENTED / NOT VERIFIED | Списание буфера и зачисление партии в `NEW_EDEN_CARGO_READY`; повтор RequestId идемпотентен. |
| Dispatch / carrier / transit / delivery | SOURCE IMPLEMENTED / NOT VERIFIED | Перемещение баланса партии по New Eden cargo locations. Регресс статуса отклоняется. |
| Delivery → workshop warehouse | SOURCE IMPLEMENTED / NOT VERIFIED | Приёмка в `NEW_EDEN_WORKSHOP_WAREHOUSE`. |
| Workshop warehouse → workshop input | SOURCE IMPLEMENTED / NOT VERIFIED | Поддержаны частичные передачи. |
| Workshop warehouse → regional air logistics → main spaceport → orbital cargo terminal → Meridian cargo terminal | NOT IMPLEMENTED IN LEDGER | Логический маршрут и существующие Meridian shipments/work orders описаны/реализованы в серверном контуре; ledger transfers к ним не подключены. |
| Обратный маршрут Meridian → New Eden | NOT IMPLEMENTED IN LEDGER | Требуется интеграция в существующий inbound flow. |
| Сквозные tests/build | NOT VERIFIED | .NET SDK отсутствует в доступной среде; GitHub Actions вручную не запускать. |
| Resource Ledger migration | DISABLED | Не включать до полного завершения write-path и отдельного backup/restore подтверждения. |
| Производство промышленного корабля «Керн» | BLOCKED | Не разблокировать до реальной ресурсной цепочки и проверки логистики. |

## Последние изменения

- Код: `efacfced8a6e5d7bee011d9d4b7f2bc5f808060e` — запрет backward cargo ledger transitions.
- Документация: `bb6695b977cc9c4f1f3edda699fdf5d03c96cb1f` — аудит Meridian ledger integration в отчёте.
- Документация: `8166b4a54eb2560d8ca61ce66176ac73581b8a98` — статус Meridian ledger integration.
- Сравнение рабочей ветки с `feature/resource-ledger-compat-adapter-0-1`: 18 commits ahead, 0 behind на момент аудита.

## Следующий обязательный шаг

Открыть полный исходник объявления `MeridianLogistics` и связанные модели shipment/state/work order. Проверить реальные статусы, владельца партии, количество, source/destination, моменты складских списаний/зачислений, capacity wait state, NPC LOAD/UNLOAD и retry behavior. Только после этого добавлять ledger-транзакции к существующим переходам и тесты outbound/inbound, частичных партий, повторов, capacity, rollback, persistence и сохранения общего количества.

## Ограничения

- Не менять `main` или integration и не создавать PR/merge без отдельного разрешения.
- Не включать migration hook и не мигрировать пользовательские сохранения.
- Не запускать GitHub Actions вручную.
- Не придумывать новые логистические узлы, физические координаты, вместимости или времена рейсов.
- Сборку, тесты, Unity и Android считать непроверенными, пока не получен реальный результат соответствующей среды.
