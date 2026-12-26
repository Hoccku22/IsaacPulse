# Isaac Pulse 2.1 · DualSense в Repentance+

[Скачать для Windows x64 / Download for Windows x64](https://github.com/Hoccku22/IsaacPulse/releases/latest) · [English guide](#english) · [DSX в Steam](https://store.steampowered.com/app/1812620/DSX/)

Смех Мамы ощущается в рукоятках, у Brimstone своя отдача на R2, а в планетарии подсветка становится синей. При уроне геймпад вспыхивает красным и плавно возвращается к цвету комнаты. В приложении 65 эффектов, регулировка курков и проверка цветов без запуска игры.

<a id="ru"></a>
## Установка

**Понадобятся** The Binding of Isaac: Repentance+, Windows x64 с .NET Framework 4.8, один DualSense и [DSX](https://store.steampowered.com/app/1812620/DSX/) с поддержкой Mod System. Для первой проверки лучше подключить геймпад по USB. Приложение на русском языке. Python и REPENTOGON не нужны.

1. В [последнем релизе](https://github.com/Hoccku22/IsaacPulse/releases/latest) открой **Assets** и скачай **`IsaacPulse-2.1.0-win-x64.zip`**. Распакуй архив в отдельную папку, где можно сохранять настройки. Автоматические архивы **Source code** предназначены для самостоятельной сборки.
2. Установи игровую часть **одним** из двух способов из таблицы.
3. Подключи геймпад. В DSX включи **Settings → Networking → Incoming UDP**. В разделе **Mod System** разреши адаптивные курки, хаптику и свет. Оставь DSX запущенным. Менять устройство вывода звука или настройки роутера не нужно.
4. Запусти **IsaacPulse.exe**. Проверь, что в панели появился DualSense. Нажми **Проверить**, чтобы почувствовать смех Мамы. Для теста L2 нажми **Проверить L2 · 5 с** и плавно продави курок. **Палитра · 10 с** показывает цвета комнат и находок.
5. Сверни приложение. Полностью перезапусти игру, включи **Isaac Pulse** в **Mods** и начни локальный забег. Окно игры должно быть активно. При следующих запусках снова открывай DSX и Isaac Pulse.

| Способ | Что делать с игровой частью |
| --- | --- |
| Steam Workshop | Подпишись на Isaac Pulse в мастерской Repentance+. При наличии старой ручной копии перенеси её за пределы `mods` при закрытой игре. Подписка устанавливает только Lua-мод. Папку `mod` из ZIP копировать не нужно. |
| Вручную | В библиотеке Steam открой локальные файлы The Binding of Isaac: Rebirth. Из архива скопируй **папку** `mod/isaac_haptics_bridge` в `The Binding of Isaac Rebirth/mods`. Проверь путь `mods/isaac_haptics_bridge/main.lua`. Рядом должен лежать `metadata.xml`. |

### Если отклика нет

| Симптом | Что проверить |
| --- | --- |
| Панель не видит DualSense | Оставь в DSX один контроллер и включи Incoming UDP. Убедись, что в DSX он отображается подключённым. |
| Проверка работает, в игре тихо | После перезапуска начни забег. В `Документы/My Games/Binding of Isaac Repentance+/log.txt` должны появляться строки `[IP2] live`. Проверь меню Mods и отсутствие двух копий. |
| Не меняется цвет комнаты | Включи «Цвет комнаты и событий», разреши LED в DSX и обнови обе части до 2.1. Строка `[IP2] live 100 0` означает, что ещё загружена версия 2.0. |
| По Bluetooth нет хаптики | Попробуй USB или режим «Два мотора (Rumble)». Возможности Bluetooth зависят от DSX. |
| Двойная отдача | Закрой другие программы вибрации и проверь встроенную вибрацию игры. |

Приложение читает новые строки журнала игры и передаёт команды в DSX по локальному адресу `127.0.0.1`. Настройки хранятся в `settings.ini` рядом с приложением. Мод отслеживает первого игрока, не меняет управление и не пишет в сохранения. Для отключения закрой приложение и выключи мод в игре. Перед обновлением сохрани свой `settings.ini`.

[Подробнее о цветах и эффектах](EFFECTS.ru.md)

<a id="english"></a>
## English installation guide

**Requirements** — The Binding of Isaac: Repentance+, Windows x64 with .NET Framework 4.8, one DualSense and [DSX](https://store.steampowered.com/app/1812620/DSX/) with Mod System support. USB is recommended. The companion UI is in Russian. Neither Python nor REPENTOGON is required.

1. Open [Releases](https://github.com/Hoccku22/IsaacPulse/releases/latest). Under **Assets**, download **`IsaacPulse-2.1.0-win-x64.zip`** and extract it to a writable folder outside the game. The automatic source archives do not include the compiled app.
2. **Choose one method.** Subscribe to Isaac Pulse in the Steam Workshop, or manually copy the included `mod/isaac_haptics_bridge` folder into `The Binding of Isaac Rebirth/mods`. The final path should be `mods/isaac_haptics_bridge/main.lua`. If subscribing, move any manual copy outside the mods folder first. Workshop installs only the Lua part.
3. Connect the controller. In DSX enable **Settings → Networking → Incoming UDP**. Allow triggers, LEDs and haptics under **Mod System**. Keep DSX open.
4. Open **IsaacPulse.exe**. Click **Проверить** to feel Mom’s laugh, **Проверить L2** to test trigger resistance, or **Палитра** to preview the light bar. **Стоп** stops a preview. **Свернуть** minimizes the panel.
5. Restart the game, enable **Isaac Pulse** in **Mods** and start a local run. Keep DSX and the companion running while you play. Feedback follows player one when the game has focus.

If the preview works but gameplay does not, check for `[IP2] live` lines in `Documents/My Games/Binding of Isaac Repentance+/log.txt`. Check for duplicate installs. For Bluetooth issues, try USB or select **Два мотора (Rumble)**. To disable feedback, close the companion and turn off the mod. Settings are saved next to the executable.

The Lua mod writes event markers to the game log. The companion reads new lines and sends commands to DSX on localhost. No game audio files are distributed. The app does not change saves or input bindings.

### Build from source

On Windows x64, run `build.cmd` from the repository root. It uses the .NET Framework C# compiler, builds `IsaacPulse.exe` and runs the built-in self-test. The test checks the light palette, haptic envelopes and log parsing without driving the controller. See the [DSX protocol](https://github.com/Paliverse/DSX-Mods/tree/main/kit) and [Isaac Lua callbacks](https://wofsauge.github.io/IsaacDocs/rep/enums/ModCallbacks.html).

