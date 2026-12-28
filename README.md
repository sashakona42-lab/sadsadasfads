# Train Surf Prototype (Unity URP, Windows PC)

Прототип 3D-игры от первого лица про зацеп за движущийся поезд. Поезд стоит на месте по Z, мир движется навстречу (паттерн «бегущая дорожка» / treadmill).

> **Важно:** в этой среде Unity Editor не установлен, поэтому бинарник `.exe` здесь не собирался. Проект содержит C#-скрипты, CC0-модели, генератор сцены и автоматизацию сборки `.exe`. Запуск Unity и сборка выполняются на вашей машине по шагам ниже.

## 1. Состав проекта

```text
TrainSurfPrototype/
├─ Assets/TrainSurf/
│  ├─ Editor/
│  │  ├─ TrainSurfSceneBuilder.cs   # меню Train Surf → сборка сцены/префабов/материалов
│  │  ├─ TrainSurfBuildTools.cs     # меню Train Surf → сборка Windows x64 (.exe)
│  │  └─ TrainSurfUrpSetup.cs       # автосоздание/назначение URP Asset, если его нет
│  ├─ Scripts/
│  │  ├─ FirstPersonTrainController.cs
│  │  ├─ GripSystem.cs
│  │  ├─ GripPoint.cs
│  │  ├─ WorldScroller.cs
│  │  ├─ ChunkKind.cs
│  │  ├─ HazardType.cs
│  │  ├─ HazardZone.cs
│  │  ├─ StationZone.cs
│  │  ├─ OncomingTrainMover.cs
│  │  ├─ CameraEffects.cs
│  │  ├─ GameManager.cs
│  │  ├─ UIManager.cs
│  │  ├─ TrainSurfSettings.cs
│  │  └─ ProceduralAudio.cs
│  └─ Models/KenneyTrainKit/        # CC0 модели поездов и рельсов + colormap.png
├─ Packages/manifest.json           # URP 14, UGUI, модули Unity
├─ ProjectSettings/ProjectVersion.txt
├─ .github/workflows/build-windows.yml  # облачная сборка .exe через GitHub Actions + GameCI
├─ .gitignore
├─ build_windows.bat                # сборка .exe в batch-режиме
└─ README.md
```

## 2. Требования

- Unity **2022.3 LTS** (URP 14). Подойдёт и Unity 6 LTS с обновлением проекта, но инструкция и версии пакетов рассчитаны на 2022.3.
- Шаблон проекта **3D (URP)** / **Universal 3D**.
- Модуль сборки **Windows Build Support (Mono)** (ставится в Unity Hub вместе с редактором).
- ОС Windows 10/11 x64.

### Input System

Используется **стандартный Input Manager** (`UnityEngine.Input`, `Input.GetKey`, `Input.GetAxisRaw`). Пакет New Input System не нужен.

Генератор сцены проверяет `Active Input Handling` в `ProjectSettings` и при значении «Input System Package (New)» переключает его на **Both**. Если Unity попросит перезапуск — перезапустите редактор. Вручную: `Edit → Project Settings → Player → Other Settings → Active Input Handling = Both` или `Input Manager (Old)`.

## 3. Быстрый старт (рекомендуется)

1. В Unity Hub создайте новый проект по шаблону **3D (URP)** (Unity 2022.3 LTS).
2. Скопируйте папку `Assets/TrainSurf` из этого репозитория в `Assets/` нового проекта. Папку `Library`, `ProjectSettings` и `Packages` нового проекта можно не трогать.
3. Дождитесь импорта моделей и компиляции скриптов. В консоли не должно быть ошибок.
4. В меню Unity выберите **Train Surf → 1. Build Prototype Scene**.
5. Генератор создаст материалы, 6 префабов чанков, сцену `Assets/TrainSurf/Scenes/TrainSurfPrototype.unity`, игрока, поезд и системы, добавит сцену в Build Settings. Если в проекте ещё нет URP Render Pipeline Asset, генератор сам создаст `Assets/TrainSurf/Settings/TrainSurfURP_Asset.asset` + рендерер и назначит их в Graphics/Quality.
6. Нажмите **Play**.

