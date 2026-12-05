# Migration invariants

- Preserve `prototype/` and the bytes of original assets. Temporary tools and decompilation belong in `work/`.
- PC implementation uses C#/.NET. Keep simulation and resource parsing independent of Windows Forms and drawing APIs.
- Read original sprite rectangles and anchor points from the resource index. Use nearest-neighbor rendering, never substituted artwork.
- Keep world coordinates, camera zoom, DPI and interface scale separate. Keyboard and mouse must use the same command validation.
- Distinguish recovered original behavior from provisional PC implementation. Do not call imported mission files fully playable campaigns.
- Keep resource importing reproducible and validate paths, sizes and hashes.
- Run `pc-port/scripts/check.ps1` for changes to simulation/importing. Run `pc-port/scripts/smoke.ps1` and inspect images for rendering changes.

