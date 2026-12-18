# Eternal Galaxy

Космическая 3D sandbox MMORPG. Игрок начинает в колонии Новая Эдем с личным помощником Эскином, выполняет задания и получает первый корабль.

## Внешний доступ к домашнему серверу

**Внешний HTTPS-адрес домашнего тестового сервера** — [проверить доступность](https://salvation-beginning-mil-discovery.trycloudflare.com/health).

`https://salvation-beginning-mil-discovery.trycloudflare.com`

- [Полный игровой APK для теста через интернет · Android ARM64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-internet-test/EternalGalaxy-AlphaRC-Internet-0.2.22.apk)
- [Предварительный выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-internet-test)

Адрес уже встроен в APK. Установите приложение, откройте игру через мобильный интернет и введите игровой ник. Эта сборка устанавливается отдельно. Адрес действует, пока работает текущий Quick Tunnel. Для постоянного адреса используется именованный туннель на домене. [Настройка домашнего тестового сервера](docs/SERVER_INSTALL_RU.md#сервер-через-https-туннель)

Если игра показывает «Сервер входа недоступен», установите [APK полной проверки соединения 1.1](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v1.1-android-connection-check/EternalGalaxy-Connection-Check-1.1.apk) и нажмите **«Полная проверка»** в той же сети. Один прогон проверит сеть, вход, игровой мир, запросы Эскина и повторное подключение. [Инструкция и результаты](https://github.com/i-strannik-i/eternal-galaxy/blob/93e3a3c0f1f9ad45a8969528f5c82d0cc357b745/docs/reports/ANDROID_CONNECTION_CHECK_FULL_2026-12-18.md)

## Игровой Alpha RC 0.2.22 для локальной сети

Этот выпуск предназначен для локальной сети. Публичный стенд для проверки полного клиента описан выше.

- [Полный игровой клиент Alpha RC 0.2.22 для Android ARM64 · APK](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-0.2.22.apk)
- [Сервер Alpha RC 0.2.22 для Windows x64 · ZIP](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.22-alpha-rc-test/EternalGalaxy-AlphaRC-Server-Win64.zip)
- [Выпуск, Windows-клиент и контрольные суммы](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.22-alpha-rc-test)
- [Инструкция и результаты проверки игры](https://github.com/i-strannik-i/eternal-galaxy/blob/cdf83b8e0754960bf63ce63b353a7726208c3d78/docs/reports/ALPHA_RC_INTEGRATED_2026-12-17.md)

В этой сборке доступны онлайн- и офлайн-вход, Новая Эдем, Эскин, рынок, верфь, полёты и грузовые рейсы. Для скачивания нужен доступ к приватному репозиторию на GitHub.

## Скачать последнюю альфу

Для игры по локальной сети скачайте APK и ZIP из одного выпуска. Распакуйте сервер на Windows x64, запустите «Start-EternalGalaxy-Server.cmd» и подключите телефон к той же сети. Клиент автоматически проверит доверенный сервер. При первом входе выберите ник. Для одиночной игры доступна кнопка **«Играть офлайн»**.

- [Игровой клиент для Android · APK](https://github.com/i-strannik-i/eternal-galaxy/releases/latest/download/EternalGalaxy-Android.apk)
- [Игровой сервер для Windows x64 · ZIP](https://github.com/i-strannik-i/eternal-galaxy/releases/latest/download/EternalGalaxy-Server-Win64.zip)
- [Последний выпуск и контрольные суммы](https://github.com/i-strannik-i/eternal-galaxy/releases/latest)
- [Установка и перенос мира в локальной сети](docs/SERVER_INSTALL_RU.md#сервер-в-локальной-сети)

Для скачивания войдите в GitHub под аккаунтом с доступом к приватному репозиторию.

## Для теста сервера через HTTPS-туннель

**Tunnel Test 0.2.21** — отдельное приложение для Android ARM64. Оно подключается к тестовому Windows-серверу по публичному HTTPS-адресу. На главном экране откройте **«Указать HTTPS-сервер»**, введите адрес работающего туннеля и нажмите **«Подключиться»**.

- [APK для проверки подключения через HTTPS-туннель](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.21-tunnel-test/EternalGalaxy-TunnelTest-0.2.21.apk)
- [Тестовый сервер для Windows x64 · ZIP](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.21-tunnel-test/EternalGalaxy-Alpha-Server-win-x64.zip)
- [Предварительный выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.21-tunnel-test)
- [Запуск домашнего сервера и проверка туннеля](docs/SERVER_INSTALL_RU.md#сервер-через-https-туннель)

## Документация и исходный код

- [Состояние выпусков и отчёты с кадрами](docs/PROJECT_MANAGEMENT/PROJECT_DEVELOPMENT_STATE.md)
- [Дорожная карта Alpha RC](docs/01_PRODUCT/ROADMAP.md)
- [Проверка сборок на Android](docs/ALPHA_TEST.md)
- [Наземный старт](docs/PLANET_START.md) и [правила Новой Эдем](docs/NEW_EDEN.md)
- [Ветка исходного кода опубликованной LAN-альфы](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/game-client-auto-connect)