Если Unity попросил перезапуск после смены Active Input Handling, перезапустите редактор и откройте сцену `TrainSurfPrototype` (или снова выполните шаг 4).

### Вариант «открыть папку TrainSurfPrototype напрямую»

1. Unity Hub → Add → выберите папку `TrainSurfPrototype`.
2. Unity сама создаст недостающие ProjectSettings и подтянет пакеты из `Packages/manifest.json`.
3. Если в проекте не назначен URP Render Pipeline Asset (материалы будут розовыми): создайте `Assets → Create → Rendering → URP Asset (with Universal Renderer)`, затем назначьте его в `Project Settings → Graphics → Scriptable Render Pipeline Settings` и в `Project Settings → Quality → Render Pipeline Asset`.
4. Выполните **Train Surf → 1. Build Prototype Scene**.

## 4. Управление

| Действие | Клавиша |
|---|---|
| Бег по крышам | `W A S D` |
| Обзор | Мышь |
| Прыжок | `Space` |
| Присесть (удерживать) | `Left Ctrl` или `C` |
| Хват / держаться | `ЛКМ`, `E` или `Left Shift` (удерживать) |
| Пауза | `Esc` |
| Быстрый рестарт | `R` |
| Настройки | Пауза → «Настройки» (чувствительность мыши, громкость) |

### Как работает зацеп

- Наведите прицел на жёлтый поручень, край крыши или лестницу (слой `GripPoints`) на расстоянии до 3.4 м и зажмите `ЛКМ` / `E` / `Left Shift`.
- **На крыше** персонаж фиксируется на месте и держится за поручень, пока зажата кнопка: ветер и инерция больше не сдувают его, но выносливость расходуется на поворотах и порывах.
- **В воздухе** персонаж подтягивается к точке хвата и висит на ней. Отпускание кнопки — свободное падение с небольшим импульсом от вагона.
- Шкала «ХВАТ» тратится при висении, при резких поворотах (синтетический профиль кривизны) и при порывах ветра, включая прохождение встречного поезда.
- Восстановление: в приседе (укрытие) — быстро; стоя на крыше при скорости ниже 35% от максимальной и без порывов — медленно. На полном ходу стоя шкала не восстанавливается.
- Если выносливость кончилась в висении — срыв и Game Over. Если персонаж упал с поезда (ниже `fallKillY = 2.2 м`) — Game Over с падением камеры.
- Первый поручень-арка находится прямо по курсу от точки старта (z ≈ +3 м): зажмите хват, чтобы сразу проверить механику.

## 5. Архитектура «бегущая дорожка»

- `Train` и игрок находятся в статичной системе координат около `z = 0`. Состав не перемещается по Z.
- `WorldScroller` двигает чанки пути в сторону `−Z` со скоростью состава и переставляет их из хвоста в голову. Игрок и физика `CharacterController` работают в локальных координатах, поэтому нет проблем с `Rigidbody` на высокой скорости и точностью `float` на дистанции.
- Игрок — `CharacterController`, не `Rigidbody`. Инерция и встречный ветер считаются вручную в `FirstPersonTrainController`.
- Препятствия и охрана не используют физические столкновения для урона: `HazardZone` вручную сравнивает `Bounds` триггерной коробки с `CharacterController.bounds`, а `StationZone` считает угол обзора и дистанцию до патрульных. Это устойчиво к пропуску кадров на скорости 34 м/с.
- `WorldScroller` создаёт пул чанков один раз в `Awake`. Во время игры `Instantiate`/`Destroy` не вызываются: только `SetActive(true/false)` и перестановка позиций.
- Скорость: старт 18 м/с, крейсер 34 м/с (≈122 км/ч), у станции торможение до 11 м/с (≈40 км/ч). Торможение начинается, когда центр станционного чанка входит в зону `12…140 м` впереди игрока.
- Звук синтезируется в `ProceduralAudio` (ветер, стыки рельсов, разряд, гудок, предупреждающий сигнал), внешние аудиофайлы не нужны.

### Числовые константы сцены

