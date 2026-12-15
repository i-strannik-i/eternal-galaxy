# Отчёт о компиляции Unity 1.0

**Назначение** — зафиксировать проверку runtime и Editor C#.
**Дата** — 2026-12-10. **Статус** — `PASS` для локальной Editor и Windows компиляции.
**Связанные документы** — [аудит Unity](UNITY_PROJECT_AUDIT_1_0.md), [итог проверки](UNITY_VALIDATION_FINAL_REPORT_1_0.md).

Внешняя компиляция Roslyn C# 9 с .NET Standard 2.1 и установленными DLL Unity `6000.6.12f1` проверяет типы, имена и вызовы API в двух отдельных сборках `Assets/Scripts` и `Assets/Editor`. Первый проход выявил CS0649 для поля `heading`, которое всегда оставалось нулём, и CS0618 для overload `PlayerSettings.SetScriptingBackend(BuildTargetGroup, …)`. Ориентация транспорта прямо использует прежнее направление на север, а Android-конфигурация использует `NamedBuildTarget.Android`. Поиск источника света переведён с `FindObjectOfType` на `FindAnyObjectByType`. Параметры Android по коду — ARM64, IL2CPP, SDK ≥ 26, версия `0.1.0`, ID `com.eternalgalaxy.neweden.offline`.

Повторная компиляция обеих сборок через Roslyn с `-warnaserror` прошла. В отдельных локальных копиях Editor `6000.6.12f1` и закреплённый `6000.0.77f1` скомпилировали проект, создали Windows x64 Player и выполнили проверки Edit Mode. В протоколе `6000.0.77f1` отсутствуют диагностики компилятора C# с ошибками и предупреждениями.

Компиляция в закреплённом Editor также проверяется двумя workflow сборки. Локальная команда проверяет сцены и импорт после успешной компиляции.

```powershell
unity run . --editor-version 6000.0.77f1 --log-file Logs/unity-validation.log -- -executeMethod EternalGalaxy.Editor.World.UnityValidation.Validate
```

Команда создаёт или обновляет ресурс DEM в `Assets/Resources/World`. Команда `EternalGalaxy.Editor.World.UnityValidation.BuildWindows` собирает Windows x64 Player и выполняет проверки Editor. Android использует `EternalGalaxy.Editor.NewEdenAndroidBuild.Build`.
