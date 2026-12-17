# Stage 06 · Репликация стартового района · Issue #62

**PASS для сценария двух Windows-клиентов в стартовом районе.** Оба вошли разными аккаунтами, увидели перемещение и направление второго персонажа. На стороне Nova отобразился статус рейса корабля Orion. После выхода Nova исчезла из сцены Orion через восемь секунд. Повторный вход вернул тот же CharacterId и актуальный статус корабля. Проверка охватывает стартовый район и дискретные состояния корабля. Физические координаты кораблей вне района, серверные столкновения, нагрузка и отдельная Android-приёмка новой репликации остаются открытыми.

База `e60bc05fa706cfc081d5d38b14cfbc6ca1b40381`. Серверный SHA `2f39370`. Клиентский SHA `da1705e40cbc3439ff9d3268fdce9891b83895ae` включает исправление одновременного создания локального ключа устройства. Первоначальный одновременный запуск выявил гонку видимого неполного файла. После атомарной публикации ключа оба клиента вошли с чистого stand-alone запуска. HTTP auth, presence, chat и backup используют существующие системы.

## Протокол

`POST /characters/{id}/world/arrival` под действующей Bearer-сессией обновляет собственный аватар. Сервер связывает поток с аккаунтом и сессией, использует идентификатор персонажа из реестра, подтверждает позицию по времени сервера, границам локации и скорости 5,4 м/с. Первое появление — на существующей площадке высадки. Дубликаты и устаревшие sequence возвращают текущий снимок без повторного движения; клиент отбрасывает запоздавшие снимки по epoch/tick. Ответ содержит serverTime, sequence, собственную позицию, до 32 ближайших аватаров и дискретное состояние их «Кернов» в радиусе 24 м. Состояние корабля приходит из серверного реестра. Данные авторизации в снимок не входят. Logout удаляет сущность сразу; при тишине восемь секунд поток удаляется при следующем обмене.

Unity опрашивает сервер раз в 250 мс плюс время запроса, сглаживает координаты и направление удалённых персонажей и согласует собственное предсказание с сервером при расхождении более 0,75 м. На другом клиенте отображается метка владельца и состояния корабля. Снимки движения действуют в пределах одной серверной сессии и стартовой сцены.

## Проверки и кадры

Windows x64, SDK 10.0.405. Restore, Release build, 35/35 целевых и 228/228 тестов полного набора завершились с кодом 0. `ArrivalWorldReplicatesMovementAndShipActionsWithIsolationAndReconnect` проверяет отдельные HTTP-аккаунты, недопустимое поле чужой сущности, попытку управления чужим персонажем и кораблём, повтор и запоздалый sequence, одновременные запросы, выход за AOI, истечение потока, выход и повторный вход. [Команды и лог](evidence/stage-06/issue-62-release.log) · [Снимки API без учётных данных](evidence/stage-06/issue-62-world-replication.json).

Unity 6000.6.12f1 / D3D11, два Windows x64 Player, 1280×720. Редактор версии 6000.0.77f1 из проекта не был установлен на этом стенде. Обычный Windows Player собран через `Unity.exe -quit -batchmode -nographics -accept-apiupdate -projectPath <worktree> -executeMethod EternalGalaxy.Editor.World.UnityValidation.BuildWindows -logFile <log>`. Автоматический прогон собран той же версией редактора с `-executeMethod EternalGalaxy.Editor.World.Issue62LocalBuild.Build`. Проверочный код в [скрипте сборки](evidence/stage-06/Issue62LocalBuild.cs.txt) и [скрипте сценария](evidence/stage-06/Issue62LocalAcceptance.cs.txt) добавлялся только локально. Он запускал действующий вход, сцену и контроллер, передавал изолированный loopback-адрес, разрешал HTTP только в этой проверочной сборке и сохранял кадры реальных камер. Сервер работал с `--environment=Development --urls=http://127.0.0.1:51864 --Storage:Path=<одноразовый файл>`. Клиенты запускались с `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -force-d3d11 -rc62Pilot A|B|B-return -rc62Out <каталог> -rc62Endpoint http://127.0.0.1:51864`. [Вывод редактора](evidence/stage-06/issue-62-unity-build.txt) · [Хронология обоих клиентов](evidence/stage-06/issue-62-unity-runtime.txt).

| Проверка | Реальный кадр |
| --- | --- |
| Orion видит Nova после движения | [Клиент A](evidence/stage-06/issue-62-a-movement.png) |
| Nova видит Orion после движения | [Клиент B](evidence/stage-06/issue-62-b-movement.png) |
| Nova видит рейс «Керна» Orion | [Клиент B](evidence/stage-06/issue-62-b-dispatch.png) |
| Orion после отключения Nova | [Клиент A](evidence/stage-06/issue-62-a-disconnected.png) |
| Оба клиента после переподключения | [Клиент A](evidence/stage-06/issue-62-a-reconnected.png) · [Клиент B](evidence/stage-06/issue-62-b-return-reconnected.png) |

Файлы реализации: `Server/WorldReplication.cs`, `Server/Program.cs`, `Assets/Scripts/ArrivalServer.cs`, `Assets/Scripts/PlanetStart.cs`, `Assets/Scripts/PlanetStart.WorldReplication.cs` и metadata, `Assets/Scripts/AlphaDevice.cs`. Интеграционный тест в `Server.Tests/NewEdenApiIntegrationTests.cs`.
