# Eternal Galaxy

Космическая 3D sandbox MMORPG. Игрок начинает в колонии Новая Эдем с личным помощником Эскином, выполняет задания и получает первый корабль.

Для скачивания сборок войдите в GitHub под аккаунтом с доступом к приватному репозиторию.

| Что проверить | Что скачать |
| --- | --- |
| Актуальный Alpha RC через интернет | [Игровой APK 0.2.27 (сборка 36) для Android ARM64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.27-alpha-rc-android/EternalGalaxy-AlphaRC-Funnel-0.2.27.apk) · [Предрелиз и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.27-alpha-rc-android) |
| Соединение телефона с сервером | [Android Connection Check 1.2](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-funnel-test/EternalGalaxy-Connection-Check-1.2.apk) · [Выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-funnel-test) |
| Alpha RC по локальной сети (комплект 0.2.22) | [Игровой APK 0.2.22 для Android ARM64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-0.2.22.apk) · [Сервер Windows x64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-Server-Win64.zip) · [Выпуск, Windows-клиент и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-alpha-rc-test) |

## Игра через интернет

В игровой APK 0.2.27 и Android Connection Check 1.2 встроен адрес `https://frezer.tail5de08d.ts.net`. Установите игровой APK, откройте игру через мобильную сеть и введите ник. В меню **Диалоги → Эскин** можно задать вопрос о заданиях и поручениях своими словами. Для исправленной выплаты за служебный пакет, покупки материалов по количеству и поручения о покупке чертежа требуется сервер из [комплекта 0.2.27](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.27-alpha-rc-android). [Проверить доступность сервера через Funnel](https://frezer.tail5de08d.ts.net/health)

**Результаты проверки сборки 0.2.22 от 18 декабря 2026 года.** Через публичный IPv4-узел Funnel на Windows прошли все 19 HTTP-проверок, включая регистрацию, создание персонажа, запросы игрового мира и повторный вход. При проверке заведомо недоступного адреса диагностика сформировала отчёт об ошибке DNS. Пользователь подтвердил, что сборка через Funnel заработала. [Успешный прогон](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-funnel-test/probe-available.txt) · [Отчёт при недоступности](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-funnel-test/probe-unavailable.txt)

## Полная проверка соединения на Android

1. Откройте **Android Connection Check 1.2** в той же сети, где возникла ошибка в игре.
2. Нажмите **«Полная проверка»**. Адрес Funnel уже заполнен, при необходимости его можно изменить. Один прогон проверяет DNS, TLS, регистрацию, игровые запросы и повторное подключение.
3. Даже при ошибке соединения приложение сформирует отчёт. Для автоматической публикации после прогона заранее укажите токен GitHub с разрешением Issues: write. Также можно скопировать отчёт или открыть заполненный черновик задачи GitHub.

[Инструкция и результаты проверки](https://github.com/i-strannik-i/eternal-galaxy/blob/93e3a3c0f1f9ad45a8969528f5c82d0cc357b745/docs/reports/ANDROID_CONNECTION_CHECK_FULL_2026-12-18.md)

## Игра по локальной сети

Распакуйте сервер Windows x64, запустите `Start-EternalGalaxy-Server.cmd` и подключите телефон к той же сети. Клиент проверит доверенный сервер. При первом входе выберите ник. Для одиночной игры доступна кнопка **«Играть офлайн»**. [Установка и перенос мира](docs/SERVER_INSTALL_RU.md#сервер-в-локальной-сети) · [Отчёт по Alpha RC 0.2.22](https://github.com/i-strannik-i/eternal-galaxy/blob/cdf83b8e0754960bf63ce63b353a7726208c3d78/docs/reports/ALPHA_RC_INTEGRATED_2026-12-17.md)

[LAN-альфа, отмеченная GitHub как Latest](https://github.com/i-strannik-i/eternal-galaxy/releases/latest) · [Предыдущий комплект Tunnel Test 0.2.21](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.21-tunnel-test)

## Документация и исходный код

- [Состояние выпусков и отчёты с кадрами](docs/PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md)
- [Дорожная карта Alpha RC](docs/01_PRODUCT/ROADMAP.md)
- [Проверка сборок на Android](docs/ALPHA_TEST.md)
- [Настройка домашнего тестового сервера](docs/SERVER_INSTALL_RU.md#сервер-через-https-туннель)
- [Наземный старт](docs/PLANET_START.md) и [правила Новой Эдем](docs/NEW_EDEN.md)
- [Исходный код опубликованной LAN-альфы](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/game-client-auto-connect)