| Параметр | Значение |
|---|---|
| Длина чанка | 32 м |
| Длина одного куска рельсов | 16 м |
| Верх рельсов / низ колёс (`TrackTopY`) | 0.4 м |
| Высота крыши вагона (`TrainRoofY`) | 0.4 + 6.732 = **7.132 м** |
| Стойка игрока | высота 1.8 м, глаза 1.62 м, верх **8.932 м** |
| Присед | высота 1.0 м, глаза 0.9 м, верх **8.132 м** |
| Нижняя грань зоны низкого моста/тоннеля/провода | **8.252 м** (на 1.12 м выше крыши) |
| Вагоны | 4 × `train-electric-city-c` (10.8 м) по центрам z = −22.4; −11.2; 0; 11.2 |
| Локомотив | `train-electric-city-a` (9.6 м), центр z = 21.8 |
| Переходные площадки | z = −16.8; −5.6; 5.6; 16.8, верх на 7.132 м |
| Соседний путь | x = −5.6 |
| Платформа станции | x = 3.3…9.1, верх y = 1.0 |
| Слои | 6 Player, 7 Train, 8 GripPoints, 9 Hazard, 10 World |
| Размеры пулов | Straight 5, LowBridge 2, Tunnel 1, Wire 2, Oncoming 2, Station 2 (всего 14) |
| Стартовые позиции чанков | z = 48, 80, 112, … |

## 6. Слои, теги и компоненты

### Слои (Layers)

| Индекс | Слой | Назначение |
|---|---|---|
| 6 | `Player` | Игрок, камера |
| 7 | `Train` | Коллайдеры вагонов, локомотива, переходных площадок; маска `CanStandUp` |
| 8 | `GripPoints` | Поручни, лестницы, края крыши; `GripSystem` делает по ним `SphereCast` |
| 9 | `Hazard` | Триггерные коробки опасностей |
| 10 | `World` | Визуал чанков, статики, патрульные |

`GameManager.Awake` вызывает `Physics.IgnoreLayerCollision(Player, GripPoints, true)`: за поручни можно держаться, но физически они игрока не останавливают.

### Теги (Tags)

| Тег | Где используется |
|---|---|
| `Player` | Корень игрока; поиск через `FindGameObjectWithTag("Player")` |
| `MainCamera` | Камера игрока |
| `GripPoint` | Корни объектов хвата на поезде |
| `Hazard` | Объекты опасностей |
| `Patrol` | Патрульные на станции |
| `Station` | Зарезервирован под станционные объекты |

### Компоненты по объектам

| Объект / префаб | Тег | Слой | Обязательные компоненты |
|---|---|---|---|
| `Player` | `Player` | `Player` | `CharacterController` (height 1.8, radius 0.32, center 0,0.9,0, stepOffset 0.35), `FirstPersonTrainController`, `GripSystem` |
| `Player/CameraPivot` | — | `Player` | пустой Transform, localPosition (0, 1.62, 0) |
| `Player/CameraPivot/Main Camera` | `MainCamera` | `Player` | `Camera` (FOV 72, near 0.08, far 520), `AudioListener`, `CameraEffects` |
| `Train/Car_i`, `Train/Loco_0` | — | `World` (визуал) | FBX-модель, дочерний `*Collider_*` с `BoxCollider` на слое `Train` |
| `Train/ConnectorPlatform_i` | — | `Train` | Cube с `BoxCollider` (1.6 × 0.16 × 0.95), верх на 7.132 |
| `Train/GripLadder_*` | `GripPoint` | `GripPoints` | `BoxCollider` (0.16 × 4.2 × 0.16), `GripPoint`; дочерние кубы — только визуал |
| `Train/GripRoofEdge_*` | `GripPoint` | `GripPoints` | `BoxCollider`, `GripPoint`; горизонтальный поручень вдоль края крыши |
| `Train/GripArch_*` | `GripPoint` | `GripPoints` | `BoxCollider` (2.9 × 0.14 × 0.14), `GripPoint`; арка на крыше |
| `Chunk_Straight` | — | `World` | земля, балласт, 2 пути по 2 куска, опоры, здания, деревья; коллайдеров нет |
| `Chunk_LowBridge` | — | `World` | дек моста, жёлтые полосы, опоры; дочерний `Hazard_LowBridge` |
| `Chunk_Tunnel` | — | `World` | стены, перекрытие, полосы; дочерний `Hazard_Tunnel` |
| `Chunk_Wire` | — | `World` | опоры, `LineRenderer` провода; `Hazard_Wire` + `ParticleSystem` искр |
| `Chunk_Oncoming` | — | `World` | `OncomingTrain` с `OncomingTrainMover`, визуал встречного поезда, дочерний `Hazard_OncomingTrain` |
| `Chunk_Station` | — | `World` | платформа, навес, 3 патрульных (`Patrol`), `StationZone` на корне чанка |
| Любой `Hazard_*` | `Hazard` | `Hazard` | `BoxCollider` (Is Trigger), `HazardZone`, `AudioSource`; для провода — `ParticleSystem` |
| `Systems` | — | `World` | `WorldScroller`, `GameManager`, `UIManager` |

