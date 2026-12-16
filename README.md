<p align="center">
  <img src="assets/banner.svg" alt="Steam Studio" width="100%">
</p>

<p align="center">
  <img alt="Windows 10 / 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0f172a?style=flat-square&logo=windows11&logoColor=white">
  <img alt="C#" src="https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4?style=flat-square&logo=csharp&logoColor=white">
  <img alt="Steam CEF / CDP" src="https://img.shields.io/badge/Steam-CEF%20%2F%20CDP-1b2838?style=flat-square&logo=steam&logoColor=white">
  <img alt="MIT License" src="https://img.shields.io/badge/license-MIT-22c55e?style=flat-square">
</p>

**Steam Studio** меняет фон, обложки и интерфейс библиотеки Steam. Стиль подключается к работающему клиенту через CEF/CDP: файлы Steam не редактируются, а «Сбросить» убирает тему со страницы и возвращает исходный автозапуск.

<p align="center">
  <img src="assets/preview.png" alt="Главное окно Steam Studio" width="900">
</p>

## Что умеет

- **Фон** — JPG, PNG, BMP или один из четырёх пресетов.
- **Акцент и затемнение** — цвет интерфейса и яркость фона.
- **Обложки и hero-фон** — своя обложка, фон и логотип для игры или для всей библиотеки.
- **Интерфейс Steam** — стеклянные панели, свой фон, акцент, скругления, скроллбары и подсветка.
- **Четыре стиля** — «Стекло», «Аврора», «Неон», «Минимал».
- **Живое обновление** — тема меняется без перезапуска после первого включения.
- **Сброс** — стандартный вид Steam возвращается одной кнопкой.
- **Автозапуск** — вместе с Windows.
- **Экран входа** — тоже можно оформить.

<p align="center">
  <img src="assets/steam-preview.png" alt="Оформление экрана входа в Steam" width="900">
</p>

## Как запустить

1. Запусти `dist/SteamStudio.exe`.
2. Выбери фон или пресет, акцент и стиль интерфейса.
3. Нажми **«Применить»**.
4. При первом применении разреши перезапустить Steam — приложение запустит его с CEF-отладкой.
5. Дальше тема держится сама: Steam Studio остаётся в фоне и переинжектит CSS после переходов.

<details>
<summary>Где хранятся настройки</summary>

Настройки и резервные копии обложек лежат в `%APPDATA%\Steam Studio\` (или в `data` рядом с exe, если AppData недоступен).

Если обложки не записываются в `userdata` Steam — запусти exe от имени администратора. Интерфейс работает и без админа. Если политика запрещает запись в `HKCU\Run`, автозапуск ставится через VBS/CMD в папке «Автозагрузка».
</details>

## Как это устроено

- WinForms-приложение на C# под .NET Framework 4.8, без NuGet-зависимостей.
- Стили собираются в CSS и отправляются в Chromium-часть Steam по WebSocket через CEF/CDP.
- Приложение находит Steam, следит за переходами по страницам и переинжектит тему.
- Перед записью обложек Steam делает резервную копию и умеет её восстановить.

## Сборка

Нужны .NET SDK (Roslyn `csc.exe`) и .NET Framework 4.8 reference assemblies.

```bat
build.cmd
```

Скрипт `build/build.ps1` сам находит подходящий `csc.exe` в установленном .NET SDK. На выходе — `dist/SteamStudio.exe`.

## Структура

```text
steam-studio/
├─ src/          C#-исходники: формы, тема, Steam, обложки, автозапуск
├─ assets/       иконка, превью и баннер
├─ build/        build.ps1 и make_icon.py
├─ dist/         готовый SteamStudio.exe
├─ build.cmd
└─ README.md
```

## Ограничения

- Меняется интерфейс клиента и экран входа. Встроенные веб-страницы магазина и сообщества могут оставаться стандартными — это отдельный webview.
- Steam должен быть установлен и хотя бы раз запущен.
- Для работы нужен режим CEF-отладки: Steam Studio включает его сама и перезапускает Steam только после подтверждения.
- Файлы клиента не патчатся. При выключении темы CSS удаляется из страницы.
- После обновлений Steam интерфейс может измениться и селекторы темы придётся поправить.
- Неофициальный проект, не связан с Valve. Использование — на свой риск.

## Лицензия

MIT. См. [LICENSE](LICENSE).
