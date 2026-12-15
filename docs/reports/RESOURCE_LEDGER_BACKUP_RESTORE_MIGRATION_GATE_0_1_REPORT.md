# Resource Ledger — проверка backup, restore и изолированной миграции 0.1

- Задание — [Issue #49](https://github.com/i-strannik-i/eternal-galaxy/issues/49).
- Исходный HEAD — `967c3f987275cd0daa60396ec592717bd6e4547f`. Ветка — `test/resource-ledger-backup-restore-migration-gate-0-1`.
- Итоговый SHA проверенного кода — `370fd9b875088b2482e7befaaa508ceac1e89459`. Отчёт и статус добавлены следующим коммитом.
- Проверены [ROADMAP](../01_PRODUCT/ROADMAP.md), [состояние проекта](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md), [STATUS](../STATUS.md), [спецификация миграции](../02_GAMEPLAY/MINING_INDUSTRY_PROCESSING_AND_LEGACY_MIGRATION_1_0.md), отчёты [№47](RESOURCE_LEDGER_MERIDIAN_VALIDATION_0_1_REPORT.md) и [№48](NEW_EDEN_ECONOMY_SERVER_REGRESSIONS_0_1_REPORT.md).

| Область | Итог |
|---|---|
| Backup | BACKUP VERIFIED |
| Restore | RESTORE VERIFIED |
| Migration и rollback на изолированной копии | ISOLATED MIGRATION VERIFIED |
| Обычный запуск сервера в среде Production | RUNTIME GUARD VERIFIED |
| Release build, Meridian / Resource Ledger и весь Server.Tests | SERVER TESTS VERIFIED |
| Миграция пользовательских сохранений и startup hook | DISABLED |

## Аудит исходного состояния

На базе `ResourceLedgerMigration.Preflight` проверял старые количества и поддерживаемые статусы, вычислял логическую контрольную сумму. `Apply` копировал Ledger в памяти, переводил остатки, выставлял migration version и обнулял исходные числовые поля после проверки кандидата. Успешная миграция фиксировала исходную логическую сумму, сумму Ledger и его ревизию. При повторе сумма снимка проверялась на исходной ревизии, а после обычных ledger-транзакций проверялись инварианты и отсутствие регресса ревизии. Backup guard и adapter guard были булевыми аргументами этого низкоуровневого метода. Файлового журнала backup metadata, SHA-256 исходных байтов, restore и атомарной публикации результата миграции в этом пути не было.

[AccountStore](../../Server/AccountStore.cs#L1189) уже хранил JSON атомарно под lock в обычных операциях. [Program](../../Server/Program.cs#L27) создавал AccountStore, выполнял штатную инициализацию и запускал мировой тик. Вызовов `ResourceLedgerMigration.Apply` в серверном коде базы не было. Compatibility adapter включался по сохранённой migration version. Проверены и исходные поиски, и обычный запуск на legacy-фикстуре после изменений.

| Риск | Что было в исходном коде | Что добавлено или проверено |
|---|---|---|
| Потеря исходника и частичная запись | Detached-кандидат только в памяти, обычный AccountStore уже использовал временный файл | Backup, restore и миграция публикуются через тот же атомарный writer в новые файлы. Сбой после flush и до rename проверен. Исходная и восстановленная копии остались целыми |
| Повреждённая или подменённая копия | Булев флаг не доказывал содержимое файла | Backup envelope связывает точные байты, SHA-256, исходный формат, schema/migration versions и целевую версию. Повтор читает и проверяет envelope и исходный SHA |
| Неизвестные версии | Проверка Ledger schema существовала, будущая migration version могла пройти как уже применённая | Неподдерживаемые версии отклоняются. Неизвестные и дублирующиеся поля вне известного формата отклоняются файловым чтением |
| Двойное начисление | Повтор по версии и детерминированные транзакции. Совпадающий pre-existing остаток в ключе ещё не считался конфликтом | Проверка пересечения planned credits с существующим балансом или RequestId в Ledger, запрет дублированных партий. Повтор миграции проверен побайтно |
| Владелец, location, резервы | Фиксированные адреса для запасов, разрешённые статусы и leg для Meridian | Предварительная сверка владельцев с персонажами, legacy source/destination, формата записи Ledger, валидности резервов и конфликтующего route leg |
| Повторный учёт принятых партий | Local `ACCEPTED` и Meridian `DELIVERED` уже исключались из начислений | Исключение подтверждено общими суммами и поадресной сверкой. Активные local/станционные партии оставлены на своих узлах |
| Неявный запуск | Hook отсутствовал, обычные endpoints читали версию сохранения | Файловый сервис внутренний и вызывается явно только в тестах. Production host и мировой тик проверены на legacy-копии |

## Файловый путь

1. Read-only preflight разбирает legacy JSON во временную модель и проверяет источники, адреса, версии и существующие резервы.
2. `CreateBackup` читает исходные байты, формирует envelope версии 1 и записывает его в новый файл. Файл перечитывается. SHA-256 сверяется с его payload, версии — с политикой и вложенным JSON.
3. `Restore` повторно проверяет envelope и записывает исходные байты в новый путь. Существующий файл не заменяется.
4. `Migrate` читает восстановленную копию, сверяет её байты с проверенным backup, проверяет наличие compatibility adapter и применяет текущую миграцию к отделённому `StoreData`. Готовый JSON содержит логическую сумму миграции и SHA-256 связанного исходника.
5. [Атомарная запись AccountStore](../../Server/AccountStore.cs#L1194) сбрасывает временный файл на диск, затем публикует его переименованием в каталоге результата. Файловый gate использует `overwrite: false`. Внутренний тестовый seam перед публикацией отсутствует в API и конфигурации сервера.
6. При повторе уже мигрированный результат используется как вход. Требуются тот же исходный backup и контрольная сумма. Возвращается `AlreadyApplied`. Сохранение и новый выходной файл остаются без изменений.

В этом проходе исходный файл и восстановленная копия служат неизменяемыми входами. Проверочный результат записывается отдельным файлом. Операция работает на изолированных копиях и не привязана к рабочему lock текущего сервера. Для живых сохранений требуется отдельный протокол исключения конкурентной записи и процедуры переключения.

## Синтетические проверки

Все входы созданы [тестами](../../Server.Tests/ResourceLedgerMigrationGateTests.cs) внутри уникальных временных каталогов. Использованы два синтетических владельца с личными запасами, рынок, буфер карьера, склад и вход мастерской, склад станции, активные local и Meridian shipments, завершённые записи истории и независимая типизированная позиция с резервом. Для проверки точных байтов использована отдельная копия JSON с UTF-8 BOM. Production storage и пользовательские данные не открывались.

| Проверка | Наблюдаемый результат |
|---|---|
| Исходный preflight и backup | Байты исходника равны baseline после обеих операций. Backup версии 1 хранит SHA-256, формат legacy JSON, source migration 0, Ledger schema 1 и target migration 1 |
| Отсутствующий, пустой, повреждённый или несовместимый backup | Restore и migrate отказали до публикации. Проверены битый JSON, усечённый payload, неверный SHA-256, версии envelope/schema/source/target и неподдерживаемая версия во вложенном файле при корректном SHA-256 |
| Restore | SHA-256 и байты совпали, десериализованные данные совпали, сохранены владельцы/локации/резервы/активные shipments. Попытка записать по исходному пути отклонена |
| Adapter и сверка источника | Без adapter получен `legacy-compatibility-adapter-required`. Копия с теми же данными, но другими байтами отклонена. Подмена backup для уже мигрированного снимка также отклонена |
| Незаконное состояние | Отклонены неизвестный тип legacy-груза и неизвестная категория, отрицательный баланс, превышение резерва, неизвестная локация local batch, неверный Meridian leg, неизвестный владелец, дублированная партия, пересечение Ledger с legacy и неподдерживаемые версии |
| Изолированная миграция | Сохранены 48 ед. `LEGACY_ORE_MIX` и 9 ед. `LEGACY_ALLOY_MIX`. Независимый `ORE_IRON` остался 6 ед. с резервом 2. Сверены адреса обоих владельцев, районные и станционные остатки, активный транзит и terminal capacity wait. `ACCEPTED` и `DELIVERED` повторно не начислены |
| Чтение после миграции | Новый AccountStore открыл мигрированный файл и вернул подтверждённые личные запасы, рыночный остаток и склад станции через действующий compatibility adapter |
| Повтор и rollback | Повтор вернул `AlreadyApplied` без изменения байтов. Искусственный сбой после flush не создал итоговый файл, временный файл удалился, backup и исходные файлы остались целыми. Restore в новый recovery-путь вернул baseline; повторная миграция оттуда завершилась |
| Runtime guard | TestServer с обычным хостом в среде `Production` вернул HTTP 200 и сохранил маркер выполненного мирового тика. Migration version осталась 0. Личные и складские остатки и независимый Ledger-резерв совпали с legacy-фикстурой |

## Release-прогон

Windows 11 Pro x64, ОС `10.0.26300`. SDK `10.0.405`, MSBuild `18.9.25+13555f31c`, хост/Runtime `10.0.16`, RID `win-x64`. SDK подключён локально к PATH процесса.

```powershell
dotnet --info
dotnet --list-sdks
dotnet restore Server/EternalGalaxy.Server.csproj
dotnet build Server/EternalGalaxy.Server.csproj --configuration Release --no-restore
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName~ResourceLedgerMigrationGateTests'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release --filter 'FullyQualifiedName~Meridian|FullyQualifiedName~ResourceLedger'
dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj --configuration Release
```

| Команда | Exit code | Результат |
|---|---:|---|
| `dotnet --info`, `dotnet --list-sdks` | 0 / 0 | SDK и runtime подтверждены |
| Release restore и build | 0 / 0 | 0 предупреждений, 0 ошибок сборки |
| Новые backup/restore/migration tests | 0 | 27 passed, 0 failed, 0 skipped |
| Meridian / Resource Ledger | 0 | 111 passed, 0 failed, 0 skipped |
| Полный Server.Tests | 0 | 168 passed, 0 failed, 0 skipped |

Полные журналы команд и коды завершения сохранены в `%TEMP%/eg-issue49-migration-gate/issue49-command-logs.zip`. Ошибок итогового прогона нет.

## Изменённые файлы и границы

- [ResourceLedgerMigrationGate.cs](../../Server/ResourceLedgerMigrationGate.cs) — внутренние файловые preflight, backup, restore и guarded migration.
- [ResourceLedgerMigration.cs](../../Server/ResourceLedgerMigration.cs) — дополнительные проверки версии, Ledger-инвариантов, legacy партий и пересечения с ранее учтённым балансом.
- [AccountStore.cs](../../Server/AccountStore.cs) — переиспользуемая атомарная публикация JSON и необязательная метка SHA-256 для результата файловой миграции.
- [ResourceLedgerMigrationGateTests.cs](../../Server.Tests/ResourceLedgerMigrationGateTests.cs) — автоматическая приёмка на синтетических файлах.
- [STATUS.md](../STATUS.md) и [PROJECT_DEVELOPMENT_STATE.md](../PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md) — результаты этого этапа. Предыдущие отчёты и ROADMAP сохранены.

**Production migration остаётся DISABLED.** Проверка покрывает поддерживаемый legacy JSON на контролируемых копиях и сбой до публикации. Она не включает физическое отключение питания, тест живого конкурентного доступа, аудит всех исторических форматов и переключение рабочего хранилища. SHA-256 подтверждает целостность байтов относительно метаданных выбранной копии. Подлинность backup относительно внешнего источника зависит от доверия к месту хранения. Следующий безопасный шаг — отдельно согласовать протокол остановки записи, независимого хранения backup и восстановления перед любым решением об активации. Производство «Керна» остаётся BLOCKED. Unity/Android вне этапа.
