# Changelog

All notable changes to the Rewordly project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- Desktop now includes the .NET 10 runtime. The minimum supported macOS version is 15. Check the updated Windows and Linux requirements before upgrading.
- Rewordly.Core 3.0.0 targets `net10.0` only. It now uses a separate version from Desktop.
- Manual release runs now verify all six archives and test the Core package before any optional publication.
- CI uses the SDK from `global.json`. Dependabot checks NuGet packages and GitHub Actions weekly.

### Fixed

- Windows speech can load installed voices in the packaged app. Listen keeps playback controls visible and preserves keyboard focus.
- Chat and Preview keep Cancel visible during requests. Escape cancels the request without closing the editor. Escape also dismisses Settings.
- Returning to the original editor restores the original paste target. Rewordly warns if the clipboard could not be restored after paste.
- Clipboard restoration now preserves Windows bitmaps. A delayed restore after paste skips newer Windows clipboard content.
- On Windows, Rewordly checks the target window before it sends the paste shortcut.
- Icon buttons expose their labels to accessibility tools. Long model names no longer hide the result heading.

## [2.2.0] - 2026-11-18

### Added

- Settings › About shows the developer, Shobhit Kumar Prabhakar, with links to shobhit.net and the GitHub repository.
- Documentation in `docs/`: Getting started, Using Rewordly, AI providers, Settings and Troubleshooting guides with screenshots, plus a screenshot gallery in the README.
- README: full feature list, release and download badges, and a Developer section; updated LICENSE, SECURITY, CONTRIBUTING and issue template contacts.

### Changed

- Results no longer start with a chatty opening such as "Here's a revised version of the text:" or come wrapped in quotes; small local models often add both.
- Choosing Ollama in Settings loads its model list straight away and selects the model if only one is installed.
- The key button reads **Get Ollama** for Ollama (it opens the download page) and is hidden for custom servers.

### Fixed

- Docs gave the Linux settings folder as `~/.config/rewordly`; it is `~/.config/Rewordly` (or `$XDG_CONFIG_HOME/Rewordly`).
- Rewordly's menu, progress and notification popups appeared as "Window" in some Linux taskbars; they are now titled "Rewordly".

## [2.1.1] - 2026-11-18

### Fixed

- Settings › About now shows the version of the running build instead of a fixed "2.0.0".

## [2.1.0] - 2026-11-18

### Added

- **Rewrite as AI agent prompt** action menu entry with five variants: General agent, Coding agent, Research agent, System prompt, and Chat assistant, plus an **Image AI** section with Image generation and Image editing.
- One-click releases: **Actions › Release › Run workflow** (or `gh workflow run release.yml -f bump=major|minor|patch`) tags, builds all targets and publishes the GitHub Release, and pushes the `Rewordly.Core` NuGet package to GitHub Packages, then commits the new version into the README, project files and CHANGELOG.
- Role/persona instructions in the AI prompts.
- `prompts/agent-prompt/` folder of plain-text templates that contributors can review and extend without code changes; each file adds a menu variant and is editable under Settings › Prompts.

## [2.0.0] - 2026-10-24

### Added

- Independent cross-platform rewrite in C# with .NET 8 and Avalonia UI.
- Global keyboard capture using SharpHook across Windows, macOS, and Linux (X11).
- Context menu displayed at cursor position upon double-copy trigger.
- Alternative trigger for text capture without modifying clipboard history.
- Preconfigured AI provider presets for Google Gemini, OpenAI, OpenRouter, Groq, and Ollama.
- Generic OpenAI-compatible custom server support.
- Encrypted credential storage using Windows DPAPI, macOS Keychain, and Linux Secret Service.
- Interactive Result window with diff review, edit mode, and direct text replacement.
- Interactive Chat window with prompt memory and direct paste-back support.
- Text-to-speech reading support with speed adjustments and multi-language detection.
- Start at login support for Windows, macOS LaunchAgents, and Linux autostart.
- Single instance enforcement across all supported operating systems.
- Automated packaging scripts for Windows (zip), macOS (.app), and Linux (tar.gz).
- Localized default prompt templates for English, Italian, Spanish, French, German, and Hindi across all rewriting actions.
- Hindi style and explanation level translations in the prompt catalog.
