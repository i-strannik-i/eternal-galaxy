# Stage 05 — единый клиент Unity и Android

**PARTIAL — Android на физическом устройстве подтверждён владельцем; формальная приёмка конкретного RC APK не завершена.** Пользователь 16.12.2026 сообщил: «Android — проверил — работает». Это снимает прежнюю блокировку отсутствием физического устройства. Однако в подтверждении не указаны модель устройства, версия Android, package/versionCode, SHA-256 APK, разрешение, полный сценарий и приложенные логи/видео. Поэтому это не приписывается автоматически APK RC60 0.2.20 (23) ниже и не подтверждает отдельный Release `alpha-0.2.20-30`.

| Компонент | Проверенный вариант |
| --- | --- |
| Клиент | `2eaf4d0740078abfb41b93940bdfe5b925b0a603`, Unity 6000.0.77f1 |
| Сервер | `c7f2562586bbf08e059b0f0fa93f11ea1e1b68f7` для запущенного Release; рабочие исходники `Server/` совпадают с клиентским SHA. Итоговый совместный Release build и 226/226 тестов на `6666e18626ec7c2c641e1b79749fe946a349045a`. |
| Пакет | `com.eternalgalaxy.neweden.rc60`, 0.2.20 (23), Gradle, IL2CPP, `arm64-v8a`, min SDK 26, target 36, landscape, APK v2. |
| APK | `EternalGalaxy-RC60-Integrated.apk`, 34 304 312 байт, SHA-256 `B4B1D07F09161E2B276BD2CA5B8AED8F0184C7C6E586CF0C04600EF2E6C369CB`. [Проверка APK](evidence/stage-05/apk-identity.txt) |

## Прогон

В BlueStacks прошли регистрация отдельного тестового профиля, создание персонажа, загрузка колонии, карта с целью задания, Эскин, список станций, рейс стартового «Керна» с фокусом на корабле и серверная стыковка с освобождением слота. После закрытия карточки RC60 и повторного запуска тот же персонаж доступен в списке и загружает колонию. В серверной записи сохранился один рейс с грузом со статусом `ARRIVED`, длительностью 22 с. [Рейс](evidence/stage-05/starter-kern-trip.json) · [Повторный вход](evidence/stage-05/rc60-reconnect-character.jpg) · [Видео стыковки, 69 с](evidence/stage-05/meridian-docking-bluestacks.mp4)

Ручной полёт, наземный HUD, переходы поверхность ↔ орбита и регрессионные проверки проводились в Unity Play Mode. Физическая проверка Android владельцем подтверждена, но точный набор пройденных сценариев и показатели устройства не приложены к отчёту. Длительный прогон, измерение FPS, pinch и полный logcat для конкретного APK остаются NOT EVIDENCED. BlueStacks периодически отвечает `error: closed` на ADB shell. [Play Mode](evidence/stage-05/unity-play-mode.txt) · [Устройства ADB](evidence/stage-05/adb-devices.txt)

![Стартовый Керн в рейсе к Меридиану](evidence/stage-05/rc60-orbital-flight.jpg)

## Локальная пересборка и установка

1. Открыть указанный SHA в Unity 6000.0.77f1 с Android Build Support, SDK 36, NDK и OpenJDK редактора. Для сети положить в `Assets/Resources/Arrival/ServerEndpoint.txt` URL выделенного HTTPS-сервера. Для тестового сертификата в `LocalServerCertificateSha256.txt` положить SHA-256 DER-сертификата в Base64. Для BlueStacks использован адрес `https://10.0.2.2:50710`. Приватный ключ хранится на тестовом хосте.
2. Для точного набора параметров RC60 временный метод редактора вызывает `EternalGalaxy.Editor.NewEdenAndroidBuild.BuildPlayer("Builds/Android/EternalGalaxy-RC60-Meridian.apk", "ETERNAL GALAXY - RC60", "com.eternalgalaxy.neweden.rc60", "0.2.20", 23, true)` через Reflection, так как метод private. Параметр версии — `int?`. Запустить `Unity.exe -batchmode -quit -buildTarget Android -projectPath <проект> -executeMethod RcStage01Build.Build -logFile <лог>`. Сборщик импортирует рельеф, включает `ETERNAL_GALAXY_LAN_ALPHA` и использует сцены ArrivalTitle, PlanetStart и NewEdenOrbitalVisualSliceV1. Файл результата скопирован как `EternalGalaxy-RC60-Integrated.apk`. [Сообщение сборщика](evidence/stage-05/unity-android-build.txt)
3. Проверить файл через `aapt dump badging` и `apksigner verify`. Установка выполнена в экземпляре BlueStacks 4 отдельным пакетом RC60. Для обновления этого пакета требуется APK, подписанный тем же ключом. Для отката сохранить предыдущий APK и отдельные тестовые данные до установки. Другой пакет Flight Test имеет собственные данные. Инструкция на случай серверного отката приведена в Stage 06.

APK оставлен локально. В GitHub опубликованы подпись и хеш, инструкции, фотографии и короткая запись из приложения.