`WorldScroller.chunkPrefabs` — массив ровно из 6 элементов в порядке: `Straight, LowBridge, Tunnel, Wire, Oncoming, Station`.
`WorldScroller.poolSizes = { 5, 2, 2, 1, 2, 2 }`.

## 7. Ручная сборка сцены (если не использовать генератор)

Генератор выполняет эти шаги автоматически. Ручная последовательность нужна для понимания структуры или точечных правок.

1. **Project Settings → Tags and Layers.** Добавьте теги `GripPoint`, `Hazard`, `Station`, `Patrol`; слои 6–10: `Player`, `Train`, `GripPoints`, `Hazard`, `World`.
2. **Материалы.** Создайте URP/Lit-материалы (или дайте генератору создать их в `Assets/TrainSurf/Materials`): `KenneyTrainColor` (текстура `colormap.png`), `Ground`, `Ballast`, `Concrete`, `Bridge`, `HazardYellow`, `Metal`, `GripYellow`, `Platform`, `BuildingBlue/Warm/Gray`, `TreeTrunk`, `TreeCrown`, `StationSign`, `WhitePaint`, `GuardUniform`, `GuardVest`, `ContactWire`, `Sparks`.
3. **Импорт моделей.** В `KenneyTrainKit` лежат `train-electric-city-a.fbx`, `train-electric-city-c.fbx`, `railroad-straight.fbx`. Модели импортируются в масштабе 1; генератор нормализует каждую по габаритам (длина вагона 10.8 м, локомотива 9.6 м, куска рельсов 16 м) и назначает материал `KenneyTrainColor`.
4. **Статический мир.** `World_Static`: земля (190 × 1 × 100, центр z = −16, верх y = 0), балласт, по 6 кусков рельсов на каждом из двух путей (центры z = −56, −40, −24, −8, 8, 24; второй путь x = −5.6), опоры контактной сети, дома и деревья.
5. **Поезд.** `Train` в корне сцены. Вагоны и локомотив — на y = 0.4 (`TrackTopY`), визуальные модели нормализованы. Для каждого вагона добавьте дочерний пустой объект с `BoxCollider` на слое `Train`: центр (0, 0.4 + H/2, z), размер (4.3, H, длина − 0.3), где H ≈ 6.732. Добавьте 4 переходные площадки (Cube с коллайдером, слой `Train`) между вагонами. Добавьте поручни по схеме из раздела 6.
6. **Игрок.** Пустой объект `Player` в точке (0, 7.212, −4.2), тег `Player`, слой `Player`. Добавьте `CharacterController` и скрипты `FirstPersonTrainController`, `GripSystem`. Дочерний `CameraPivot` на (0, 1.62, 0), внутри — `Main Camera` с `Camera`, `AudioListener`, `CameraEffects`. В инспекторе назначьте ссылки: `characterController`, `cameraPivot`, `gripMask = GripPoints`, `standBlockMask = Train`, `cameraTransform`.
7. **Системы.** Объект `Systems` с `WorldScroller`, `GameManager`, `UIManager`. Назначьте `WorldScroller.player`, `chunkPrefabs`, `poolSizes`, `introSequence`; в `GameManager` — `world`, `player`, `grip`, `cameraEffects`, `fallKillY = 2.2`.
8. **Свет и туман.** Directional Light (поворот 48, −32, 0; интенсивность 1.25), Ambient Flat (0.56, 0.64, 0.74), линейный туман 110…360 м цветом (0.48, 0.63, 0.78). Камера — Solid Color того же цвета.
9. **Build Settings.** Добавьте `Assets/TrainSurf/Scenes/TrainSurfPrototype.unity` в `Scenes In Build` (галочка включена).

