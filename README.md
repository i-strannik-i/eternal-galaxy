# Eternal Galaxy

Космическая 3D sandbox MMORPG для Android. Игрок начинает на планете вместе с личным ИИ EGO и зарабатывает на первый корабль.

Проект на этапе подготовки первого играбельного прототипа. [Проектный документ](docs/ETERNAL_GALAXY_PROJECT_RU.md) описывает концепт, архитектуру и открытые решения.

## Первая веха

Собрать Android-билд на Unity и C#, в котором игрок управляет кораблём с экрана, подлетает к маяку и сканирует его. Следующий шаг — связать первый полёт со стартовым заданием EGO и покупкой корабля.

## Совместная работа

Задачи и решения обсуждаем в GitHub Issues. Изменения вносим в отдельных ветках и предлагаем через pull requests в `main`.

## Запуск разработки

1. Установите [Unity Hub](https://unity.com/download) и [Unity 6000.0.77f1](https://unity.com/releases/editor/whats-new/6000.0.77f1). Добавьте Android Build Support, Android SDK & NDK Tools и OpenJDK.
2. Клонируйте репозиторий. В Unity Hub выберите **Add project from disk** и укажите папку репозитория.

[План разработки и критерии готовности](docs/ROADMAP.md)

### Первый полёт

Откройте `Assets/Scenes/FlightPrototype.unity` и нажмите **Play**. В редакторе используйте **WASD** или стрелки, **Space** для сканирования и **R** для нового вылета после успеха. На телефоне используйте кнопки на экране.

Для APK выберите **File → Build Profiles → Android → Switch Platform**, затем **Eternal Galaxy → Build Android prototype**. Сборка появится в папке `Builds/Android/EternalGalaxy.apk`. В BlueStacks запустите экземпляр Android 11 и выберите **Install APK** в боковой панели. Если редактор запрашивает настройку **Active Input Handling**, выберите **Input Manager (Old)** или **Both**. Сцена уже добавлена в список сборки.

Для сборки из командной строки добавьте к запуску редактора `-batchmode -quit -projectPath "<папка проекта>" -buildTarget Android -executeMethod EternalGalaxy.PrototypeBuild.BuildAndroid`.

Проверка полёта: сканирование издали даёт подсказку. В радиусе 12 м сканирование проходит при скорости до 4 м/с включительно. После успешного сканирования появляется кнопка нового вылета.
