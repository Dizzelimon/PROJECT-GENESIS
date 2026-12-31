# PROJECT GENESIS 0.3.0 — Art Direction, Графика и Верификация (`Art03`)

## 1. Обзор и визуальная цель

Графический проход `Art03` переводит визуальный слой PROJECT GENESIS к единому художественному стилю живой воксельной миниатюры по эталонам `01-Morning.png` (утренняя панорама долины) и `02-Evening.png` (вечерний синий час после дождя крупным планом), сохраняя чистое ядро `Genesis.Core` (C# 9, без ссылок на `UnityEngine`), детерминизм (`Dice.Hash` без расхода `World.Roll`), офлайн-режим, русскую локализацию и URP.

Эталонные PNG используются исключительно как художественный ориентир и **не включены** в игровой каталог `Assets/` в качестве фона, текстуры или доказательства запуска. Полноразмерные референсы, образцы материалов и сравнения собраны отдельно в архиве **`Genesis-Art03-Reference-Pack.zip`** (вне `Assets/`).

---

## 2. Пакет референсов и учёт (`Genesis-Art03-Reference-Pack.zip`)

Отдельный архив расположен вне дерева проекта: `Genesis-Art03-Reference-Pack.zip` (содержит папки `Style/`, `References/`, `Materials/`, `Comparisons/` и таблицу `ASSET-TRACKER.csv`).

| Группа | Референсы (инструмент) | Реализация в проекте | Статус в игре / предпросмотре |
| --- | --- | --- | --- |
| 01. Мельница | `01-Mill-Proposal-A/B/C.png` (Nano Banana; выбран **A**), `01-Mill-Selected-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Assets/Core/Geometry/Art03Showcase.cs` (`Models.Watermill`, `WatermillWheel`, `WatermillWaterfall`) | Тестовый предпросмотр (`-art03Showcase`), готово для A/B |
| 02. Жилой квартал | `02-Residential-Proposal-A/B.png` (Nano Banana; выбран **A**), `02-Residential-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Assets/Core/Geometry/Architecture.cs` (`Models.Cottage` — 3 архетипа: изба с соломой, фахверк с черепицей, каменный дом с медью) | В живом мире (`Structure.Home`) |
| 03. Общественные здания | `03-Civic-Proposal-A/B.png` (Nano Banana; выбран **A**), `03-Civic-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Architecture.cs` (`Depot`, `Stores`, `Site`, `Hearth`, `Well`), `Art03Showcase.cs` (`CommunityHall`, `MarketStall`, `Workshop`) | `Depot/Site/Hearth/Well` в живом мире; `CommunityHall/MarketStall/Workshop` в предпросмотре |
| 04. Мост и берег | `04-Bridge-Waterfront-Sheet.png` (Nano Banana dual-ref) | `Art03Showcase.cs` (`ArchedBridge`, `WaterfrontEmbankment`, `QuayAndBoat`), `Voxels.cs` (`Road`, `WetStone`, `flow`) | Брусчатка, берега, река в живом мире; мост/причал/лодка в предпросмотре |
| 05. Люди и портреты | `05-Villager-Study-Sheet.png`, `05-People-Portraits-Sheet.png` (Nano Banana dual-ref) | `Assets/Core/Geometry/Figures.cs`, `Assets/View/Inhabitants.cs`, `Assets/View/Art03/Art03Portraits.cs` | В живом мире (3D модели и 48×48 портреты 1-к-1) |
| 06. Быт и труд | `06-Props-Labor-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Figures.cs` (5 инструментов + 3 груза), `Models.cs` (`Hearth`, `Well`, `Field`), `Architecture.cs` (`Stores`), `Art03Showcase.cs` (`Cart`, `Props`) | Инструменты, снопы, поля, склады, очаг и колодец в живом мире; телега/пропы в предпросмотре |
| 07. Животные | `07-Animals-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Figures.cs` (`AnimalLayout`, `Fur`, `Muzzle`, `Hoof` — 5 видов: `Sheep`, `Deer`, `Boar`, `Hare`, `Fox`), `Inhabitants.cs` | В живом мире |
| 08. Ландшафт | `08-Landscape-Sheet.png` (Python 3D Voxel Studio 2400×1350) | `Assets/Core/Voxels.cs` (`LandMesh` corner AO + flow), `Assets/Core/Geometry/Art03Foliage.cs` (ель, дуб, яблоня, берёза, акация, пальма, камыш, цветы, камни, руда) | В живом мире (16 биомов, LOD near/far) |
| 09. Материалы | `Materials/09-Materials-Ref-Sheet.png`, `ref_01..12_*.png`, `00..04_*.png` | `Assets/View/Art03/Art03MaterialAtlas.cs`, `Assets/Resources/Art03/Materials/MaterialSpec.txt`, `Clay.shader`, `Stream.shader` | На всех мешах мира и предпросмотра |
| 10. Символика и UI | `10-Branding-UI-Sheet.png`, `10-Sunrise-Emblem.png`, `10-Wordmark-Genesis.png`, `10-Cyrillic-Glyph-Sheet.png` | `Assets/Resources/Art03/Branding/` (`BuildBrandingAssets.py`, `SunriseEmblem.svg`, `GlyphTable.txt`, `Kerning.txt`, `AccentFontSpec.json`), `Art03Branding.cs`, `Art03Chrome.cs`, `Interface.cs`, `Cards.cs`, `Inscription.cs` | В живом мире (Меню, HUD, карточки, F9+C); `EventBanner/Heraldry/TownMap` строго в предпросмотре |

---

## 3. Техническая спецификация материалов, шейдеров и геометрии

### 3.1 Контракт вершин (`Assets/Core/Voxels.cs` -> `Assets/View/WorldView.cs`)
- Структура `Vertex` сохранена компактной — **20 байт** (`float x, y, z; int rgb; byte surface; byte ao; byte mat; byte flow;`) с полностью обратной совместимостью конструктора `new Vertex(x, y, z, color, surface = 0)`.
- `Geometry.Upload` передаёт `uv0` (`TEXCOORD0`): `x = ao` (`0..1`, с автоматическим разворотом диагонали квада при `ao0 + ao2 < ao1 + ao3` для устранения анизотропии), `y = mat` (`0..15`), `z/w = flow/grain` (`-1..+1`).
- **Поверхности (`surface` в `v.tint.a`):** `0=Default, 1=Soil, 2=Leaves, 3=Blade, 4=Pane, 5=Flame, 6=Evergreen, 7=Crop, 8=Dry, 9=Road, 10=Banner, 11=WetStone, 12=Lantern`.
- **Материалы (`mat` в `uv0.y`):** `0=Default, 1=Plaster, 2=Wood, 3=Timber, 4=Stone, 5=Tile, 6=Copper, 7=Straw, 8=Fabric, 9=Soil, 10=Cobble, 11=Bark, 12=Foliage, 13=Skin, 14=Metal, 15=Glass`.

### 3.2 Процедурный атлас материалов (`Art03MaterialAtlas.cs`)
- Два GPU `Texture2DArray` размером `256×256×16` с полной цепочкой mip-уровней (`FilterMode.Trilinear`, `TextureWrapMode.Repeat`, `anisoLevel = 8`, ~11,2 МБ VRAM, освобождаются в `WorldView.Dispose()`):
  - `_Art03Albedo` (`RGBA32`, **sRGB**): 0,5×-масштабированный линейный множитель фактуры (в шейдере `×2`), сохраняющий средний цвет вершин.
  - `_Art03Mask` (`RGBA32`, **Linear**): `R` = Smoothness, `G` = Metallic (медь: патина `0.10` / открытые грани `0.86`; кованый металл `0.78–0.92`), `B` = Micro-Height / Cavity Relief, `A` = Puddle / Wetness Basin.
- **Проверка швов и mip-bleed:** `Texture2DArray` исключает перетекание соседних ячеек полностью — **0.00 RMSE на Mip 0–5** (против `2.41 RMSE` на Mip 5 для 16px padded-атласа и `30.2–34.9 RMSE` без отступа). Текстурирование в `Clay.shader` использует объектно-пространственный трипланар с шагами `0.5 / 1.0 / 2.0` (делители `Atlas.Size = 24`), что исключает швы на границах чанков и плавание текстур на подвижных мешах и при сдвиге `origin`.

### 3.3 Шейдеры (`Clay.shader`, `Stream.shader`) и освещение (`Art03Lighting.cs`, `Atmosphere.cs`)
- **`Genesis/Clay` (`Clay.shader`, `#pragma target 3.5`, URP 17.3/17.6, `ShadowCaster` + `DepthOnly` + `#pragma multi_compile_instancing`):**
  - Разделённый прямой солнечный свет с каскадными тенями, полусферическое заполнение неба + тёплый отражённый свет от земли, цветное вершинное угловое AO и микрорельеф.
  - Динамическая влажность и лужи на дорогах (`Road=9`, `MatCobble=10`, `WetStone=11`) с Френелевским отражением неба, капельной рябью и золотистыми бликами от **до 16 точечных источников** (`_Pools[16]`, `_PoolColors[16]`) с мягким Reinhard soft-knee и peak-channel ограничением яркости против пересвета штукатурки.
  - Снег на верхних гранях (`_Season.w` + `_Weather.y`), сезонные палитры, единая фаза ветра (`_WindDir`, `_Motion`) для травы, крон, посевов, флагов и дыма, высотный долинный туман + дальняя воздушная перспектива.
  - **Без пересборки чанков при смене часа**; все глобальные параметры обновляются через шейдерные константы.
- **`Genesis/Water` (`Stream.shader`):** мелководная бирюза с каустикой -> глубокий сине-зелёный/индиго, двухфазная рябь по направлению течения (`uv0.zw`, без швов чанков), аналитическое Френелевское отражение неба, солнца и 16 фонарей (без дополнительной камеры отражения), рябь от капель дождя, береговая пена с плавным затуханием на дальности и пена вертикальных водопадов (`abs(normal.y) < 0.5`).
- **Тени (`Art03Lighting.cs`):** квантованная с гистерезисом подстройка `shadowDistance`, числа каскадов (`Q1=2`, `Q2=4`) и `shadowDepthBias`/`shadowNormalBias` под высоту камеры — без мерцания, полос и зависания теней под ногами.

### 3.4 Фирменный стиль и кириллический интерфейс (`Assets/Resources/Art03/Branding/`, `Art03Branding.cs`, `Art03Portraits.cs`, `Art03Chrome.cs`)
- Оригинальный ступенчатый золотой знак восхода (`SunriseEmblem.svg`) и акцентное начертание с клиновидными засечками: **152 явных глифа** (`GlyphTable.txt`: полная русская кириллица `А-Я`, `а-я`, различимые `Ё`, `Й`, `Д`, `Ж`, `Л`, `Ц`, `Щ`, латиница `A-Z/a-z`, табличные цифры `0-9`, пунктуация), 74 пары кернинга (`Kerning.txt`), спецификация `AccentFontSpec.json` и скрипт пересборки `BuildBrandingAssets.py`. Без подмены кириллицы латиницей.
- Процедурные воксельные портреты `48×48` (`Art03Portraits.cs`), вычисляемые из того же профиля внешности (`Models.Look`, `IsFemale`, `Stage`, `Skin`, `Locks`, `Coat`, `Shirt`, `Apron`, `HairStyle`, `HasBeard`, `HeadgearKind`, `ScarfColor`, `Hat`), что и 3D-модель жителя.

---

## 4. Итерация качества: Pass 1 -> Pass 2

По результатам визуального осмотра первых снимков Unity (Pass 1) исправлены и повторно сняты следующие расхождения (`Comparisons/Compare-Pass1-vs-Pass2-Fixes.png`):
1. **Светящиеся фонари (геометрия):** в `Art03Showcase.cs` и `Architecture.cs` сплошной корпус заменён открытой кованой клеткой с выступающим янтарным стеклом (`Voxels.Lantern`, `MatGlass`) на мельнице, всех 4 опорах моста, амбаре и домах.
2. **Вечерняя штукатурка и отражения в реке (шейдеры):** в `Clay.shader` добавлен раздельный Reinhard soft-knee и peak-channel shoulder для пулов света (убран пересвет стен в жёлтый `#FFFF99`), в `Stream.shader` сбалансирована яркость отражений (глубокий индиго + золотистые блики) и добавлено дальнее затухание пены.
3. **Композиция Vertical Slice и крыши (геометрия):** героиня со снопом перенесена на открытую мокрую брусчатку и развёрнута в 3/4 к камере; укорочен выступавший конёк вальмовой крыши, избе задан чистый щипцовый свес, состыкованы перила моста.
4. **Интерфейс (UI):** исправлены обрезка и перекрытие кнопок `Приблизить` / `Отпустить` / `К дому`, добавлен динамический перенос длинных русских прозвищ и 6-значных чисел ресурсов, повышена контрастность подписей и подсказок, исправлена обрезка верхнего заголовка в `UI Preview`.

---

## 5. Верификация и замеры производительности

### 5.1 Автономные проверки (.NET SDK 8.0.318)
- `dotnet run -c Release --project Checks` — **PASS** (1 525 чанков, GC 5,2 / 10,2 МиБ, 30 seed, экономика, replay, скорости).
- `dotnet run -c Release --project VisualChecks` — **PASS** (seed 7841, 3559, −721: габариты `|x|,|z| <= 2.5`, чистый дверной проём, полный цикл доставки зерна).
- `dotnet run -c Release --project ArtChecks -- --strict-art03` — **PASS** (`failures=0, pending=0`: 20-байтный `Vertex`, 732 стыка AO с 0 расхождений, 105 стыков воды с 0 ошибок, 12/12 Showcase моделей, 152/152 глифа кириллицы, 124 уникальных GUID).

### 5.2 Фактическое железо и замеры Windows x64 Player
- **Стенд (целевой ноутбук):** Acer Nitro 5 AN515-57, Windows 11 x64, Intel Core i5-11400H (6C/12T), 15,8 ГБ ОЗУ, **NVIDIA GeForce RTX 3070 Laptop GPU** (8018 МБ VRAM, Direct3D 12, драйвер `32.0.16.2147`).
- **Редактор прогона `Art03` Pass 2:** Unity `6000.6.12f1` / URP `17.6.0` на изолированной копии `D:\Genesis-Art03-Verify` (в репозитории версии сохранены нетронутыми: Unity `6000.3.31f1`, URP `17.3.0`; отдельная проверка на `6000.3.31f1` выполняется на этапе `0.4.1`).
- **Ошибки шейдеров / консоли / розовые материалы:** `0` ошибок компиляции шейдеров (`EditorShaderAudit.txt`), `0` исключений в `Player.log`, `0` розовых пикселей по всем 122+ PNG (1920×1080, 1366×768, 2560×1440 offscreen, масштабы UI `0.85..1.12`).
- **Функциональные проверки:** ray-pick `#21` на `4.2u`, `18u` и `44u` (до/после LOD) — PASS; дальний полёт и возврат — PASS; смена миров `3559` и `−721` с освобождением материалов без утечек (`294.4 -> 295.5 МБ`) — PASS.

#### Замеры без ограничителя FPS (прогрев 6–10 с, 1920×1080, Linear, D3D12)

| Сценарий (профиль / радиус / скорость) | Время замера | Средний FPS | p50, мс | p95, мс | p99, мс | CPU p50 / p95, мс | Память (пик), МБ | Чанков | Видимых мешей | Draw Calls / SetPass | Треугольники |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| **Высокий (Q2), r=5, x1 (основной 60 с)** | **60,0 с** | **200,5** | **4,50** | **9,21** | **14,95** | 4,53 / 9,02 | 279,0 (285,3) | 121 | 170,8 | 703,9 / 416,5 | 1 161 755 |
| Низкий (Q0), r=3, x1 | 18,0 с | 352,5 | 2,20 | 5,48 | 6,39 | 2,36 / 5,20 | 279,8 (285,3) | 49 | 146,6 | 545,1 / 469,7 | 220 224 |
| Средний (Q1), r=4, x1 | 18,0 с | 300,2 | 2,56 | 6,26 | 7,61 | 2,69 / 5,99 | 276,0 (285,0) | 81 | 164,9 | 629,8 / 425,7 | 703 226 |
| Высокий (Q2), r=3, x1 | 18,0 с | 290,2 | 2,66 | 6,36 | 7,64 | 2,76 / 6,15 | 274,0 (282,9) | 49 | 158,2 | 715,8 / 476,0 | 970 822 |
| Высокий (Q2), r=6, x1 | 18,0 с | 250,8 | 3,14 | 7,31 | 9,16 | 3,27 / 7,08 | 276,0 (284,7) | 169 | 175,1 | 628,5 / 372,2 | 1 083 572 |
| Высокий (Q2), r=5, x20 | 18,0 с | 258,9 | 2,98 | 7,02 | 9,11 | 3,11 / 6,75 | 285,0 (292,9) | 121 | 166,7 | 678,1 / 397,9 | 1 068 412 |

*Примечание:* в штатном режиме с ограничителем `targetFrameRate = 90` плеер держит стабильные `90,0 FPS` (`p50 = 11,11 мс`, `p95 = 11,15–11,16 мс`) на `x1` и `x20`. Счётчик GPU `FrameTimingManager` в драйвере D3D12 на данном стенде возвращает `null` (диагностическая очередь `0x80004002`), поэтому приведены точные замеры полного времени кадра и CPU-потока. Оконный интерфейс `2560×1440` ограничен нативным экраном ноутбука `1920×1080` и проверен через `RenderTexture` (`-genesisOffscreen -genesisQHD`).

---

## 6. Точки подключения для интегратора

- **Регистрация новых моделей зданий:** `Models.Register(Structure kind, Models.Facade variant)` (`Assets/Core/Models.cs`).
- **Переиспользуемые процедурные модели (A/B):** `Assets/Core/Geometry/Art03Showcase.cs` — `Watermill`, `WatermillWheel`, `WatermillWaterfall`, `ArchedBridge`, `WaterfrontEmbankment`, `QuayAndBoat`, `CommunityHall`, `MarketStall`, `Workshop`, `Cart`, `Props`.
- **Внешность и портреты 1-к-1:** `Models.Look`, `IsFemale`, `Stage`, `Skin`, `Hair`, `Locks`, `Coat`, `Shirt`, `Apron`, `HairStyle`, `HasBeard`, `HeadgearKind`, `ScarfColor`, `Hat` (`Assets/Core/Geometry/Figures.cs`) -> `Art03Portraits.DrawPortrait` / `DrawMiniPortrait` (`Assets/View/Art03/Art03Portraits.cs`).
- **Брендинг, кириллица и предпросмотр UI:** `Art03Branding` (`DrawEmblem`, `DrawWordmarkLockup`, `DrawDisplayText`), `Art03Chrome` (`DrawFramedPanel`, `DrawIcon`, `DrawNeedsBar`, `DrawEventBannerPreview`, `DrawHeraldryPreview`, `DrawTownMapPreview`).
- **Автоматическая съёмка и бенчмарк (CLI-флаги, не влияют на обычную игру):** `-art03Showcase`, `-art03Capture`, `-art03Bench`, `-art03Flythrough` (`Assets/View/Art03/Art03Capture.cs`).
