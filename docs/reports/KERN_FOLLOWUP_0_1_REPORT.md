# «Керн» — follow-up 0.1

- База: `codex/first-industrial-ship`, `4f29665bb714545e8a32ea60cadc9c51f32ccf09`.
- Ветка: `fix/kern-followup-and-navigation-tests-0-1`.
- Объём: исправление двух известных падений тестов и фиксация «Керна» в каноническом ROADMAP.

## Изменения

1. В `AccountStore.RequestMeridianNavigation` активный заказ навигации проверяется до производного `LocationKind = TRANSIT`. Повторная новая заявка для уже летящего корабля теперь должна возвращать конкретную ошибку `ship-already-in-navigation`, а не общий `ship-not-in-space`.
2. Тест реестра NPC обновлён с 6 до 7 записей и дополнен проверкой роли `REGIONAL_AIR_LOGISTICS_CARRIER`. Это отражает фактическую седьмую запись `NPC-NE-007`, а не удаляет NPC из игры ради старого ожидания.
3. Тест навигации дополнен ещё одним повторным запросом с новым RequestId.
4. ROADMAP и STATUS дополнены результатом проектирования «Керна» и точным ограничением: корабль не считается производимым до появления общего Resource Ledger, миграции и производственного runtime.

## Проверки и ограничения

- Код и тесты изменены, но в этой среде .NET SDK не запускался. Нельзя утверждать, что исправления прошли тесты.
- Следует повторить `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release` и `dotnet build Server/EternalGalaxy.Server.csproj -c Release`.
- Resource Ledger, миграция, рынок экземпляров чертежей и производственный runtime этим follow-up не реализованы.
- Unity, Android, EGO mining handlers не затрагивались.
- PR/merge не создавались; `main` и `integration` не менялись; GitHub Actions вручную не запускались.

