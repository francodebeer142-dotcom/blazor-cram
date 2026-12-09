# Blazor Cram

A Windows desktop app to learn and cram C# Blazor: lessons, flashcards, quizzes, and code you type that compiles and runs.

## Install

1. Open the latest successful run of the **Windows** workflow on GitHub (Actions tab), and download the **BlazorCram-Setup** file at the bottom of the run.
2. Unzip it and run `BlazorCram-Setup-<version>.exe`.
3. The installer isn't signed, so Windows shows "Windows protected your PC". Click **More info**, then **Run anyway**.
4. Blazor Cram installs for your account only (no administrator rights), in `%LOCALAPPDATA%\Programs\Blazor Cram`, with a Start menu entry. If Microsoft Edge WebView2 is missing, the installer adds it.

Installing a newer version over an older one upgrades it. Uninstall from **Settings → Apps**. Your progress lives in `%LOCALAPPDATA%\BlazorCram` and is kept through upgrades and uninstalls.
