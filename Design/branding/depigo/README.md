# Логотип студии Depigo Games

Всё, что нужно, чтобы взять логотип и заставку студии в другой проект.

## Где лежит
- **На компьютере:** `D:\Fork\CityBuilding\Design\branding\depigo\`
- **В репозитории (открытый):** https://github.com/Safronov-Siarhei/CityBuilding/tree/master/Design/branding/depigo

| Папка или файл | Что это |
|---|---|
| `*.svg` | векторные исходники, масштабируются без потерь |
| `png/` | готовые картинки с прозрачным фоном |
| `png/overview.png` | лист со всеми версиями |
| `gen_depigo.py` | скрипт, который создаёт все SVG и PNG |
| `splash/` | анимированная заставка «Чернильное перо»: предпросмотр и скрипты |

## Какой файл брать

| Задача | Файл |
|---|---|
| Светлый фон, сайт, документы | `depigo_logo_horizontal.svg`, `png/logo_horizontal_1600.png` |
| Тёмный фон | `depigo_logo_horizontal_white.svg`, `png/logo_horizontal_white_1600.png` |
| Одноцветная печать | `depigo_logo_horizontal_black.svg` |
| Узкое или квадратное место, титры | `depigo_logo_vertical.svg`, `depigo_logo_vertical_white.svg` (PNG: `png/logo_vertical*_1600.png`) |
| Только знак | `depigo_mark_green / gold / black / white.svg` (PNG 1024: `png/mark_*_1024.png`) |
| Аватар, иконка студии | `depigo_app_icon.svg`, `png/app_icon_512 / 192 / 48.png` |
| Значок сайта | `depigo_favicon.svg`, `png/favicon_32 / 16.png` |

## Цвета

| Цвет | HEX | Где |
|---|---|---|
| Тёмно-зелёный | `#1f3a2f` | знак, слово DEPIGO, фон иконки |
| Золото | `#c9a24f` | слово GAMES, золотой знак |
| Градиент иконки | `#f3d68a` → `#c0913a` | знак на иконке, сверху вниз |
| Кремовый | `#f3ead6` | светлый фон |
| Чёрный / белый | `#111111` / `#ffffff` | одноцветные версии |
| Чернила / бумага | `#2a2018` / `#efe6d2` | только заставка |

## Из чего состоит
- **Знак:** четыре лепестка-листа крестом, две точки по бокам, два шеврона сверху и снизу.
- **Название:** DEPIGO крупно, под ним GAMES, разогнанное на ту же ширину.
- **Шрифта нет.** Буквы нарисованы линиями в скрипте, поэтому лицензия на шрифт не нужна и ставить ничего не надо.

Знак упрощается в мелком размере, иначе детали сливаются:

| Размер | Версия | Файл |
|---|---|---|
| от 64 px | полный | `depigo_mark_*.svg` |
| 32–64 px | без шевронов | `depigo_mark_small_black.svg` |
| до 32 px | без прожилок и шевронов | `depigo_mark_tiny_black.svg` |

## Как создавался
1. **20.11.2026:** из предложенных вариантов выбран вариант A. Знак и буквы описаны координатами в `gen_depigo.py`
   (сделан вместе с Claude), скрипт сам собирает все версии.
2. PNG снимает Microsoft Edge в фоновом режиме, графический редактор не нужен.
3. **21.11.2026:** сделана заставка «Чернильное перо»: перо рисует знак и пишет название на бумаге. Стиль выбран нейтральным,
   без привязки к конкретной игре, чтобы подходил любому проекту студии. Длится 7,6 с, без звука.

Чтобы поменять цвет или форму: правь константы в начале `gen_depigo.py` и запусти (нужны Python и Edge):

```powershell
python gen_depigo.py <папка результата> <временная папка>
```

Файлы SVG и PNG руками не правь: следующий запуск их перезапишет.

## Заставка в другом проекте Unity
Посмотреть: открой `splash/splash_ink_preview.html` в браузере.

Сделана под Unity 6, uGUI и новый Input System. Скопируй с `.meta`, сохраняя пути:
- `Assets/_Project/UI/Splash/` — `splash_ink.json` (линии и тайминги), `fill.png`, `pen.png`
- `Assets/_Project/Scripts/UI/` — `SplashInk.cs`, `SplashInkData.cs`, `InkStrokeGraphic.cs`
- `Assets/_Project/Shaders/` — `InkSoak.shader`, `SplashPaper.shader`
- `Assets/_Project/Materials/` — `SplashInkSoak.mat`, `SplashPaper.mat`
- `Assets/_Project/Scripts/Editor/SetupProjectSplash.cs` — образец: код, который собирает сцену заставки

Что поменять:
1. В `SplashInk.cs` удали блок с `Campaign.CineGroundNoise.Ensure()`: он нужен только CityCraft.
2. В `SplashInk` укажи в `nextScene` свою первую сцену. Она грузится, пока идёт заставка.
3. `SetupProjectSplash.cs` — часть генератора CityCraft и отдельно не соберётся. Возьми из него устройство сцены или собери её
   руками. `FrameRateController` из него можно заменить на `Application.targetFrameRate = 60`.
4. Поставь сцену заставки первой в списке сборки.

Грабли:
- Картинкам заставки не включай сжатие: тонкие края мажутся.
- Бумагу рисует шейдер по пикселям экрана. Картинкой её не заменяй, на планшете она мутнеет.
- Форму и тайминги меняй в `splash/gen_splash_ink.py`, потом запускай `splash/export_splash_unity.py`. Он рассчитан
  на то, что папка лежит в `<проект>/Design/branding/depigo/splash`, и пишет в `<проект>/Assets/_Project/UI/Splash/`.
  Если раскладка другая, поправь `REPO` и `DST` в начале скрипта.
