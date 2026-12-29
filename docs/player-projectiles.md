# Player Input and Projectile Motion (P2.3 / KI-11, KI-12)

**Status:** Implemented for the headless validation gate on 2026-12-29. See `tests/CharacterizationTests/PlayerProjectileTests.cs` and [testing.md](testing.md).

## Player

- Both constructors share `InitializePlayer`: `bullets` is always non-null and common state is initialized once; custom-position players start grounded only when at/below the base line.
- **Horizontal movement:** left/right or gamepad stick moves at `MoveSpeed = 300 px/s`; edge wrap thresholds remain at `-200` and `screen_width - 50`.
- **Jump:** triggered on a **new jump press** while grounded (keyboard `Z` or gamepad A). `JumpSpeed = 900 px/s`, `Gravity = 2000 px/s²`; vertical integration is `y += v*dt + 0.5*g*dt²`, `v += g*dt` and clamps to `posbase`, giving equivalent positions across update rates. Holding jump does not re-trigger; releasing and pressing again after landing does.
- **Fire:** triggered on a **new X press**, `FireCooldown = 0.2s`, maximum 4 active player bullets. Holding X does not repeat-fire; a press during cooldown is rejected.
- **Life:** starts at `4`; Game Over occurs at `life <= 0`; restart in Game Over resets to `4`.
- **Fullscreen chord:** `InputEdges.FullscreenChordJustPressed` fires once per Alt+Enter press in `Startup`; Menu fullscreen selection acquires its input lock so held Z cannot repeat.
- **Viewport changes:** `Player.UpdateViewport` updates horizontal wrap, `posbase` and keeps grounded players on the new floor.

## Projectiles

- `BulletGeneric` constructor initializes `pos` from its constructor argument.
- Enemy bullets orbit for `OrbitDuration = 4s` around `emitter + OrbitCenterOffset (14 px)` with radius `30 px` at `120 deg/s`. Angles are stored in degrees and converted with `MathHelper.ToRadians`; position is computed continuously from elapsed time and stays continuous across 360° wrap.
- After 4 s the bullet captures a fixed direction toward the player (`sign(player - pos)` per axis) and travels at `FiredSpeed = 480 px/s`; leftover time in a large frame delta is applied immediately so a single large step matches smaller steps.
- `PlayerBullet` moves upward at `Speed = 540 px/s` using elapsed time.
- `BulletEmisor` spawning remains interval-based and uses the initialized bullet position at the emitter.

## Validation

`PlayerProjectileTests` adds 7 deterministic tests: both constructors, jump edge/frame-rate equivalence, fire edge/cooldown/cap, zero-life Game Over/restart, fullscreen chord edges, enemy orbit/fired motion equivalence/wrap, and player bullet motion (106 total).
