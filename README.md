# Eternal Galaxy

Космическая 3D sandbox MMORPG. Игрок начинает в колонии Новая Эдем с личным помощником Эскином, выполняет задания и получает первый корабль.

Для скачивания сборок войдите в GitHub под аккаунтом с доступом к приватному репозиторию.

| Что проверить | Что скачать |
| --- | --- |
| Полный Alpha RC через интернет | [Игровой APK 0.2.22 для Android ARM64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-internet-test/EternalGalaxy-AlphaRC-Internet-0.2.22.apk) · [Выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-internet-test) |
| Соединение телефона с сервером | [Android Connection Check 1.1](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v1.1-android-connection-check/EternalGalaxy-Connection-Check-1.1.apk) · [Выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v1.1-android-connection-check) |
| Полный Alpha RC по локальной сети | [Игровой APK 0.2.22 для Android ARM64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-0.2.22.apk) · [Сервер Windows x64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-Server-Win64.zip) · [Выпуск, Windows-клиент и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-alpha-rc-test) |

## Игра через интернет

Адрес, встроенный в игровой APK 0.2.22, — `https://salvation-beginning-mil-discovery.trycloudflare.com`. Это временный Cloudflare Quick Tunnel. Установите APK, откройте игру через мобильную сеть и введите ник. Интернет-сборка устанавливается отдельно. [Проверить доступность сервера](https://salvation-beginning-mil-discovery.trycloudflare.com/health)

**Статус проверки на 18 декабря 2026 года.** Через этот адрес с ПК прошли проверка доступности, регистрация и запрос списка персонажей. Последний отчёт с Android через мобильную сеть зафиксировал таймаут при регистрации.

**Адрес Tailscale Funnel для Android Connection Check 1.1** — `https://frezer.tail5de08d.ts.net`. Через публичный IPv4-узел Funnel на Windows прошли все 19 HTTP-проверок, включая регистрацию, создание персонажа, запросы игрового мира и повторный вход. Проверка через мобильную сеть на физическом Android ещё впереди. [Доступность сервера через Funnel](https://frezer.tail5de08d.ts.net/health)

## Полная проверка соединения на Android

1. Откройте **Android Connection Check 1.1** в той же сети, где возникла ошибка в игре.
2. Укажите адрес проверяемого сервера и нажмите **«Полная проверка»**. Один прогон проверяет DNS, TLS, регистрацию, игровые запросы и повторное подключение.
3. Опубликуйте отчёт через приложение или откройте из него заполненный черновик задачи GitHub. Для автоматической публикации приложение запрашивает токен с разрешением на запись в Issues.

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
