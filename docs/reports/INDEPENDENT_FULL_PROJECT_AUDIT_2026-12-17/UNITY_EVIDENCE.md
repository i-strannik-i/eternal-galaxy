# Unity · новые прогоны и фотогалерея

База клиента и тестового сервера `2d635a0c7dee3c8146165b4554b30b1ab8d23136`. Windows 11 Pro x64 (10.0.26300), Unity 6000.0.77f1, .NET SDK 10.0.405, Python 3.11.9. [Выдержки журналов и SHA-256](UNITY_RUN_EXCERPTS.txt). Сырой журнал и бинарники хранятся локально. Приложены все **44** кадра нового прогона и [их контрольные суммы](UNITY_PHOTO_SHA256.txt).

| Проверка | Команда или точка входа | Результат |
| --- | --- | --- |
| Компиляция и базовый импорт Unity | `Unity.exe -batchmode -nographics -quit -projectPath <worktree> -logFile <log>` | BUILD VERIFIED · 0 со вторым экземпляром редактора. Первый вернул 1 из-за отсутствующего UnityPackageManager.exe |
| Windows Player и сцены | `Unity.exe -batchmode -projectPath <worktree> -executeMethod EternalGalaxy.Editor.World.UnityValidation.BuildWindowsIntegrationCandidate -quit -logFile <log>` | BUILD VERIFIED · 0, Windows x64, 125 673 111 байт по BuildReport. Валидатор открыл все шесть сцен без missing scripts и дважды импортировал DEM с устойчивым GUID |
| Эскин, офлайн | `Unity.exe -batchmode -projectPath <worktree> -executeMethod HeliosSurveyPlayModeValidation.RunEskinOffline -logFile <log>` | RUNTIME VERIFIED · 0 дважды. Учебная стыковка, отстыковка, ангар/почта, курс, орбита, посадка, карта, панорамирование, перелёт через бывшую границу региона и дата-линия |
| Гелиос и «Меридиан», онлайн | `Unity.exe -batchmode -projectPath <worktree> -executeMethod HeliosSurveyPlayModeValidation.Run -logFile <log>` + `EG_HELIOS_TEST_ENDPOINT` на новый loopback | RUNTIME VERIFIED · 0 в базовом сценарии. Вход и пилот, онлайн-присутствие, живой снимок 18 тел, виртуальная станция, четыре пояса, эфемерида, орбитальный визуал и учебный ангар |
| Расширенный маршрут «Керна» | Та же команда с `EG_KERN_CAPTURE_DIR`, повтор на свежем серверном хранилище | DEFECT REPRODUCED · 1 дважды на assert `The route must open a terrain camera behind and above Kern.`. Прогон с полным набором кадров дошёл до камеры после предыдущих успешных проверок. Этот шаг и последующие проверки маршрута внутри блока нельзя считать пройденными |
| Server.Tests | `dotnet test Server.Tests/EternalGalaxy.Server.Tests.csproj -c Release --logger "trx;LogFileName=issue66.trx"` | TEST VERIFIED · 0, 234 прошли, 0 failed, 0 skipped |
| Топология | `python -m unittest discover -s scripts/world -p "test_*.py"` | TEST VERIFIED · 0, 24 прошли |

Для повторения серверного сценария запустить из `Server` собранный DLL под `ASPNETCORE_ENVIRONMENT=Development` с параметрами `--urls http://127.0.0.1:<свободный-порт> --NewEdenIndustryProfile kern-alpha-rc --Auth:Stage alpha --Auth:Mode nickname --Lan:Enabled false --Storage:Path <новый-временный-каталог>/players.json`. Указать этот адрес в `EG_HELIOS_TEST_ENDPOINT` и дождаться ответа `/health` перед Unity. Для фото задать каталоги через `EG_VALLEY_CAPTURE_DIR`, `EG_PLANET_SURFACE_CAPTURE_DIR`, `EG_MERIDIAN_CAPTURE_DIR`, `EG_STARLIGHT_CAPTURE_DIR`, `EG_KERN_CAPTURE_DIR`, `EG_HANGAR_CAPTURE_DIR` и `EG_REGIONAL_CAPTURE_DIR`. Два запуска с проверкой камеры использовали новые серверные хранилища и один локальный профиль Unity Editor. Профиль редактора не сбрасывался.

Первый запуск полного валидатора без явного endpoint обратился к уже работающему локальному серверу, жёстко указанному в валидаторе. Регистрация тестового ника была отклонена. Этот запуск не считается прогоном изолированного контура. Все повторные запуски использовали явно заданный loopback и новое серверное хранилище.

Фото получены штатным валидатором через `Camera.Render`, размер 1440 × 810. Кадры доказывают работу рендера в указанных сценариях. Маршрут камеры «Керна» завершился до первого кадра этого раздела. Кадры исторических сборок доступны по исходным отчётам.

- [Принятая Stage 05 и идентичность исторического RC60](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_05_UNITY_ANDROID_RC_BUILD.md)

- [Стыковка BlueStacks, журнал и кадры](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_01_HELIOS_MERIDIAN_ACCEPTANCE.md)

- [Два Windows-клиента, кадры и журналы](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_06_ISSUE_62_WORLD_REPLICATION.md)

- [Кадры и замеры растительности Stage 04](../ALPHA_LAUNCH_READINESS_2026-12-16/STAGE_04_NEW_EDEN_VISUAL_AND_MAP_ACCEPTANCE.md)

## Проверка внутренних ссылок управляющих документов

Проверены относительные пути в INDEX, STATUS, DECISIONS, ROADMAP, PROJECT_DEVELOPMENT_STATE и master task map на базе. Проверка не оценивает HTTP-ответы и внутренние anchors.

