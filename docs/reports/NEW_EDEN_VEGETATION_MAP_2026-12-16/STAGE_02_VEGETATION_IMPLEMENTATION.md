# Stage 02 — Перспективная растительность долины

16.12.2026 · ветка `codex/new-eden-vegetation-map-taskmap-2026-12-16`. База проекта `2b6cc9b4ae9eed1f356df58133d050258f28ed63`, вход этапа `098c39844eb9a03d406dc16eda368ebf0ac35d66`.

Лесные участки имеют три LOD с экранными порогами, плавным dithering на границах и тенями ближнего LOD. Трава и кусты разбиты на 16-метровые группы для отсечения по bounds и экранному размеру. Их положение, правила рассеивания и поверхность не изменились. Меши долины создаются при входе и живут вместе со сценой. Потоковое управление планетарными участками относится к следующему этапу.

## Изменённые файлы

- `Assets/Scripts/PlanetStart.Woodland.cs` — геометрия трёх уровней леса, общий атлас и LODGroup.
- `Assets/Scripts/PlanetStart.Landscape.cs` — группировка травы и кустов.
- `Assets/Resources/Colony/ValleyFoliage.shader`, `Assets/Resources/Colony/ColonySurface.shader` — dithering при изменении LOD.
- `Assets/Editor/World/HeliosSurveyPlayModeValidation.cs` — проверка трёх LOD, меньшей геометрии, теней, материалов и отдельных границ низкой растительности.
- Этот отчёт, кадры, дорожная карта, журнал состояния и task map.

## Проверка

Unity `6000.0.77f1`, Windows, D3D11, GTX 1660. Команда `Unity.exe -batchmode -force-d3d11 -projectPath <checkout> -executeMethod HeliosSurveyPlayModeValidation.RunEskinOffline -logFile <log>` с `EG_VALLEY_CAPTURE_DIR`. Код 0. Валидатор подтвердил 107 сечений русла, 62 лесных участка, 504 445 вершин ближнего LOD суммарно по сцене, а также уменьшение индексов в каждом последующем LOD. Это объём геометрии, активной при генерации сцены, без оценки видимого кадра.

Ракурсы 1440 × 810 из текущей сцены: [прибытие](evidence/stage-02/01-arrival.jpg), [берег](evidence/stage-02/02-riverbank.jpg), [вид с воздуха](evidence/stage-02/03-aerial.jpg), [дождь](evidence/stage-02/04-rain.jpg). Stage 00 сохранил кадры планетарного режима. Парного захвата этих ракурсов долины до изменения нет.

| Критерий | Статус |
| --- | --- |
| Три уровня леса, общие материалы, границы кластеров и тени | PASS в Unity Play Mode. |
| Непрерывность при движении и отсечение рельефом | PARTIAL. Unity отсекает за фрустумом и по размеру. Специальный ранний отсев за рельефом ещё открыт. |
| Android, FPS, draw calls и видимые треугольники | NOT TESTED. |

Коммит этапа определяется через `git log -1 --format=%H -- docs/reports/NEW_EDEN_VEGETATION_MAP_2026-12-16/STAGE_02_VEGETATION_IMPLEMENTATION.md`. Следующий этап — планетарные кластеры и упреждение по курсу.
