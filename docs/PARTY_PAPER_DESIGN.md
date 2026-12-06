# Party-paper visual system

Implemented 2026-12-04 across the Next.js browser client and Unity 6000.6.10f1 Android runtime UI. This supersedes the earlier blue-retro appearance; historical release evidence still describes the builds it originally validated.

## Shared tokens

| Role | Value | Use |
| --- | --- | --- |
| Green | `#015D47` | Main backgrounds, table |
| Orange | `#FD550A` | Primary actions, branding, card backs |
| Lime | `#E0F354` | Active seats, announcements, highlights |
| Vanilla | `#FFF3DC` | Cards, fields, paper surfaces |
| Ink | `#172C24` | Text on orange/vanilla, outlines, offset shadows |
| Deep surface | `#064333` | Dark appearance panels |
| Hover | `#FF752F` | Primary hover |
| Pressed | `#FF641F` | Primary press; dark ink remains readable |
| Disabled | `#BFC4AE` / `#38463E` | Muted surface / readable text |
| Warning | `#FF946B` | Deadline/error highlight |
| Red suit ink | `#A12B08` | Hearts and diamonds on vanilla |

Source tokens live in `web/src/index.css` and `client/Alzheimer.Client/Assets/Scripts/UI/GameTheme.cs`. Browser light mode uses vanilla panels, dark mode uses deep green panels, while both retain the green table. The Unity client retains its existing single appearance mode.

## Typography and assets

The typography refresh uses Fredoka for display text, DM Sans for Latin body text, and Playpen Sans Arabic for Arabic and mixed Arabic/English text. Web WOFF2 subsets and Unity static TTF weights are bundled locally with their SIL Open Font Licenses; runtime font requests are not made. CSS chooses Arabic glyphs by language and script-aware fallback, while Unity selects the matching static Arabic weight for Arabic content and retains its existing contextual shaping and bidirectional text handling. Font loads are cached, and Unity falls back to bundled family weights before its last-resort system font. Card rank/suit labels in Unity intentionally retain the dedicated symbol-capable font.

`web/public/images/alzheimer-party.svg` is the canonical vector emblem: an expressive heart card, orange diamond card and lime star. Run `cd web; node scripts/generate-theme-icon.mjs` to rasterize all existing Unity icon assets and the browser PNG. The old `alzheimer-blue.svg` URL serves the new artwork for compatibility. The Unity source filename `AlzheimerBlueAppIcon.png` remains to preserve its existing asset GUID and build-hook references; its pixels are the new design. Adaptive foreground/background and legacy fallback sources match. Existing `.meta` references and serialized scenes are preserved.

## Physical components

Pill buttons use ink outlines, solid offset shadows and a short press displacement. Unity generates reusable antialiased rounded sprites with nine-slice borders at runtime; no square images masquerade as rounded buttons. Press movement affects only the label, preserving hit targets and layout. Browser paper panels use asymmetric radii, and landing instruction cards have restrained alternating rotations. Decorative Unity menu cards and paper backdrops do not intercept taps.

Cards remain unrotated during normal play, keep their ranks/suits visible, and retain existing privacy and gesture flows. Card frames emit border geometry only, so opaque outline effects cannot cover revealed faces. The table keeps decoration quiet, with active states and countdowns carrying the hierarchy. Existing reduced-motion settings and browser system motion preferences remain effective.

## Visual review and reproduction

Browser Playwright scenarios export desktop, landscape, portrait, 10-player, light/dark and Arabic screenshots under `web/test-results/`. Unity menu `Alzheimer/Design/Export Landscape Previews` exports temporary offscreen previews to `builds/design/`; it creates preview scenes and does not rewrite game scenes. Batch equivalent (omit `-nographics` for rendering):

```powershell
& $unity -batchmode -quit -projectPath "$repo/client/Alzheimer.Client" -executeMethod Alzheimer.Client.Editor.PartyDesignPreview.Export -logFile "$repo/builds/party-preview.log"
```

Preview scenes show the disconnected state, not live device acceptance. Commands and final verification results are recorded in `DEVELOPMENT_ROADMAP.md`.
