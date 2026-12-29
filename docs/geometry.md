# Render, Collision, and Viewport Geometry (P2.2 / KI-10)

**Status:** Implemented for the headless validation gate on 2026-12-29. See `tests/CharacterizationTests/GeometryTests.cs` and [testing.md](testing.md).

## Collision policy

- **Default:** `CollisionSettings.Mode == CollisionMode.Circle`.
- **Legacy demo toggle:** `CollisionSettings.Mode == CollisionMode.LegacyPerPixel` keeps the original per-pixel intersection, including its quirks: unscaled/unflipped rectangles, full texture bounds, and `(int)` position truncation.
- Default circle collision uses `CollisionGeometry.GetCircle`: the circle is inscribed in the scaled render bounds (`radius = min(renderedWidth, renderedHeight) / 2`), centered on the rendered bounds. Touching circles do not collide (`distance² < (rA + rB)²` is required).
- `character.getRenderBounds()`/`getHitboxCircle()` and `BulletGeneric.getHitboxCircle()` expose the common geometry. `BulletEmisor` now sets `scaling = 0.15f` in its constructor and draws through the `character` virtual contract, so collision and drawing use the same scale.
- `Player.Draw` and `BulletEmisor.Draw` override `character.Draw`; drawing through a `character` reference now dispatches to derived drawing.

## Viewport policy

- `GameState` keeps `mainFrame` derived from `GraphicsDevice.Viewport`; `RefreshViewport()` updates it and invokes `OnViewportChanged(Rectangle)` only when dimensions change.
- `GameStateManager` calls `RefreshViewport()` before screen Initialize/Update/Draw paths, so fullscreen/resolution changes propagate to state layout.
- `sceneLoader` forwards viewport changes to `Player.UpdateViewport`, updating horizontal wrap bounds and vertical base position.
- `Menu` recomputes option layout on viewport changes.

## Scope notes

- Off-screen checks retain the existing position-based thresholds (`utils.Isoutofscreen`) but now use the refreshed `mainFrame`.
- `character`/`BulletGeneric` sprite assets loaded through `ContentManager` remain content-manager owned. Directly created menu/dialog textures remain owned by those states (KI-08).

## Validation

- `GeometryTests` covers render bounds/circles at `0.15` and non-unit scales, flip invariance, emitter scale/draw/hitbox dispatch, polymorphic player drawing, and viewport refresh updating `mainFrame`, player base and battle off-screen removal (4 tests; 99 total).
- Legacy per-pixel behavior and the default circle policy are covered in `CollisionTests`.
