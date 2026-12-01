# CORE // SHIFT

A 2D arena game for Game Off 2026: SHIFT. Your current robot is running out of energy. Take control of enemy robots to keep fighting, and shift during their attack warning to steal a shot and turn it on the enemy.

## Last generated build

A fresh WebGL package was built successfully from `Assets/_Game/Scenes/Main.unity` with Unity `6000.6.8f1` on 2026-12-01. Unity's Build Report returned `Succeeded`.

- WebGL archive: `Build/CORE_SHIFT-WebGL.zip`
- Unpacked WebGL output: `Build/WebGL-Contest/`

The archive contains 17 files (27,665,530 bytes) and includes the current Countershift, UI, generated art, combat effects and sound cues. The loader, framework, data and WebAssembly files are under the nested `Build/` folder. This package has not been launched or checked in a browser.

## Current visual direction

The current source is a neon cyberpunk arcade: a dark generated arena floor, cyan and magenta perimeter lights, a fine grid, emissive robot art, attack telegraphs and a scanline treatment. Light and Heavy frames use separate generated illustrations with team-colored glow, hit flash, recoil, hover, squash, a radial shader spawn reveal and shift pulses. The title, training, HUD, pause and results screens use the **SIGNAL HIJACK** interface with Oswald display type, staggered text reveals and animated frame dossier cards. The editable design board is [CORE SHIFT UI in Figma](https://www.figma.com/design/M9qDaDQAm2aXa5TUXXsKHh?node-id=9-39).

The runtime uses DOTween for button and text feedback, PrimeTween for panel motion, Feel for Countershift feedback, a custom sprite-emission shader and pooled combat effects. The All In 1 Sprite Shader splotch asset supplies the signal burst. Third-party source packages are not mirrored in the public source; see [THIRD_PARTY_DEPENDENCIES.md](THIRD_PARTY_DEPENDENCIES.md).

Five AI-generated illustrations are included: Light Interceptor, Heavy Tank and Arena Floor in `Assets/_Game/Art/Generated/`, plus a fresh Light/Heavy frame pair in `Assets/_Game/Resources/CORE_SHIFT_Art/`. The pair loads at runtime, replaces the older frame art for gameplay, and appears in the title-screen dossier cards. Procedural motion and effects are implemented in code; the project does not contain sprite-sheet animation clips.

## How to play

- Start: click **Start** on the title screen.
- Move: **WASD** or arrow keys.
- Aim: mouse.
- Fire: hold the left mouse button.
- Take over the highlighted robot: press **Left Shift** or **Space**.
- Frame ability: press **Q**. Light dashes; Heavy braces and reduces incoming damage.
- Pause/resume: **P**, **Escape**, or the on-screen button.
- Retry: **R** or **Retry** on the results screen.
- On the title screen, click **VISUALS: STANDARD/REDUCED** for reduced motion and effects, or **GRAPHICS + AUDIO** for the UI Toolkit settings panel. The panel controls audio, post FX, render scale, quality, fullscreen and reduced motion.

Survive the 90-second round. Light bodies move quickly, flank and fire precise shots; their Q ability is a short dash. Heavy bodies move more slowly, resist 20% of incoming damage, fire a three-shot spread and can brace with Q for 0.85 seconds. Controlled bodies lose energy over time, and a takeover preserves the target's remaining energy. Shift into a target during its thick red attack telegraph to cancel the locked shot and counterfire toward the cursor. Every 30 seconds the threat phase increases enemy pressure; random Grid Surges damage every body caught in a marked red zone, while Energy Relays restore energy if you reach their cyan ring. A successful Countershift earns 50 points; eliminations earn 100. The results screen shows Countershifts and the best score saved on this device/browser.

## Open and build

1. Install Unity `6000.6.8f1`, Web Build Support, and the separately licensed packages listed in [THIRD_PARTY_DEPENDENCIES.md](THIRD_PARTY_DEPENDENCIES.md).
2. Open `Assets/_Game/Scenes/Main.unity`.
3. With WebGL Build Support installed, the editor creates and activates the Web profile on project load. Use **CORE SHIFT > Setup Web Build Profile** to retry or repair it.
4. Use **CORE SHIFT > Build WebGL** to create the browser build under `Build/WebGL-Contest/`.

`Assets/Scenes/SampleScene.unity` remains as template content and is not the game scene.

## Known gaps

- The latest Unity Build Report succeeded and C# compilation did not fail. Unity's Editor console still has 7 error entries and 73 warnings, including a missing `Unity.Collections.LowLevel.ILSupport.dll` path and URP `TraceVirtualOffset.urtshader` host-type errors.
- The game has not been launched from this final package or checked in a browser. A full tutorial, combat, and 90-second round pass has not been completed.
- Browser keyboard focus, balance, and performance have not been checked or profiled.
- The ten ElevenLabs SFX replacements and eight English operator callouts are in the package, but the new mix has not been auditioned in Unity. The music loop and original SFX remain as locally synthesized fallbacks.

## AI use

AI assistance was used to help draft the design, gameplay code, visual direction and project documentation. The five robot/arena illustrations are AI-generated image assets. ElevenLabs generated the ten gameplay SFX replacements and eight English operator callouts; the music loop and fallback SFX were synthesized locally. See [CREDITS.md](CREDITS.md) for the asset and disclosure notes.