## 8. Настройка баланса

| Скрипт | Поля |
|---|---|
| `WorldScroller` | `startSpeed 18`, `maxSpeed 34`, `stationSpeed 11`, `acceleration 3.2`, `braking 5`, `stationBrakeDistance 140`, `startZ 48`, `recycleBehind −48`, `introSequence`, `spawnWeights` |
| `FirstPersonTrainController` | `walkSpeed 5.2`, `crouchSpeed 2.6`, `jumpHeight 1.35`, `gravity −26`, `maxWindDrift 5.2`, `crouchWindExposure 0.12`, `airWindExposure 0.8`, `gustBoost 0.55` |
| `GripSystem` | `gripDistance 3.4`, `baseHangingDrain 0.085`, `baseStandingGripDrain 0.025`, `turnDrain 0.07`, `gustDrain 0.08`, `crouchedRegen 0.26`, `calmRegen 0.1` |
| `StationZone` | `range 24`, `fovDegrees 100`, `detectionTime 0.9`, `decayRate 0.7`, `crouchHideThreshold 0.6` |
| `HazardZone` | `warningDistance`: мост 60, тоннель 65, провод 65, встречный поезд 120 |
| `CameraEffects` | `baseFov 72`, `speedFovBonus 10`, `maxShakeAmplitude 0.055`, `maxShakeAngle 0.35`, `maxRoll 4`, `railJointSpacing 16` |

Повороты и порывы ветра — синтетические профили на основе `Mathf.PerlinNoise` от пройденной дистанции. Визуально рельсы остаются прямыми; для полноценной версии профиль кривизны нужно заменить сплайном пути.

## 9. Сборка Windows `.exe`

### Почему `.exe` не лежит в папке

В среде, где готовился проект, **нет Unity Editor и лицензии Unity**, поэтому собрать и проверить бинарник здесь невозможно. В проекте есть три способа сборки: локально через меню Unity, локально через `build_windows.bat` или в облаке через **GitHub Actions** (раздел 13).

### Способ А — через меню Unity

1. Откройте сцену `TrainSurfPrototype` и убедитесь, что Play работает без ошибок в Console.
2. `File → Build Settings…`
   - Platform: **PC, Mac & Linux Standalone**, Target Platform: **Windows**, Architecture: **x86_64**.
   - В `Scenes In Build` есть и отмечена `Scenes/TrainSurfPrototype` (генератор добавляет её сам).
3. `Player Settings…`:
   - Company Name / Product Name: например `TrainSurf / TrainSurfPrototype`.
   - Default Screen Width 1920, Height 1080, Fullscreen Mode: Fullscreen Window (или Exclusive Fullscreen).
   - Active Input Handling: **Both** или **Input Manager (Old)**.
4. Нажмите **Build** (или **Build And Run**), выберите папку `Builds/Windows` внутри проекта, имя файла `TrainSurfPrototype.exe`.
5. Либо используйте пункт меню **Train Surf → 3. Build Windows x64 (.exe)** — он делает то же самое и кладёт результат в `Builds/Windows/TrainSurfPrototype.exe`.

### Способ Б — одной командой (batchmode)

1. Закройте Unity Editor (проект не должен быть открыт).
2. В `cmd.exe` из папки проекта выполните:

```bat
set "UNITY_PATH=C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe"
build_windows.bat
```

`UNITY_PATH` должен указывать на ваш `Unity.exe` (версия может отличаться). Если сцена ещё не собрана, batch-метод `TrainSurfBuildTools.BuildWindowsBatch` сначала вызовет генератор сцены, затем `BuildPipeline.BuildPlayer` под `StandaloneWindows64`.

