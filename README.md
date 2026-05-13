# Animal Overlay Test

Минимальный Unity-проект для теста Windows overlay-механики.

## Что внутри

- Прозрачная камера с alpha 0.
- Windows WinAPI-режим `topmost`, layered window и DWM transparent frame.
- Кнопка `Запустить overlay`: скрывает UI и включает click-through, чтобы клики проходили в программы под Unity-окном.
- Тестовый кот двигается по нижней части экрана.
- `Ctrl + Alt + O` возвращает панель управления.
- `Esc` закрывает приложение, когда Unity-окно принимает ввод.

## Как проверить

1. Открой папку проекта в Unity 2022.3 LTS или новее.
2. Открой сцену `Assets/Scenes/OverlayTest.unity`.
3. Собери Windows build: `File > Build Settings > PC, Mac & Linux Standalone > Windows`.
4. Запусти exe. В Editor Play Mode прозрачность Windows-окна не будет полноценной, это нормально.

Основная логика лежит в `Assets/Scripts/WindowsOverlay.cs`, сцена собирается автоматически из `Assets/Scripts/OverlayBootstrap.cs`.
