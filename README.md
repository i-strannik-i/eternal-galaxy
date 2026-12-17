# Eternal Galaxy

Космическая 3D sandbox MMORPG. Игрок начинает в колонии Новая Эдем с личным помощником Эскином, выполняет задания и получает первый корабль.

## Скачать последнюю альфу

- [Игровой клиент для Android · APK](https://github.com/i-strannik-i/eternal-galaxy/releases/latest/download/EternalGalaxy-Android.apk)
- [Игровой сервер для Windows x64 · ZIP](https://github.com/i-strannik-i/eternal-galaxy/releases/latest/download/EternalGalaxy-Server-Win64.zip)
- [Последний релиз, описание и контрольные суммы](https://github.com/i-strannik-i/eternal-galaxy/releases/latest)

Для скачивания войдите в GitHub под аккаунтом с доступом к приватному репозиторию. Ссылки ведут на текущий выпуск Latest. При публикации следующей сборки оставляйте имена файлов `EternalGalaxy-Android.apk` и `EternalGalaxy-Server-Win64.zip` и отмечайте комплект как Latest.

## Для теста сервера через HTTPS-туннель

**Tunnel Test 0.2.21** — отдельная тестовая сборка Android ARM64 для проверки подключения к домашнему серверу Alpha через публичный HTTPS-адрес. В игре выберите **«Указать HTTPS-сервер»** и введите адрес своего тестового туннеля. Для входа нужен работающий сервер Alpha.

- [APK для теста сервера](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.21-tunnel-test/EternalGalaxy-TunnelTest-0.2.21.apk)
- [Тестовый сервер для Windows x64](https://github.com/i-strannik-i/eternal-galaxy/releases/download/v0.2.21-tunnel-test/EternalGalaxy-Alpha-Server-win-x64.zip)
- [Предварительный выпуск и SHA-256](https://github.com/i-strannik-i/eternal-galaxy/releases/tag/v0.2.21-tunnel-test)
- [Подготовка домашнего стенда и HTTPS-туннеля](https://github.com/i-strannik-i/eternal-galaxy/blob/7613f0795a1cc68623816e4f97fbe7b2d03cc941/docs/04_TECHNICAL/HOME_ALPHA_HTTPS_TUNNEL.md)

## Быстрый запуск

1. Распакуйте серверный ZIP в отдельную папку на ПК с Windows x64.
2. Запустите `Start-EternalGalaxy-Server.cmd`. Если появится выбор сети, укажите Wi-Fi или Ethernet, через который телефон доступен в локальной сети. Оставьте окно сервера открытым.
3. Подключите телефон к этой сети, установите APK и откройте игру. Клиент автоматически проверит доверенный сервер. При первом входе выберите игровой ник. Сохранённый ник клиент использует при следующих запусках.
4. Для одиночной игры выберите «Играть офлайн». Локальный персонаж и прогресс стартовых заданий сохраняются на устройстве.

[Подробная установка, сетевые порты, резервная копия и перенос сервера](docs/SERVER_INSTALL_RU.md)

## Что входит в альфу

- Стартовая колония, задания, диалоги и навигатор Эскина.
- Учебный и свободный полёт «Керна», перелёты к поселениям, посадка на площадках и орбитальный подход к «Меридиану».
- Серверный учёт персонажей, кредита, ресурсов и грузовых рейсов.
- Автоподключение к серверу, доверие к которому задано при сборке APK. Для другого мира нужна его конфигурация доверия. Порядок переноса существующего мира описан в инструкции по серверу.

## Документация и исходный код

- [Состояние клиента и результаты проверок](https://github.com/i-strannik-i/eternal-galaxy/blob/codex/game-client-auto-connect/docs/reports/GAME_CLIENT_AUTO_CONNECT_2026-12-16/REPORT.md)
- [Дорожная карта](docs/ROADMAP.md)
- [Наземный старт](docs/PLANET_START.md)
- [Правила Новой Эдем](docs/NEW_EDEN.md)
- [Ветка исходного кода клиента и сервера](https://github.com/i-strannik-i/eternal-galaxy/tree/codex/game-client-auto-connect)
