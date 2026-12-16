<p align="center">
  <img src="assets/banner.svg" alt="Steam Studio" width="100%">
</p>

<p align="center">
  <img alt="Windows 10 / 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0f172a?style=flat-square&logo=windows11&logoColor=white">
  <img alt="C#" src="https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4?style=flat-square&logo=csharp&logoColor=white">
  <img alt="Steam CEF / CDP" src="https://img.shields.io/badge/Steam-CEF%20%2F%20CDP-1b2838?style=flat-square&logo=steam&logoColor=white">
  <img alt="MIT License" src="https://img.shields.io/badge/license-MIT-22c55e?style=flat-square">
</p>

Steam Studio меняет фон, обложки и интерфейс библиотеки Steam. Стиль подключается к работающему клиенту через CEF/CDP. Файлы Steam не редактируются. Кнопка "Сбросить" убирает тему со страницы и возвращает исходный автозапуск.

<p align="center">
  <img src="assets/preview.png" alt="Главное окно Steam Studio" width="900">
</p>

## Что умеет

- Фон: JPG, PNG, BMP или один из четырёх пресетов.
- Акцент и затемнение: цвет интерфейса и яркость фона.
- Обложки, фон и логотип: для одной игры или для всей библиотеки.
- Интерфейс Steam: стеклянные панели, свой фон, акцент, скругления, скроллбары и подсветка.
- Четыре стиля: "Стекло", "Аврора", "Неон", "Минимал".
- Живое обновление: после первого включения тема меняется без перезапуска.
- Сброс: стандартный вид Steam возвращается одной кнопкой.
- Автозапуск: Steam Studio можно запускать вместе с Windows.
- Экран входа: его тоже можно оформить.

<p align="center">
  <img src="assets/steam-preview.png" alt="Оформление экрана входа в Steam" width="900">
</p>

## Как запустить

1. Запусти `dist/SteamStudio.exe`.
2. Выбери фон или пресет, акцент и стиль интерфейса.
3. Нажми "Применить".
4. При первом применении разреши перезапустить Steam. Приложение запустит его с CEF-отладкой.
5. Дальше тема держится сама. Steam Studio работает в фоне и заново применяет CSS после переходов.

<details>
<summary>Где хранятся настройки</summary>

Настройки и резервные копии обложек лежат в `%APPDATA%\Steam Studio\` или в папке `data` рядом с exe, если AppData недоступен.

Если обложки не записываются в `userdata` Steam, запусти exe от имени администратора. Интерфейс работает и без админа. Если политика запрещает запись в `HKCU\Run`, автозапуск ставится через VBS/CMD в папке "Автозагрузка".
</details>

## Как это устроено

- Steam Studio написана на C# под .NET Framework 4.8. NuGet-пакетов нет.
- Стили собираются в CSS. Приложение отправляет его в Chromium-часть Steam по WebSocket через CEF/CDP.
- Приложение находит Steam и следит за переходами по страницам. После перехода оно снова применяет тему.
- Перед записью обложек Steam Studio делает резервную копию. Вернуть её тоже можно из приложения.

## Сборка

Нужны .NET SDK с Roslyn `csc.exe` и reference assemblies .NET Framework 4.8.

```bat
build.cmd
```

Скрипт `build/build.ps1` находит подходящий `csc.exe` в установленном .NET SDK. После сборки появляется `dist/SteamStudio.exe`.

## Структура

```text
steam-studio/
├─ src/          C#-исходники: формы, тема, Steam, обложки, автозапуск
├─ assets/       иконка, скриншоты и баннер
├─ build/        build.ps1 и make_icon.py
├─ dist/         готовый SteamStudio.exe
├─ build.cmd
└─ README.md
```

## Ограничения

- Steam Studio меняет интерфейс клиента и экран входа. Встроенные страницы магазина и сообщества могут остаться стандартными: у них отдельный webview.
- Steam должен быть установлен и хотя бы раз запущен.
- Для работы нужен режим CEF-отладки. Steam Studio включает его и перезапускает Steam только после подтверждения.
- Файлы клиента не изменяются. После сброса темы CSS удаляется со страницы.
- Обновление Steam может изменить разметку. Тогда селекторы темы придётся поправить.
- Проект не связан с Valve. Используешь его на свой риск.

## Лицензия

MIT. Текст лицензии лежит в [LICENSE](LICENSE).
