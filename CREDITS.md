# Credits and disclosure

## Project assets

| Material | Source | Notes |
| --- | --- | --- |
| Light Interceptor, Heavy Tank and Arena Floor illustrations, plus the new Light/Heavy frame variants | AI image generation | Five generated PNGs across `Assets/_Game/Art/Generated/` and `Assets/_Game/Resources/CORE_SHIFT_Art/`; the new pair loads at runtime and appears in the title dossier. |
| Arena grid, outlines, status bars, effects and motion | CORE SHIFT project code | Procedural lines and pooled effects; custom emissive shader, radial spawn reveal, sprite pulses, squash, recoil, hit flash, typewriter text and panel transitions. |
| UI layout, copy and color system | CORE SHIFT project code | Runtime-built neon arcade interface; **SIGNAL HIJACK**. Editable reference: [Figma](https://www.figma.com/design/M9qDaDQAm2aXa5TUXXsKHh?node-id=9-39). |
| Display typeface | Oswald by Vernon Adams, Kalapi Gajjar and Cyreal | Included with FloatingTextEngineLite; SIL Open Font License 1.1, noted in `Assets/BlackMassSoftware/FloatingTextEngineLite/LICENSES/Third-Party Notices.txt`. |
| Signal burst texture and UI shader | All In 1 Sprite Shader by Seaside Studios | `splotch.png` and `UIStencil.mat` are used by the UI. Package documentation is under `Assets/Plugins/AllIn1Assets/AllIn1SpriteShader/`; follow the asset's included terms for redistribution. |
| UI and impact animation | DOTween by Demigiant; PrimeTween; Feel by More Mountains | Used for button/panel motion and Countershift impact feedback. These are third-party software dependencies; consult their included/vendor license terms. |
| Music loop and original baseline SFX | `Tools/generate_core_shift_audio.py`, `Tools/generate_core_shift_extra_audio.py` | Locally synthesized WAVs retained as runtime fallbacks. |
| Gameplay SFX and operator callouts | ElevenLabs `eleven_text_to_sound_v2` and `eleven_v4`; voice: Henry - Conversational, authoritative. | Ten replacement SFX and eight English gameplay callouts are included in `Assets/_Game/Resources/Audio/ElevenLabs/`. |
| WebGL loading page and `TemplateData` | Unity default WebGL template | Included in the local build output. |
| Game code and design | CORE SHIFT project | Original project content; the distribution license has not yet been selected. |

## AI disclosure

AI assistance was used to draft parts of the design, gameplay code, UI art direction and documentation. All five robot/arena PNGs listed above are AI-generated images. ElevenLabs generated the ten gameplay SFX replacements and eight English operator callouts; local Python-synthesized audio remains as fallback. The fresh WebGL package was built with Unity `6000.6.8f1`; its new audio mix has not been auditioned in Unity.
