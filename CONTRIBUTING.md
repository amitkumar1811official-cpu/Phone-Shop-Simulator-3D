# Contributing

Bug reports, ideas and pull requests are welcome.

## Reporting a bug or an idea

Open an issue and tell us:

- what you did, what you expected and what happened;
- where you played: Windows release, Unity Editor, or Android;
- a screenshot or the log if you have one — on Windows the log is at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Phone Shop Simulator\Player.log`.

## Pull requests

1. Keep the style of the surrounding code. Gameplay code lives in `Unity/PhoneShopSimulator/Assets/Scripts/`; editor setup, build and test scripts live in `Assets/Editor/`.
2. Do **not** commit `Library/`, `Temp/`, `Logs/`, `Builds/`, `Backups/`, `Models/` or the raw source packs — they are ignored by `.gitignore` on purpose.
3. If you change gameplay, run the matching play-mode tests (`Unity/run_phaseXX.ps1 -Step test`) and mention in the PR which ones passed.
4. Screenshots are 1280×720 (16:9 landscape).
5. Do not run batch Unity commands while the Unity Editor has the project open.
