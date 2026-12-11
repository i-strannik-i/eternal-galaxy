# NEW EDEN — Global Macro Relief Preview 0.1

**Статус:** VERIFIED в Unity Editor 6000.0.77f1 · 2026-12-11

**Branch:** `feature/new-eden-global-macro-relief-preview-0-1`  
**Base:** integration `11f31edb706f27e01f460fdd9008d75b41007b4d`  
**Implementation commit:** `40b0332fbefb75ce25b73e395d1517b577dec2fc`

## Purpose

Provide a separate orbital view of the existing 1-degree elevation/bathymetry dataset. This is a diagnostic preview of regional-scale relief, not a final planetary surface and not a gameplay scene.

## Scene

`Assets/Scenes/NewEdenPlanetMacroReliefPreview.unity`

The scene contains:
- `NewEdenPlanetMacroTerrainPreview`, which builds the global sphere from the imported 1-degree DEM/hydrology asset;
- a dedicated orbital camera and directional light;
- no topology-mask renderer, transport test, cities, roads, settlements, or gameplay systems.

The preview reads only `World/NewEdenTerrainGrid_1deg_0_1`. It does not read or merge either 0.5-degree topology mask. The known classification differences (858 cells against the base mask and 1,062 against the Group 5 relocation candidate) are intentionally left unresolved and must not be hidden by this preview.

## Required Editor preparation

1. Open the Unity project on this branch.
2. Run **Eternal Galaxy → World → Import New Eden 1° terrain grid**.
3. Confirm that Unity creates `Assets/Resources/World/NewEdenTerrainGrid_1deg_0_1.asset`.
4. Open `NewEdenPlanetMacroReliefPreview.unity` and enter Play Mode.

The imported ScriptableObject is generated locally by the existing importer and is not committed as a generated binary asset.

## Visual scale and interpretation

- Grid: 360 × 180 cells, 1-degree spacing.
- Sphere radius: 100 preview units.
- Default vertical scale: 0.001 preview units per source metre. This is a visual exaggeration/control, not a physical unit conversion.
- Land elevations and ocean/inland-water depths displace the spherical mesh radially.
- The 1-degree grid cannot show local mountain shapes, river valleys, shore detail, roads, or construction sites.
- The DEM is a hand-authored procedural macro dataset, not measured planetary survey data and not approved final geography.

## Geographic authority

The conceptual physical layout 0.2 remains the approved qualitative reference. Coordinate geometry 0.3 and the DEM are project design data; the 0.5-degree partition and relocation mask remain candidates. This preview does not approve, reconcile, or rewrite any of those sources. No coordinates, elevations, depths, coastlines, or settlement locations are changed here.

## Verification boundary

- Штатный импортёр обработал все 64 800 ячеек. Сцена открылась без Missing Script и построила семь мешей в Play Mode.
- Unity ожидает сериализованный прямоугольник камеры версии 2. После исправления viewport занимает весь кадр.
- Полярные ячейки строятся одним треугольником, вершины каждой полярной точки совпадают. Радиус самой точки вычисляется по среднему значению соседнего пояса исходных ячеек. У ±180° координаты вершин совпадают, а UV сохраняют обе границы текстурной развёртки.
- У мешей 258 480 вершин и 128 880 треугольников. После объединения совпадающих позиций для проверки нет открытых рёбер, вырожденных граней или инвертированных нормалей. Радиус поверхности — 94,800–102,875 условной единицы.
- Сохранены ракурсы с орбиты, со среднего и с близкого расстояния. Ступенчатые границы классов и полосы освещения у полюса видны при приближении. Вертикальный масштаб визуализации остался 0,001.

Android, производительность на устройстве и геодезическая приёмка остаются отдельными проверками. Сцена макрорельефа существует отдельно от Android Planet Test.
