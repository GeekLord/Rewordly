# Rewordly implementation plan

**Status as of 2026-12-16** — PR 1 is ready for review. A local release dry run passed. PRs 2–15 have not started. No release has been published.

Target desktop version 2.3.0 for the move to a supported runtime. Ship it independently of the UI and feature work. Preserve existing settings, saved prompts, API keys, and clipboard content throughout the upgrade.

## Review baseline before PR 1

| Item | Verified result |
|---|---|
| Repository | Rewordly 2.2.0 at `a2faac1` |
| Development environment | Windows, .NET SDK `10.0.405` on PATH, all three projects still target `net8.0` |
| Release build after restore | 0 errors, 6 obsolete clipboard API warnings, 2 nullability warnings |
| Unit tests | 51 passed, 0 failed, 0 skipped. The test project references Core only. |
| NuGet audit | No known vulnerabilities reported for direct or transitive dependencies at review time |
| Outstanding checks | Native desktop interactions, macOS, Linux, packaged builds, and live provider behavior |

The SDK version and the application target are separate. The successful baseline ran on .NET 8. [Microsoft ended .NET 8 support on November 10, 2026](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core). Each self-contained download includes its own runtime.

## Proposed implementation order

The sequence below replaces the previous phase and F1–F6 lists. Dependencies identify the work each pull request needs. Completed work appears in [History](#history).

| PR | Scope | Priority | Depends on |
|---|---|---|---|
| 1 | .NET 10, SDK selection, CI, release verification | Critical | Baseline |
| 2 | Clipboard migration and desktop regression tests | Critical | 1 |
| 3 | Template files, resource loading, literal text preservation | High | 1 |
| 4 | Avalonia 12 | High | 2 |
| 5 | SharpHook 8 | High | 4 |
| 6 | Prompt content and evaluation samples | High | 3 |
| 7 | Natural writing rules, suggestions, preview history and Undo | High | 4, 6 |
| 8 | Image requests, provider selection and capability checks | High | 1, 3 |
| 9 | Image preparation, file picker and clipboard input | High | 2, 4, 5, 8 |
| 10 | Local image information, descriptions and prompt generation | High | 7, 9 |
| 11 | Single-file rename and Undo | High | 10 |
| 12 | Batch rename, cancellation and recovery | Medium | 11 |
| 13 | Offline metadata cleaning | Medium | 9, 12 for batch UI |
| 14 | Command line and opt-in file manager integration | Medium | 10–13 |
| 15 | xUnit migration and remaining test infrastructure | Low | 1–14 |

## Checks for every pull request

1. Restore dependencies with `dotnet restore Rewordly.sln`.
2. Build with `dotnet build Rewordly.sln -c Release --no-restore`.
3. Run `dotnet test Rewordly.sln -c Release --no-build`.
4. Verify that CI publishes all six target builds.
5. Record the tests run, skipped checks, and known limits in the pull request.
6. Update the affected user guides, contributor instructions, and `CHANGELOG.md` under `Unreleased`.

Require zero build errors, no new warnings, and all existing and new tests passing. Compare discovered tests with the previous build. Investigate missing or unexpectedly skipped tests. The baseline count is not a fixed target.

CI must cover `win-x64`, `win-arm64`, `osx-x64`, `osx-arm64`, `linux-x64`, and `linux-arm64`. Run the existing `all_os` workflow option for platform changes and release candidates. It uses paid Windows and macOS runner minutes. Cross-compilation alone cannot verify native behavior.

### Desktop acceptance checks

For PRs 1, 2, 4, and 5, run the full checklist on Windows, macOS, and Linux X11. Repeat the affected checks for each later desktop change. Use the packaged single-file executable.

- Double copy and the alternative shortcut open the menu at the pointer. Pausing and resuming affects both shortcuts.
- **Paste and replace** returns focus to the correct app and replaces the selection.
- With clipboard restoration enabled, the alternative shortcut preserves formatted text, images, and file lists.
- A new clipboard item copied during an operation survives completion, cancellation, and failure.
- The tray, **Listen**, voice list, start at login, and the existing Wayland warning still work where applicable.
- Settings and keys saved by 2.2.0 remain available through DPAPI, Keychain, Secret Service, or the configured fallback.
- Keyboard navigation, visible focus, accessible names, screen reader feedback, and cancellation work in each new window.
- Check both themes, high display scaling, long labels, and Hindi text. Target WCAG 2.2 AA contrast and keyboard access.

## PR 1 — Supported runtime and release checks

Before starting, check the SDK with `dotnet --version` from the repository root. If the required .NET 10 SDK is missing, install it. The review found `10.0.405` in `C:\Program Files\dotnet`.

### Version targets

Recheck the proposed versions and release notes before each upgrade. Keep major library changes in separate pull requests.

| Component | Current | Proposed | PR |
|---|---|---|---|
| Core, Desktop, Tests | `net8.0` | `net10.0` | 1 |
| `System.Speech` and `System.Security.Cryptography.ProtectedData` | 8.0.0 | 10.0.16 | 1 |
| `Microsoft.NET.Test.Sdk` | 17.14.2 | 18.13.0 | 1 |
| `xunit.runner.visualstudio` | 2.8.2 | 3.1.5, then 4.0.2 | 1, 15 |
| `actions/checkout` | v4 | v7 | 1 |
| `actions/setup-dotnet` | v4 | v6 | 1 |
| `softprops/action-gh-release` | v2 | v3 | 1 |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 11.3.23 | 12.2.2 | 4 |
| SharpHook | 7.1.3 | 8.0.3 | 5 |
| `xunit` | 2.9.3 | `xunit.v3` 4.0.4 | 15 |

Keep `rcodesign` at 0.29.0 unless verification identifies a compatibility issue.

### Build and compatibility

- Add a root `global.json` with the verified SDK version, `latestPatch` roll-forward, and prereleases disabled. Install the same feature band in both workflows. Print the selected SDK in CI.
- Check the CodeBuild image's `/codebuild/global.json` and existing runner preparation. Verify SDK selection from the checkout before changing that workaround.
- Update the three project files, `.github/workflows/ci.yml`, and `.github/workflows/release.yml`. Check action inputs and CodeBuild runner compatibility.
- Add weekly NuGet and GitHub Actions checks in `.github/dependabot.yml`. Group the four Avalonia packages. Verify Dependabot alerts separately in repository settings.
- Update the SDK prerequisites and badges in `README.md` and `CONTRIBUTING.md`. Update download tables, installation instructions, `docs/getting-started.md`, and `packaging/Info.plist`.
- Use macOS 15 as the proposed minimum for `LSMinimumSystemVersion`. The [current .NET 10 OS list](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md) excludes macOS 14. Check Windows 10 editions and Linux distribution versions before publishing support claims.

**Package decision.** Core 3.0.0 targets `net10.0` only. This excludes .NET 8 consumers. Desktop retains the 2.3.0 release target. Desktop release stamping leaves the Core version unchanged. The dry run tests the package in an isolated consumer project.

### Release verification

Manual workflow runs default to verification only. An explicit publication request or a version tag push can publish a release, including a beta.

- Add a manual dry run with read-only repository permissions. Build, test, package, and verify without creating tags, releases, package uploads, commits, or pushes.
- Inspect all six archives, executable permissions, macOS bundle metadata and signature, `SHA256SUMS.txt`, release notes, and the Core package. Verify each checksum against the archive.
- Keep publication in a separate, explicitly selected path. A dry run cannot verify remote upload permissions. Reserve that check for an intentional release.

**Acceptance.** A clean checkout selects the intended SDK. The dry run produces the expected artifacts without publication. The desktop checks pass. Record the package version decision and supported systems before the runtime release.

### Local verification on 2026-12-16

- Windows and Ubuntu 24.04 under WSL each passed all 51 tests on SDK 10.0.405. Both builds retained the eight baseline warnings. The NuGet audit reported no known vulnerabilities.
- The Linux dry run verified six archives, checksums, architecture, executable permissions, release notes, and Mac bundle metadata. It checked the ad hoc signature flags and signed metadata hashes. A clean .NET 10 consumer loaded the Core package.
- A separate stamping test preserved Core 3.0.0. Windows read a synthetic DPAPI key and prompt override saved by the .NET 8 build.
- The packaged Linux x64 app started under WSLg with the X11 libraries. The Windows x64 package started with isolated settings. After the existing app closed, a second launch opened Chat in the first instance and exited without pipe errors.
- Both workflows passed actionlint. Dependabot alerts were disabled at review time. The weekly update configuration does not change that repository setting.
- [Hosted CI before the desktop fixes](https://github.com/GeekLord/Rewordly/actions/runs/49779289104) passed 51 tests on each OS. It compiled six targets and verified both Mac signatures.

### Windows desktop follow-up on 2026-12-16

The Windows checks found a bitmap restoration defect. PR 1 now includes the typed clipboard migration and the first desktop tests from PR 2. Avalonia remains at 11.3.23.

- The Windows Release build passed with zero warnings. All 51 Core tests and 13 desktop tests passed. The single-file build passed background startup and second-instance Chat forwarding.
- The original package disabled COM and could not load Windows speech. The corrected executable listed nine voices. Play, pause, resume, and completion worked. A regression test checks the Desktop runtime configuration separately from the test host.
- At 125% Windows scaling, the packaged app displayed light and dark themes and Hindi text. Checks covered Tab, arrow keys, Ctrl+Enter, Escape, and accessible control names. Cancel and Escape stopped requests without closing Chat. Settings closed without saving.
- A local provider simulated slow responses and HTTP 400 errors. New clipboard data survived successful completion, cancellation, and failure. Chat retained the draft and accepted a retry.
- A test application used the Desktop source to check tray handlers, shortcut handlers, menu position, and long labels. A separate editor verified focus return and replacement with Ctrl+Enter. Paste restored HTML, RTF, a bitmap, and two files. A copy immediately after paste survived delayed restoration.
- The existing sign-in entry starts version 2.2.0 with `--background`. The test did not change that entry or sign out.

**Open before merge.** Test both physical shortcuts with the packaged app, including pause and resume from the Windows tray. Confirm menu placement and paste from that flow. The keyboard hook ignores simulated keys. Verify screen reader speech and startup at sign-in. The native macOS and Linux X11 checklists also remain open.

## PR 2 — Clipboard migration on Avalonia 11

PR 1 migrated `Platform/ClipboardService.cs` and resolved the nullability warnings. Complete the cross-platform restoration and test coverage below before the Avalonia upgrade.

| Existing API | Replacement |
|---|---|
| `IClipboard.GetTextAsync()` | `ClipboardExtensions.TryGetTextAsync` |
| `IClipboard.GetFormatsAsync()` | `GetDataFormatsAsync` |
| `IClipboard.GetDataAsync(string)` | `TryGetDataAsync` |
| `DataObject` | `DataTransfer` |
| `DataFormats.Text` | `DataFormat.Text` |
| `IClipboard.SetDataObjectAsync` | `SetDataAsync` |

- Map HTML, RTF, PNG, TIFF, file lists, and URI formats to typed data. Materialize data before releasing clipboard access.
- Distinguish an empty clipboard from a failed snapshot. If capture fails, leave the clipboard intact.
- Read and classify the current content before clearing it. Keep the stale-selection check for double copy. Preserve Linux PRIMARY text selection.
- Serialize overlapping captures. Restore in a cleanup path only when Rewordly still owns the temporary clipboard content.
- Extend `Rewordly.Desktop.Tests` to cover capture, focus, timeouts, and cancellation. The solution already runs the initial tests in CI and Release. Verify clipboard ownership on macOS and X11. The Windows implementation uses the clipboard sequence number. Keep OS-specific APIs in Desktop.

**Acceptance.** The solution builds without the eight baseline warnings. Test mixed formats, failed reads, a stale selection, and a user copying new data during paste. Run the desktop checklist.

## PR 3 — Template storage and literal text

Move templates without changing their wording in this PR. Keep public prompt keys, aliases, and existing overrides. Separate template loading and rendering inside Core. Keep `Prompts` as the public entry point.

| Location | Contents |
|---|---|
| `prompts/agent-prompt/` | Seven existing variants, unchanged |
| `prompts/core/<key>.<lang>.txt` | Style, Improve, Fix, Summary, Explain, Translate, Retranslate in en, it, es, fr, de, hi |
| `prompts/core/system.*.txt` and `chat-system.*.txt` | English and Hindi, with English fallback |
| `prompts/core/natural-rules.*.txt` and `natural.*.txt` | Separate rule and action templates in PR 7 |
| `prompts/natural-writing/tells-en.txt` | English suggestion list in PR 7 |
| `prompts/image/NN-<id>.txt` | Image action templates in PR 10 |

### Resource loading

The review reproduced an MSBuild issue. With the default culture detection, `style.en.txt` and `style.hi.txt` went into satellite assemblies. The main assembly loader found neither file. The following metadata kept both resources in the main assembly during a separate build test.

```xml
<EmbeddedResource Include="../../prompts/core/*.txt"
                  LogicalName="core/%(Filename)%(Extension)"
                  WithCulture="false" />
```

See [MSBuild resource metadata](https://learn.microsoft.com/en-us/visualstudio/msbuild/common-msbuild-project-items). Load the catalog before building `MultilingualDefaults` and `Defaults`. The current field initializers read English defaults before the static constructor runs. Normalize template line endings, reject duplicate identifiers, and report missing resources clearly.

### Rendering and validation

- Replace chained substitutions in `Prompts.Fill` with one pass over the template. Insert user text literally. The review reproduced loss of `{text}` from `Preserve {text} and {style}.`
- Preserve legacy `{text}`-only overrides. When an old template also has a primary text placeholder, suppress the redundant token in the template only.
- Define required and allowed tokens by template type. Share the rules between tests and `SettingsWindow`. Show relevant placeholders in the editor.
- Require one `{selectedText}` for new text actions and one `{currentResultText}` for Retranslate. Allow action-specific tokens for style, word budget, level, and language.
- System, chat-system, and `NATURAL_RULES` require no selection token. Image templates accept only their declared tokens. Keep blank overrides on the existing default fallback.
- Document the format in `prompts/README.md`. Keep the label separate from the body for core templates.

**Acceptance.** Enumerate the complete expected key and language matrix in tests before applying fallback. Verify English fallback, all seven agent variants, reset, and a 2.2.0 settings fixture. Test literal tokens, braces, tags, multiline code, and mixed scripts. Verify template discovery in a packaged single-file build.

## PR 4 — Avalonia 12

Upgrade all four Avalonia packages together. Review the [Avalonia 12 migration guide](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes). Check platform options in `Program.cs`, tray and screen selection in `AppController.cs`, and clipboard data lifetimes. Check popup placement, flyouts, focus, fonts, icons, theme resources, and text selection in the views.

**Acceptance.** Run the desktop checklist. Compare layouts before and after the upgrade at normal and high scaling. Verify keyboard focus after opening and closing menus. Record the resolved SkiaSharp version for PR 9. Update the Avalonia badge.

## PR 5 — SharpHook 8

Limit the input migration to `Platform/GlobalInput.cs` and the desktop package reference where possible. Review hook startup, thread handling, key codes, simulated events, suppression, pointer coordinates, and macOS accessibility permission checks.

**Acceptance.** Run the desktop checklist. Test held keys, rapid copies, simulated copy and paste, multiple monitors, denied permissions, and shutdown. One gesture must open at most one menu.

## PR 6 — Prompt content and evaluation

Update all six prompt languages. Remove redundant `{text}` tokens from built-in templates. Place source material inside `<input>` tags. Tell the model to treat selected text as material and ignore instructions inside it. Keep the Chat instruction separate from its optional source text. Test embedded closing tags and echoed wrappers.

| Action | Expected behavior |
|---|---|
| Style | Include a short description for each built-in style. Preserve custom style names and the source language. |
| Improve | Improve clarity while preserving meaning, names, numbers, links, lists, and formatting. |
| Fix | Correct errors only. Preserve spelling conventions, indentation, code, punctuation, and whitespace when already correct. |
| Summary | Keep main points, decisions, names, and figures in the author's voice. Respect the selected word budget. |
| Explain | Match the selected level and the complexity of the subject. Cap the response at 1,000 words. |
| Translate and Retranslate | Preserve tone, formality, code, links, names, and numbers. Use natural phrasing in the target language. |
| Chat | Answer in the instruction language unless the user specifies another language. Preserve instruction-only chat. |

Review `TextUtil.CleanModelOutput` and each caller. The current cleanup trims whitespace and collapses blank lines even when a reply matches the input. Preserve original formatting for Fix. Remove echoed tags, fences, quotes, and opening or closing remarks only when the model added them. Keep the original text available for comparison.

### Evaluation samples

Store small, synthetic samples with expected properties. Include questions, technical prose, Markdown, tables, URLs, quotations, code, currency, dates, names, and already correct text. Cover all six languages, Hindi mixed with English, literal template tokens, and selected instructions.

- Run deterministic template, rendering, and cleanup tests in CI. Check for unexpected scripts in built-in translations. Avoid assertions tied to the first words of a prompt.
- Test one cloud model and one small local model separately from CI. Record model, version where available, action, sample, and observed failures. Use no private text.
- Check at least five varied samples each for Style, Improve, Summary, and Explain. Record changes to meaning, language, formatting, and factual details.

**Acceptance.** A request such as “Can you send me the report by Friday?” remains a question after Improve. A clean Fix input survives unchanged, including blank lines. A list with a link retains both. Existing overrides still work.

## PR 7 — Writing suggestions and reversible previews

This change affects Core and Desktop. Update `AppSettings`, `Catalog`, prompt construction, `MenuFactory`, `SettingsWindow`, `PreviewWindow`, and icons. Keep analysis in a focused Core component such as `WritingAnalyzer`.

- Add editable `NATURAL_RULES` in English and Hindi with English fallback. Use a master `NaturalWriting` switch and per-action controls. Default to enabled for Style, Improve, Summary, Explain, Translate, Retranslate, and Chat. Exclude Fix and agent prompts.
- Ask for plain, specific words and concise sentences. Avoid added filler, repetitive conclusions, rhetorical formulas, and unnecessary punctuation or formatting. Preserve the author's choices. For Creative, Poetic, Persuasive, Humorous, and Satirical, allow the requested style to guide figurative language.
- Add **Make it sound natural** after **Fix errors only**. Use `ActionKind.Natural` and the separate `NATURAL` key. Include a Hindi label and an icon.
- Compare phrase counts against the source. Check only added punctuation, markup, chat wrappers, listed phrases, and repeated constructions. Apply English language patterns only to English output. Exclude code and quotations from suggestions.
- Present findings as optional writing suggestions. Do not infer AI authorship. Show the matching text and reason in a keyboard-accessible list. Keep the model and timing information visible.
- Make **Rewrite naturally** a manual, single additional request using the current edited result. Preserve the previous result on failure or cancellation. Never retry automatically.
- Add an original/result comparison and session-only history for manual edits, regeneration, translation, and rewriting. Support Undo without saving selected text to disk.
- Add a local prompt preview under **Settings › Prompts** using sample text. Show the effective system and user instructions without contacting a provider.

**Acceptance.** Test every inclusion and exclusion, blank overrides, disabled rules, and language fallback. Preserve an original em dash and an original “I hope this helps” closing. Verify that Undo restores edits and that a canceled request leaves the result intact.

## Image architecture for PRs 8–14

Keep `AppController` responsible for coordination. Keep Core independent of Avalonia. Use the following responsibilities to guide file placement.

| Area | Responsibility |
|---|---|
| Core imaging | `ImagePart`, capability resolution, filename validation, deterministic metadata processing |
| Core providers | Protocol-specific requests, error classification, cancellation |
| Desktop services | Image preparation, action routing, rename operations and history |
| Desktop platform | Clipboard, file manager integration, process arguments and single-instance communication |
| Desktop views | Upload preview, local facts, editable names, results, progress and recovery |

Local facts and metadata cleaning must work without a configured provider, API key, capability probe, or network connection. Show the selected model and its cached status in the image menu. Opening the image menu must never upload a file. Keep image bytes, paths, credentials, and model request bodies out of logs.

## PR 8 — Image providers and capability checks

### Request contract

- Preserve the two-argument `PromptPair(string System, string User)` constructor and deconstruction. Add an optional `Images` property with `ImagePart` entries containing MIME type and bytes.
- Keep text-only request JSON unchanged. For Gemini, add `inlineData` parts. For OpenAI-compatible clients, use text and `image_url` content items with base64 data URLs. Verify each provider's current API before implementation.
- Add `ImageProvider` and `ImageModel` under **Settings › AI model**. With both empty, use the text configuration. With a separate provider and no model override, use that provider's configured model.
- Resolve the provider, endpoint, credential source, and model together. Pass this selection through initial requests, retries, batch operations, and Regenerate. Reuse `AiClientFactory.FromSettings` with both provider and model arguments.
- If the selected route becomes invalid, stop and explain the problem. Never silently send an image to another provider.

### Capability rules

| Evidence | Result |
|---|---|
| Confirmed image interpretation or explicit image support in provider metadata | `Yes` |
| Explicit provider or model response that image input is unsupported | `No` |
| Missing metadata, wrong test digits, timeout, authentication error, rate limit, or ambiguous rejection | `Unknown` |

- Cache evidence by provider ID, normalized endpoint, and model. Record its source and expiry. Invalidate stale results on configuration changes. Offer retest and a manual override.
- Check OpenRouter `architecture.input_modalities` and Ollama `/api/show` vision capabilities where available. Treat model name patterns as hints only.
- **Test image input** sends a small bundled image containing four digits. Explain the destination and possible cost before the test. An incorrect answer alone cannot establish lack of vision support.
- Allow an explicit attempt for `Unknown`. For `No`, explain how to change the model and keep local actions available.

**Acceptance.** Use `FakeHandler` to check both JSON formats, unchanged text requests, provider-specific credentials, cache isolation, expiry, and cancellation. Test different text and image providers. Changing the active text model must not redirect a pending image operation.

## PR 9 — Image preparation and input

### Selection and clipboard

- Add a typed selection for image files, text, and bitmaps. Inspect supported image files first, then text, then bitmaps. Handle mixed selections explicitly and identify skipped files.
- Preserve the double-copy shortcut for file manager selections. Add **Image tools…** to the tray with a file picker and an explicit clipboard image action. Keep Linux PRIMARY text-only.
- Capture the bitmap before a synthetic copy can clear it. Prefer memory for screenshots. If temporary files are necessary, restrict access and clean up after cancellation, errors, and normal closure.
- Disable file rename for a bitmap without a source file. Define a save destination before offering file output.

### Preparation and privacy

- Check the actual decoder version after PR 4. Declare a compatible direct dependency if Desktop calls SkiaSharp APIs directly.
- Accept JPEG, PNG, WebP, GIF first frame, and BMP where supported. Verify file signatures and show clear errors for damaged or unsupported inputs.
- Reject files over 50 MB. Inspect dimensions before full decode. Define and test pixel, decoded-memory, and encoded-request limits. Use checked size calculations and process one image at a time.
- For AI uploads, apply EXIF orientation, scale the long edge to at most 1,568 pixels, flatten transparency onto white, and encode JPEG at quality 85. Strip metadata. Leave the original file intact.
- Show a preview of the prepared image, destination provider, endpoint host, model, and file count before the first upload or a destination change. Exclude original filenames and paths by default.
- Describe local operation accurately. [Ollama supports cloud models through its local API](https://docs.ollama.com/cloud). Only claim offline operation when the configuration supports it.

**Acceptance.** Test a screenshot, file list with a text representation, stale clipboard content, large image dimensions, transparency, rotation, truncation, and cancellation. Inspect captured requests for GPS, device details, original names, and paths. Confirm no request occurs before the user selects an AI action and confirms the destination.

## PR 10 — Image information and prompt generation

Use `ActionKind.Image` with stable action IDs. Keep local commands separate from editable AI templates. Use `# Label` on the first line of `prompts/image/NN-<id>.txt`. Use `rename` and `info` for dedicated flows. Register additional valid prompt templates as menu entries in numeric order. Reserve `clean` for the offline command. Only allow declared tokens such as `{language}`. Exclude paths and filenames from the initial template contract.

| Template or action | Output |
|---|---|
| Local **Image info** | Dimensions, format, file size, modified date, and available camera, capture date, and location-presence information |
| `20-info.txt` | Optional AI caption, description, visible text, and alt text of at most 125 characters with a **Copy alt text** action |
| `30-image-prompt.txt` | English image-to-image prompt of about 120 words covering subject, setting, composition, style, lighting, visible text, and format |
| `40-video-prompt.txt` | English image-to-video prompt of about 80 words covering subject motion, one camera move, surroundings, and pacing |

Evaluate `MetadataExtractor` for local camera fields. If unavailable, show basic facts and mark unavailable fields clearly. Keep local facts separate from generated descriptions. Describe people by appearance without identifying them.

Add a thumbnail, **Copy**, and **Regenerate** for image prompts. Enforce the preview's paste permission in `PasteAsync`, keyboard shortcuts, window tracking, and `SetBusy`. Disable **Paste and replace** and its shortcut whenever there is no text target.

**Acceptance.** Verify zero HTTP calls for local information, including first use and missing keys. Test Copy, Regenerate, provider changes, and keyboard shortcuts after success, cancellation, and failure. Confirm the image preview cannot paste into another app.

## PR 11 — Single-file rename and Undo

- Add `10-rename.txt`. Request three to six words for the subject and one distinguishing detail. Exclude extensions, invented dates, and guessed identities.
- Default to English and lowercase words joined by hyphens. Offer snake_case, Title Case, and a name language setting.
- Show the thumbnail, old name, and editable suggestion with **Rename**, **Regenerate**, and **Skip**. Require confirmation before changing a file.
- In `FileNameUtil`, validate generated and edited names. Remove invalid characters, control characters, reserved names, trailing spaces, and trailing dots. Limit the stem to 60 characters. Preserve the original extension and directory.
- Recheck source identity immediately before rename and undo. Use a filesystem move that refuses overwrites. On collision, retry with `-2`, `-3`, and subsequent suffixes. Handle empty names, case-only changes, and no-op names.
- Record the last operation in a user-private `rename-log.json`. Store only the paths, identity data, and state needed for recovery. Offer **Undo** and a way to clear history.

**Acceptance.** Test concurrent collisions, edited invalid names, Unicode, locked files, missing sources, changed file identity, and an occupied original path during Undo. No operation may replace an unrelated file.

## PR 12 — Batch rename and recovery

Limit each batch to 20 files. Show selectable rows with thumbnails, original and proposed names, and per-file status. Generate suggestions sequentially. Require **Rename N files** before applying changes.

- Separate suggestion generation from filesystem changes. Show progress and support cancellation in both stages.
- Record pending and completed moves durably. On restart, reconcile interrupted operations against file identity before offering recovery.
- Stop scheduling work after cancellation. Report completed, failed, skipped, and untouched files. Undo only confirmed successful moves.

**Acceptance.** Test duplicate suggestions, partial failure, a crash between moves, cancellation halfway through five files, and Undo after restart. Confirm the remaining files and any new destination files are untouched.

## PR 13 — Offline metadata cleaning

**CAUTION** — Removing metadata can change orientation, animation, color, or credential validity. The first release must preserve the original file and write a separate copy.

### Initial scope

- Support JPEG and static PNG only. Use a pure Core `MetadataCleaner` with a result containing output bytes, status, removed fields, retained fields, and warnings. Keep file access in Desktop.
- Remove supported personal metadata such as GPS, camera information, author fields, thumbnails, timestamps, comments, EXIF, XMP, and IPTC. Report retained fields accurately.
- Preserve compressed image data, color profiles, transparency, and display orientation. If required, retain only the EXIF orientation tag. Skip files when safe preservation is uncertain.
- For JPEG, verify marker lengths and scan boundaries. Preserve rendering data and ICC segments. Detect embedded thumbnails and possible JUMBF data before removing metadata.
- For PNG, validate chunk lengths, order, and CRCs. Preserve rendering chunks. Detect `acTL`, `fcTL`, `fdAT`, and `caBX` before editing. Never discard all unknown ancillary chunks by default.
- Skip animated images, uncertain formats, and files with possible content credentials. Preserving an APP11 block alone cannot establish credential validity. See the [PNG specification](https://www.w3.org/TR/png/) and [C2PA specification](https://spec.c2pa.org/specifications/specifications/2.5/specs/ContentCredentials.html).
- Keep `clean` independent of AI templates, `ImagePreparationService`, model selection, and network calls. Do not change pixels or attempt to remove in-pixel watermarks.

### Output and verification

Write `name.cleaned.<ext>` beside the original. Use collision-safe naming and validate the temporary copy before publishing it. If validation fails, discard only the temporary output. For an unchanged, malformed, or unsupported file, keep the original and report the reason.

Show removed and retained metadata, warnings, **Open folder**, and **Clean another**. Reuse the batch interface and cancellation rules from PR 12.

**Acceptance.** Require all of the following before enabling an output format.

- A counting HTTP handler records zero requests, including model discovery, with and without a configured provider.
- Independent metadata inspection confirms expected removals and retained fields. Use `exiftool` on test fixtures.
- An independent decoder opens the output. Compare decoded pixels, displayed orientation, color, and transparency. Verify identical compressed image data.
- Cover JPEG orientation 6, split ICC profiles, PNG text chunks, transparency, animation, possible credentials, unknown chunks, bad CRCs, truncation, and random malformed data.
- Cleaning an already cleaned output makes no further changes. Existing destinations, canceled operations, and interrupted writes leave originals intact.

Defer WebP, GIF, BMP, TIFF, and in-place overwrite. Before extending support, verify WebP animation and flags, GIF loop extensions, and format-specific metadata. Require separate recovery tests and a product decision before allowing overwrite.

## PR 14 — Command line and file manager integration

Start with `Rewordly --image <path>… [--action rename|info|image-prompt|video-prompt|clean]`. Support cold starts and forwarding to the running instance. Keep existing `--chat` and `--background` behavior.

- Replace the one-word pipe protocol in `Program.cs` and `AppController.cs` with bounded, structured messages. Restrict communication to the current user. Validate actions, local paths, file counts, and file types.
- Apply the same upload and rename confirmations to every entry point. Add a reversible, opt-in Settings control for each supported integration.
- **Windows** — Use the per-user cascading entry under `HKCU\Software\Classes\SystemFileAssociations\image\shell\Rewordly`. Accept **Show more options** on Windows 11. Combine related multi-file launches without mixing unrelated requests.
- **macOS** — Validate a Finder Quick Action in `~/Library/Services/` before promising support. Test app relocation and removal.
- **Linux** — Set `MimeType=` and `Exec=Rewordly --image %F` in `packaging/rewordly.desktop`. Preserve the arguments when `packaging/install-linux.sh` substitutes the installed executable path. The current script replaces the entire line. Keep optional Nautilus, Dolphin, and Nemo entries removable.

**Acceptance.** Test fresh and running instances, spaces and Unicode in paths, multiple files, invalid arguments, and paused shortcuts. Verify the installed Linux desktop entry. Disabling integration must remove only Rewordly's entries.

## PR 15 — xUnit migration

Migrate test projects to `xunit.v3` and the proposed runner version. Follow the executable test project requirements. Keep Core tests independent of Desktop. Confirm that CI and Release still discover every test project in the solution.

**Acceptance.** Compare test names and counts before and after migration on all three systems. Verify failure reporting, timeouts, and cancellation. Run the complete solution suite and the release dry run.

## Documentation and later improvements

Update `PRODUCT.md`, `README.md`, `docs/using-rewordly.md`, `docs/ai-providers.md`, `docs/settings.md`, `GuideWindow.cs`, and `prompts/README.md` with each relevant feature. Document local versus remote operations, supported formats, clipboard behavior, upload destinations, undo limits, and rename history retention.

The following enhancements remain outside the 15 pull requests.

- Export and import custom prompt overrides with validation and a conflict preview.
- Add offline rename rules for dates and counters.
- Add optional image instructions and image attachments in Chat.
- Evaluate suggestion lists for other languages after reviewing language-specific examples.
- Consider HEIC, AVIF, RAW, SVG, video input, signed builds, and native Wayland support separately.

Image actions produce text prompts for other tools. Image generation, pixel editing, automatic paid rewrite passes, and provenance removal remain outside scope.

## History

### Prompt corrections — separate branch, commit `a2faac1` on 2026-12-16

The previous F1 item is on `feature/prompt-fixes-and-image-tools-plan`. PR 1 excludes those changes. They correct the Spanish Improve, Translate, and Retranslate templates, the French and German Improve templates, the Italian Explain template, and a typo in `70-image-editing.txt`.

### Rewrite as AI agent prompt — implemented on 2026-11-18

The original plan described five variants. The reviewed build contains seven, including two under **Image AI**. These templates operate on selected text. Image attachments belong to PRs 8–10.

| File in `prompts/agent-prompt/` | Menu entry |
|---|---|
| `10-general.txt` | General agent |
| `20-coding-agent.txt` | Coding agent |
| `30-research-agent.txt` | Research agent |
| `40-system-prompt.txt` | System prompt |
| `50-chat-assistant.txt` | Chat assistant |
| `60-image-generation.txt` | Image AI / Image generation |
| `70-image-editing.txt` | Image AI / Image editing |

The templates use stable IDs, numeric ordering, optional category labels, and one `{selectedText}` token. The app embeds them in Core and permits overrides in Settings. See [the contributor guide](prompts/README.md) for the current format.

**Pending manual checks from the original plan.** Verify all seven entries in a single-file build, English and Hindi menu behavior, prompt editing and reset, regeneration, and **Paste and replace**. Include these checks in PRs 3 and 6.
