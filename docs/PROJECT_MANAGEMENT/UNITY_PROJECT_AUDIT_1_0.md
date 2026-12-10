# Аудит Unity-проекта 1.0

**Назначение** — проверить целостность проекта и исходную конфигурацию сборки.
**Дата** — 2026-12-10. **Статус** — `PARTIAL`. **База** — `72b21da858f98a835da1199496bbbc8ff6a48c4a`.
**Связанные документы** — [решения проекта](../../DECISIONS.md), [аудит интеграции](INTEGRATION_AUDIT_1_0.md), [итог проверки](UNITY_VALIDATION_FINAL_REPORT_1_0.md).

| Область | Результат |
| --- | --- |
| Версия | `ProjectVersion.txt` закрепляет `6000.0.77f1` (`88f89d0d8b31`). `unity editors --installed` обнаружил только `6000.6.12f1`. Попытка `unity run` с закреплённой версией завершилась до открытия проекта. |
| Пакеты и сборки C# | Manifest объявляет шесть встроенных модулей Unity `1.0.0`. В `Assets` отсутствуют `.asmdef`, runtime и Editor используют стандартные сборки Unity. В дереве отсутствует lockfile пакетов. |
| Ресурсы и GUID | Статическая сверка `.meta` и ссылок в пяти сценах обнаружила три исторических Missing Script и две папки без `.meta`. Добавлены `Assets/Data.meta` и `Assets/Data/World.meta`. Восстановление FlightPrototype вернуло исходный GUID. |
| Графика и ввод | Preview создаёт Built-in материалы через `Standard` с резервным `Unlit/Color`. Код использует классические `Input` и IMGUI. В Git отслеживаются только `ProjectVersion.txt` и `EditorBuildSettings.asset`. Фактические настройки графики и ввода, инициализируемые Unity, требуют проверки в Editor и Player. |
| Сборки | В постоянном списке сборки включена кандидатная офлайн-сцена. Android build method выбирает её явно. Windows validation build начинает с базовой preview и включает отдельную кандидатную сцену и FlightPrototype. |

Воспроизводимые результаты Editor, сборок и запуска приведены в [итоговой матрице](UNITY_VALIDATION_FINAL_REPORT_1_0.md).
