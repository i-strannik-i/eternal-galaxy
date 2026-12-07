# Eternal Galaxy

Космическая 3D sandbox MMORPG для Android. Игрок начинает на планете вместе с личным ИИ EGO и зарабатывает на первый корабль.

Проект на этапе визуальной основы и первого наземного сценария. [Проектный документ](docs/ETERNAL_GALAXY_PROJECT_RU.md) описывает концепт, архитектуру и открытые решения.

## Первая веха

Первый Android-билд начинается на Новой Эдем. [План наземного старта и входа](docs/PLANET_START.md)

## Совместная работа

Задачи и решения обсуждаем в GitHub Issues. Изменения вносим в отдельных ветках и предлагаем через pull requests в `main`.

## Запуск разработки

1. Установите [Unity Hub](https://unity.com/download) и [Unity 6000.0.77f1](https://unity.com/releases/editor/whats-new/6000.0.77f1). Добавьте Android Build Support, Android SDK & NDK Tools и OpenJDK.
2. Клонируйте репозиторий. В Unity Hub выберите **Add project from disk** и укажите папку репозитория.

[План разработки и критерии готовности](docs/ROADMAP.md)

### Наземный старт

Откройте Assets/Scenes/ArrivalTitle.unity, нажмите **Play** и выберите **Создать персонажа**. Введите имя, настройте 3D-облик, выберите предысторию и нажмите **Высадиться**. На ПК используйте WASD или стрелки, на Android — экранные стрелки.

Для APK выберите **File → Build Profiles → Android → Switch Platform**, затем **Eternal Galaxy → Build Android prototype**. Сборка появится в папке `Builds/Android/EternalGalaxy.apk`. В BlueStacks запустите экземпляр Android 11 и выберите **Install APK** в боковой панели. Если редактор запрашивает настройку **Active Input Handling**, выберите **Input Manager (Old)** или **Both**. Сцена уже добавлена в список сборки.

Для сборки из командной строки добавьте к запуску редактора `-batchmode -quit -projectPath "<папка проекта>" -buildTarget Android -executeMethod EternalGalaxy.PrototypeBuild.BuildAndroid`.

Проверка наземного старта: поговорите с Мирой, включите ретранслятор и вернитесь к ней. Затем найдите Льва у мастерской и выполните задание у заводи. Для взаимодействия используйте экранную кнопку или **E**.
