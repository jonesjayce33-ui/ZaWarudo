# ZA WARUDO time stop (untested source, not yet compiled)

## Build (GitHub, free)
1. Create a repository and upload these files, keeping the folders (including `.github`).
2. Open the Actions tab, wait for "Build mod", and download the `ZaWarudo-mod` artifact.
3. If the build fails, send the error log back for fixing.

## Install on Quest 2
Unzip, then copy the `ZaWarudo` folder (ZaWarudo.dll + manifest.json) to
`Android/data/com.Warpfrog.BladeAndSorcery/files/Mods/`

## Test (back up your save; disable other mods)
Press the alternate-use button on both hands at the same time. Repeat to resume.
1. Enemy stops moving and attacking, then recovers.
2. A thrown weapon hangs in the air, then keeps flying.
3. You can still move, grab and swing.
4. An enemy killed while frozen falls on resume.

## Known limits
No spell wheel entry, sound or visuals. Spells and projectiles that are not items are not frozen.