Результат: `Builds/Windows/TrainSurfPrototype.exe` и папка `TrainSurfPrototype_Data` рядом. Лог: `Logs/build_windows.log`.

### Чек-лист сборки и приёмки

- [ ] Проект создан из шаблона **3D (URP)**, папка `Assets/TrainSurf` скопирована, ошибок компиляции в Console нет.
- [ ] В `Project Settings → Graphics` и `Quality` назначен URP Render Pipeline Asset (материалы не розовые).
- [ ] `Active Input Handling` = `Both` или `Input Manager (Old)`; после смены — перезапуск Unity.
- [ ] Выполнен **Train Surf → 1. Build Prototype Scene**; сцена `Assets/TrainSurf/Scenes/TrainSurfPrototype.unity` сохранена.
- [ ] В `Play` работают: мышь + `WASD`, `Space`, `Ctrl/C`, хват `ЛКМ/E/Shift` за арку впереди, падение в стык между вагонами → Game Over, `R` → рестарт.
- [ ] По курсу встречаются: низкий мост (нужно присесть), портал тоннеля, искрящий провод (нужно присесть), встречный поезд на левом пути (гудок + порыв ветра), станция с патрулём (присесть, чтобы не заметили).
- [ ] `Esc` ставит паузу, ползунки чувствительности и громкости работают, настройки сохраняются после рестарта.
- [ ] `File → Build Settings`: сцена в списке и отмечена; платформа Windows x64.
- [ ] `Player Settings`: имя продукта, разрешение, Active Input Handling.
- [ ] Сборка через меню **Train Surf → 3. Build Windows x64 (.exe)** или `build_windows.bat` завершилась успешно.
- [ ] Запущен `Builds/Windows/TrainSurfPrototype.exe`; рядом лежат `TrainSurfPrototype_Data`, `UnityPlayer.dll`, `MonoBleedingEdge` — переносить только `.exe` нельзя.
- [ ] В билде проверены звук, пауза, рестарт и отсутствие розовых материалов.

### Частые проблемы

| Симптом | Причина и решение |
|---|---|
| Розовые материалы | Не назначен URP Asset в Graphics/Quality или проект создан не из URP-шаблона |
| `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class…` | `Active Input Handling` = только New Input System; переключите на Both/Old и перезапустите Unity |
| Меню `Train Surf` отсутствует | Скрипты ещё компилируются или в Console есть ошибки; дождитесь импорта |
| Игрок проваливается сквозь крышу | Слои не 6–10 или у коллайдеров вагонов снят/не тот слой; пересоберите сцену генератором |
| Хват не срабатывает | Камера смотрит не на жёлтый поручень (слой `GripPoints`), дистанция больше 3.4 м или `gripMask` пуст |
| Мост/провод не убивает стоячего | `HazardZone.zoneCollider` пуст или слой коллайдера не `Hazard`; пересоберите префабы |
| Патруль не реагирует | `StationZone.guards` пуст или патрульные смотрят не в сторону путей (forward должен быть направлен на −X) |
| `.exe` не собирается batch-скриптом | Неверный `UNITY_PATH`, не установлен Windows Build Support или проект открыт в Editor; смотрите `Logs/build_windows.log` |

## 10. Про Android APK

Проект сделан под **Windows PC** и мышь/клавиатуру. APK — это Android-сборка; для неё нужны Android Build Support, переключение платформы и отдельное сенсорное управление (виртуальный стик, свайп-обзор, кнопки прыжка/приседания/хвата), которого в проекте нет. В текущем виде APK не является целью и не проверялся. Если мобильная версия нужна, это отдельная адаптация.

## 11. Лицензии

- Модели поездов и рельсов: **Kenney Train Kit** (CC0 1.0), <https://kenney.nl/assets/train-kit>. Текст лицензии лежит в `Assets/TrainSurf/Models/KenneyTrainKit/License.txt`.
- Звук: процедурная генерация в `ProceduralAudio.cs`, без внешних файлов.
- Остальная геометрия (мосты, тоннель, станция, окружение) строится из примитивов Unity генератором сцены.

## 12. Что проверено, а что нет