Проверка обнаружила только шаблон имени файла `evidence/stage-NN/имя-файла.png` в примере оформления. Рабочие относительные пути из проверенных документов разрешаются.

## Все новые кадры Unity


### Ангар и учебный корабль

**01-ship-in-hangar**

![Unity · 01-ship-in-hangar](unity-photos/hangar/01-ship-in-hangar.jpg)

**02-hangar-alternate-view**

![Unity · 02-hangar-alternate-view](unity-photos/hangar/02-hangar-alternate-view.jpg)


### Станция «Меридиан»

**01-meridian-overview**

![Unity · 01-meridian-overview](unity-photos/meridian/01-meridian-overview.jpg)

**02-command-core**

![Unity · 02-command-core](unity-photos/meridian/02-command-core.jpg)

**03-hangar**

![Unity · 03-hangar](unity-photos/meridian/03-hangar.jpg)

**04-hangar**

![Unity · 04-hangar](unity-photos/meridian/04-hangar.jpg)

**05-hangar**

![Unity · 05-hangar](unity-photos/meridian/05-hangar.jpg)

**06-hangar**

![Unity · 06-hangar](unity-photos/meridian/06-hangar.jpg)

**07-training-flight**

![Unity · 07-training-flight](unity-photos/meridian/07-training-flight.jpg)


### Полёт и посадка на поверхности

**01-woodland-overflight**

![Unity · 01-woodland-overflight](unity-photos/planet_surface/01-woodland-overflight.jpg)

**02-landed-kern**

![Unity · 02-landed-kern](unity-photos/planet_surface/02-landed-kern.jpg)

**03-on-foot**

![Unity · 03-on-foot](unity-photos/planet_surface/03-on-foot.jpg)

**04-kern-field-contact**

![Unity · 04-kern-field-contact](unity-photos/planet_surface/04-kern-field-contact.jpg)

**05-ridge-flight**

![Unity · 05-ridge-flight](unity-photos/planet_surface/05-ridge-flight.jpg)

**06-ridge-low-flight**

![Unity · 06-ridge-low-flight](unity-photos/planet_surface/06-ridge-low-flight.jpg)


### Орбита и 13 региональных видов

**NE-CITY-001-wide**

![Unity · NE-CITY-001-wide](unity-photos/regional/NE-CITY-001-wide.jpg)

**NE-CITY-001**

![Unity · NE-CITY-001](unity-photos/regional/NE-CITY-001.jpg)

**NE-CITY-002**

![Unity · NE-CITY-002](unity-photos/regional/NE-CITY-002.jpg)

**NE-CITY-003**

![Unity · NE-CITY-003](unity-photos/regional/NE-CITY-003.jpg)

**NE-CITY-004**

![Unity · NE-CITY-004](unity-photos/regional/NE-CITY-004.jpg)

**NE-CITY-005-wide**

![Unity · NE-CITY-005-wide](unity-photos/regional/NE-CITY-005-wide.jpg)

**NE-CITY-005**

![Unity · NE-CITY-005](unity-photos/regional/NE-CITY-005.jpg)

**NE-CITY-006**

![Unity · NE-CITY-006](unity-photos/regional/NE-CITY-006.jpg)

**NE-CITY-007-wide**

![Unity · NE-CITY-007-wide](unity-photos/regional/NE-CITY-007-wide.jpg)

**NE-CITY-007**

![Unity · NE-CITY-007](unity-photos/regional/NE-CITY-007.jpg)

**NE-CITY-008**

![Unity · NE-CITY-008](unity-photos/regional/NE-CITY-008.jpg)

**NE-SET-001-wide**

![Unity · NE-SET-001-wide](unity-photos/regional/NE-SET-001-wide.jpg)

**NE-SET-001**

![Unity · NE-SET-001](unity-photos/regional/NE-SET-001.jpg)

**NE-SET-002**

![Unity · NE-SET-002](unity-photos/regional/NE-SET-002.jpg)

**NE-SET-003**

![Unity · NE-SET-003](unity-photos/regional/NE-SET-003.jpg)

**NE-SET-004**

![Unity · NE-SET-004](unity-photos/regional/NE-SET-004.jpg)

**NE-SET-005**

![Unity · NE-SET-005](unity-photos/regional/NE-SET-005.jpg)

**orbit**

![Unity · orbit](unity-photos/regional/orbit.jpg)


### Гелиос, звёзды и планетные тела

**00-helios-map**

![Unity · 00-helios-map](unity-photos/starlight/00-helios-map.jpg)

**01-helios-a**

![Unity · 01-helios-a](unity-photos/starlight/01-helios-a.jpg)

**02-aegis**

![Unity · 02-aegis](unity-photos/starlight/02-aegis.jpg)

**03-selena**

![Unity · 03-selena](unity-photos/starlight/03-selena.jpg)

**04-new-eden**

![Unity · 04-new-eden](unity-photos/starlight/04-new-eden.jpg)

**05-aegis-and-star**

![Unity · 05-aegis-and-star](unity-photos/starlight/05-aegis-and-star.jpg)


### Стартовая долина

**01-arrival**

![Unity · 01-arrival](unity-photos/valley/01-arrival.jpg)

**02-riverbank**

![Unity · 02-riverbank](unity-photos/valley/02-riverbank.jpg)

**03-aerial**

![Unity · 03-aerial](unity-photos/valley/03-aerial.jpg)

**04-rain**

![Unity · 04-rain](unity-photos/valley/04-rain.jpg)

**05-academy-kern**

![Unity · 05-academy-kern](unity-photos/valley/05-academy-kern.jpg)
