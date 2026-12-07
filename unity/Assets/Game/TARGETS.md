# Peekaplate: Neon Rain Market — targets

Sources: GDD = `NimbleFox/Design/glimmer-plate/GDD.md` (v0.1.0), look = `look-neon-rain-alley` (the creator's chosen look), UI = `references/ui/` targets, assumption = decided while building.

## Look
- Night-ink/indigo darkness, wet violet-blue cobbles, magenta and cyan neon, lantern red and amber, the yellow raincoat as the brightest warm point. (look, GDD)
- Light only from local sources; every lamp, lantern, sign and lit window has a tinted reflection streak on the wet street; steam glows cyan and magenta; diagonal rain everywhere. (look, GDD)
- Orthographic three-quarter view, pixel-perfect integer upscale `s = max(1, floor(H/240), ceil(W/640))`. (GDD)
- UI is the noren cloth: cream panels hung from a wood rail, dyed flaps per restaurant, Jersey 10 / Jersey 20, nothing in the UI glows. (GDD UI)

## Feel
- Walk 72 px/s, 8-way, 80 ms to full speed, 60 ms to stop; walk frames 125 ms; bump after 0.25 s pushing a wall, once per 0.5 s of free movement. (GDD)
- Camera smoothing 0.15 s with 12 px look-ahead, clamped to the map. (GDD)
- Click/tap to walk: A* 8-way with no corner cutting, line-of-sight smoothing; gold ring, red ring + bump when unreachable; dropped after 0.6 s without progress. (GDD)
- Overlays open in 180 ms and close in 140 ms; toasts 2.5 s; dialogue types at 40 chars/s. (GDD)

## Experience
- Title → gate walk-in → walk hint → interact hint at the first thing in reach → three restaurants stamped → finale; 12 hidden finds to keep wandering. No fail state. (GDD)
- Restart from Pause clears stamps, finds, Tasting List, outfit and the finale flag and returns to the title. (GDD)

## Scope
- States: Title, Entering, Explore, Sitting, Dialogue, Menu (list/detail), Kiosk (Wardrobe/Market Guide/Passport), Passport, Tasting List, Map, Finale, Pause (+Controls, +Restart confirm), rotate prompt. (GDD)
- 3 restaurants (4/5/6 sample dishes), 12 finds, kiosk wardrobe 4 coats × 2 hats, 3 benches (2 sittable), vending machine, 4 walkers, 3 chefs. (GDD)

## Platform
- Desktop keyboard + mouse; phones in landscape with floating joystick, Action and Pause; touch controls only after a touch; portrait shows the rotate prompt. (GDD)
- Progress lasts only while the page stays open. (GDD, platform)

## Brand name update (request, 2026-11-16)

The title, gate, kiosk and XR order ticket use the exact name “Peekaplate”; displayed order numbers start PP-. This overrides the design package’s Glimmer Plate service name. The application title also reads Peekaplate. Existing restaurant names, art, controls and code formats retain their behavior.

## 3D pixel-art look (request, 2026-12-05)

"Original 3D pixel-art cyberpunk night market with chunky low-poly geometry, pixelated textures, limited colors, atmospheric rain, and handcrafted exploration." Target: `NimbleFox/Look/look-3d-pixel-alley.jpg` (the chosen look redrawn as 3D pixel art).
- Perspective camera 42° down, low-resolution render (~270 lines) shown with hard pixels, 14 levels per channel with light ordered dithering. (request)
- Buildings are low-poly blocks from the map's solid cells with the facade tiles; rooftops carry low-poly clutter; blocks between the camera and the player's street are cut down to plinths. (request, assumption)
- Every package light is a point light; the wet street mirrors the scene in streaks; rain falls through the 3D street. (look, request)
- UI: the receipt-slip reskin in `NimbleFox/UI/DESIGN.md`. (UI designer)

## Controllable street camera and modeled storefronts (request, 2026-12-05)

- The world camera orbits through a complete turn, tilts from a low street view to a high view, and zooms without changing world coordinates. Desktop players can use either mouse or keyboard. Landscape touch players can drag on the right and pinch without stealing the left joystick or triggering click-to-walk. (request, assumption)
- Movement follows the camera. A click or tap follows the visible street or selects a visible shop, with no route from a sky click. Camera input stays on the street and keeps its angle across district travel. (request, assumption)
- Each of the seven shops has modeled roof or canopy, counter, interior and signature props in the existing palette. Existing animated chefs and neon emblems stay in their windows or mounts; steam rises from the modeled cookware. Menu, collision and stamp progression match the existing market. (request, GDD)