- Скрипты `Assets/TrainSurf/Scripts` и `Assets/TrainSurf/Editor` проверены компилятором Roslyn против reference-сборок UnityEngine/UnityEditor 2021.1 (для UGUI и URP API использованы минимальные заглушки, повторяющие публичные сигнатуры). Ошибок компиляции нет.
- Вызовы URP-настройки (`UniversalRenderPipelineAsset.Create`, `UniversalRendererData`, `ResourceReloader.ReloadAllNullIn`, `PostProcessData`) сверены с исходниками URP 14 для Unity 2022.3.
- В реальном Unity Editor проект не запускался: редактор в среде подготовки отсутствует. Поэтому возможны мелкие визуальные правки (позиции декораций, вид UI-ползунков), не влияющие на игровую логику. Генератор сцены и билд-скрипт рассчитаны на Unity 2022.3 LTS.

## 13. Сборка `.exe` через GitHub Actions (GameCI)

В проекте уже лежит workflow `.github/workflows/build-windows.yml`. Он запускает `game-ci/unity-builder@v4` на `ubuntu-latest`, вызывает `TrainSurfBuildTools.BuildWindowsBatch` (тот сам генерирует сцену и собирает `StandaloneWindows64`) и выкладывает папку `Builds/Windows` артефактом **TrainSurfPrototype-Windows-x64**.

> Запустить сборку за вас я не могу: в среде подготовки нет вашего GitHub-аккаунта, токена и лицензии Unity. Workflow нужно запушить в ваш репозиторий и добавить секреты.

### Шаг 1. Репозиторий

Возьмите архив `TrainSurfPrototype-github.zip` (содержимое лежит в корне архива: `Assets/`, `Packages/`, `ProjectSettings/`, `.github/`, `.gitignore`).

- **Через сайт GitHub:** создайте пустой репозиторий → `Add file → Upload files` → перетащите всё содержимое архива (папки `Assets`, `Packages`, `ProjectSettings`, `.github`, файлы `README.md`, `build_windows.bat`, `.gitignore`) → `Commit changes`.
- **Через git:**
  ```bat
  git init
  git add .
  git commit -m "Train Surf prototype"
  git branch -M main
  git remote add origin https://github.com/<ВАШ_ЛОГИН>/<ВАШ_РЕПОЗИТОРИЙ>.git
  git push -u origin main
  ```
  В репозитории должен быть корень Unity-проекта: `Assets/TrainSurf/...`, а не вложенная папка `TrainSurfPrototype/Assets/...`.

### Шаг 2. Секреты Unity (обязательно)

`Settings → Secrets and variables → Actions → New repository secret`:

| Secret | Значение |
|---|---|
| `UNITY_LICENSE` | Содержимое файла `Unity_lic.ulf` (Personal-лицензия: `C:\ProgramData\Unity\Unity_lic.ulf`; получить: Unity Hub → Preferences → Licenses → Add → Get a free personal license) |
| `UNITY_EMAIL` | Email вашего Unity-аккаунта |
| `UNITY_PASSWORD` | Пароль Unity-аккаунта (лучше без спецсимволов) |

Для Pro/Plus-лицензии вместо `UNITY_LICENSE` добавьте `UNITY_SERIAL` и в workflow замените `UNITY_LICENSE` на `UNITY_SERIAL` в `env:`.

### Шаг 3. Запуск и скачивание

1. Вкладка **Actions** → workflow **Build Windows x64 (Unity URP)** → **Run workflow** (или просто сделайте push в `main`/`master`).
2. Дождитесь зелёной галочки. Первый запуск долгий: скачиваются Docker-образ Unity и пакеты.
3. Внизу страницы запуска скачайте артефакт **TrainSurfPrototype-Windows-x64**.
4. Распакуйте архив: внутри `TrainSurfPrototype.exe`, `TrainSurfPrototype_Data`, `UnityPlayer.dll`, `MonoBleedingEdge`. Запускайте `.exe` из распакованной папки целиком.

Если запуск упал на шаге активации — проверьте секреты и срок действия `.ulf`. Если на шаге сборки — откройте лог GameCI: чаще всего это отсутствующая сцена (не должна возникать: `BuildWindowsBatch` создаёт её сам) или нехватка места на runner.
