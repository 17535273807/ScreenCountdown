# ScreenCountdown

[中文](README.md) | **English**

A small always-on-screen countdown timer that reminds you to rest your eyes at regular intervals.

## Why I built this

After having vision correction surgery, my doctor kept stressing one thing: build the **20-20-20 habit**. Every 20 minutes of continuous screen work, look away at something 20 feet (about 6 meters) away for at least 20 seconds, so the ciliary muscles in your eyes can relax.

The rule itself is simple. The hard part is *remembering*. Once you're deep in a screen, your sense of time stops working — you sit down for two or three hours straight, and by the time you think of your eyes they're already dry and sore. Phone alarms and Pomodoro timers don't really solve this: they either need to be started manually every single time, or they get dismissed with one tap and forgotten.

So I built this:

- **Launches on startup** — nothing to open by hand
- **20 minutes by default**, looping automatically at a fixed rhythm
- **Floats in a screen corner**, showing just a line of time so it never covers your work
- **Pops up dead center when time is up**, forcing a break in what you're doing so you actually look away

The problem it solves isn't *how to count time* — it's how to build a habit that doesn't depend on willpower, without breaking your train of thought. It watched over me through my whole recovery, and now it's just part of my daily work rhythm.

## Features

- Floating countdown window: shows only the time, expands to a full panel on hover
- Start / Pause / Resume / Reset, with a configurable duration (1 second to 24 hours)
- Time's up reminder: centered popup plus a flashing floating window; click anywhere to dismiss, or it closes itself after 12 seconds
- Tray menu: Show / Hide, Language (Chinese / English / System default), Launch on startup, Voice announcement, Exit
- Remembers where you left the floating window and restores it on next launch
- Settings persist to `%AppData%\ScreenCountdown\settings.json`

## Tech stack

.NET 10 + WPF, with Prism.Unity for dependency injection, MaterialDesignThemes for the UI, and Hardcodet.NotifyIcon.Wpf for the tray icon.

## Packaging

See [打包/发布指南.md](打包/发布指南.md) (Chinese) for two distribution options: a portable single-file exe, or an Inno Setup installer.

## License

[Apache License 2.0](LICENSE)
