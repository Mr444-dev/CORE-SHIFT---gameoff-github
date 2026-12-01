# CORE SHIFT audio cues

## Runtime assets

ElevenLabs WAVs live in `Assets/_Game/Resources/Audio/ElevenLabs/`. The audio manager prefers those clips and falls back to the original locally synthesized SFX in `Assets/_Game/Resources/Audio/`. The arena music loop remains the original local WAV.

The operator callouts use one English voice (Henry - Conversational, authoritative) and stay in a separate 2D voice channel. A callout does not interrupt another callout except for low energy, Countershift, round start, tutorial start, and round results. Threat callouts have a seven-second cooldown. Common HUD status changes remain text-only.

## Sound effects

| Asset | Game event |
| --- | --- |
| `SFX_UIConfirm.wav` | Start, pause, resume, and confirmation actions |
| `SFX_Warning.wav` | Nearby enemy attack telegraph |
| `SFX_Spawn.wav` | Robot arrival |
| `SFX_Transfer.wav` | Taking control of a robot |
| `SFX_Countershift.wav` | Successful Countershift |
| `SFX_LightShot.wav` | Light-frame weapon fire |
| `SFX_HeavyShot.wav` | Heavy-frame weapon fire |
| `SFX_Impact.wav` | Projectile hit |
| `SFX_LowEnergy.wav` | First entry into low-energy state |
| `SFX_RoundEnd.wav` | End of a round |

## Operator callouts

| Asset | Spoken line | Trigger |
| --- | --- | --- |
| `VO_Tutorial.wav` | “Aim at a robot. Shift into it to take control.” | Tutorial start |
| `VO_ArenaStart.wav` | “Arena link stable. Survive the shift.” | Round start, including the tutorial-to-round transition |
| `VO_Threat.wav` | “Incoming attack. Countershift now.” | Nearby enemy starts an attack telegraph |
| `VO_CoreShift.wav` | “Core shift confirmed.” | Successful ordinary takeover |
| `VO_LowEnergy.wav` | “Energy critical. Take another frame.” | Controlled frame enters low energy |
| `VO_Countershift.wav` | “Countershift confirmed. Bonus fifty.” | Successful Countershift |
| `VO_Victory.wav` | “Shift complete. Sector secured.” | Round completed |
| `VO_Defeat.wav` | “Core lost. Rebuild and re-enter.” | Core lost |

## Generation and verification

SFX were generated with ElevenLabs `eleven_text_to_sound_v2`; speech uses `eleven_v4`. FFmpeg converted the returned MP3 files to leveled 44.1 kHz WAVs and trimmed the SFX to gameplay-friendly lengths. Unity was not opened for this change, so playback balance, import behavior, compilation, and the complete gameplay flow remain unverified.
