# Handoff: extending the Lumina film

For the session that writes the next chapter of Lumina. Read this first, then [samples/Lumina/README.md](../../samples/Lumina/README.md): it has the shot list, the story and the reasons behind the tricks.

## Where the film stands

- **Length:** Lumina runs 121 s (0–16 s opening, 16–87 s on the moon, 87–121 s under the sea).
- **The last chapter's request is done.** It asked for:
  - flora over the whole moon, in uneven colonies of trees, fungi and crystals;
  - an "ocean" over much of the southern hemisphere;
  - the journey from the crane-out to the shore, with the manta flock following;
  - the dive into fog, a deep canyon with sea life, and the helmet lamp coming on in the dark;
  - the end in front of a portal in the canyon wall;
  - about 1/4 of the shots in first person.
- **Commits:** that work is in e63b95a, 2c85ff5 and 4b7b60c. 1f260ce later turned `ClassicTextureLight` off for Lumina.
- **The next chapter starts at 121 s,** in front of the portal (`Depths.cs`, the `Portal()` and `PortalWall()` parts). The astronaut and the creature are swimming side by side there and the lamp is on.
- **The film is generated, not edited by hand.** All of it is C# in `tools/Lumina`, and running the tool rewrites `samples/Lumina/Lumina.ani` and every texture.

## Ground rules from the user

- Commit only when asked, with a sensible message. Never push unless asked.
- Deploy only when asked. A deploy is the zip in `out\` and the folder `out\dist\Overbryce`.
- Download nothing without asking. Lumina's textures are painted in code or taken from `DIP/SCENES`, and the README says so.
- Before each commit the build must have 0 warnings and all tests must pass.
- `kaggle/CLAUDE.md` belongs to another project and does not apply here.

## How the scene is built

```powershell
dotnet run --project tools\Lumina -c Release
```

The tool prints the number of colonies and plants, the route lengths, the number of key states, the size of the file, and how close the lander comes to the camera in the fly-by.

`Program.cs` runs in two passes.

1. **Camera sampling.**
   - Every camera is sampled every 0.1 s: where it stands and what it looks at.
   - The jungle (`Planet.GrowFlora`) is then grown so that no plant blocks those sightlines and no low camera flies through a plant (`Planet.Keepout`).
2. **Key states.**
   - `Intro`, `Story` and then `Depths` each add key states with `Build(t, offset)`.
   - `Culling.Apply` drops every scenery group that no camera sees between one key state and the next.
   - `AniFile.Save` writes the file.

### The model you work in (Overbryce limits)

- **Shapes:**
  - sphere, cone, disk, box, rectangle, triangle and torus;
  - `MeshElement`, a Bézier patch of at most 4096 control points, made with `Kit.Mesh`;
  - `PolyMeshElement` (new in 2.4, made by the Blender import), indexed triangles. Lumina doesn't use it yet. You may, if a shape really needs it: see `docs/ani-format.md`, "Polygon meshes".
- **No scale on elements or groups.** To scale a subtree, `Kit.Scale` multiplies the positions and sizes.
- **A group rotates first, then translates.** A joint is a translated group with a rotated group inside it, and that is how all the rigs are built (see "Hierarchical motion" in the README).
- **At most 8 lights in a key state.** A test checks this.
- **Textures:**
  - One texture per element, a BMP.
  - Pure white texels are transparent: the outlines of the ferns, flowers, badge and rings use this.
  - A torus's texture is sphere-mapped and follows the view, so a spinning torus looks still. Use textured disks for anything that spins.
- **Far plane at 100.** The opening's sky sphere travels with its camera for this reason.
- **Fog:** `scene.FogMode`, `FogColor`, `FogStart` and `FogEnd`, per key state. Beyond the fog the black clear colour shows through, so `Depths` puts a large glowing sphere in the fog's colour around everything (`HlbkaPozadie`).
- **Motion:** whole-scene key states, joined by a time-aware Catmull-Rom spline per element. An element is matched across key states by its name.
  - **Names must be unique in each key state.** A test checks this.
  - **To restart an element somewhere else at a camera cut, do one of these:**
    - Rename it. The manta flock does this, with a key state one frame before the cut.
    - Make a *motion boundary*: in `Program.cs`, `Rest()` both key states at the cut, so no spline reaches across it. The cut into the depths does this, so the astronaut and the creature keep their names.
- **Key-state density:** 0.04 to 1 s apart, denser where the motion is fast; 0.5 s in `Depths`. Too sparse and the spline overshoots: on a moon, things sink into the ground or a camera passes through a plant.

### Writing a chapter: copy how `Depths.cs` is laid out

`Depths` is the template for a new world:

- `public const float Duration`
- `KeyTimes()`: the key-state times; you can add extra times locally, as the lamp's flicker at 18.6–18.8 s does
- `Build(t, offset)`: one `Scene` named after its time, with `AniTime = t + offset`
- `Sample(t, offset)`: returns a `Culling.Shot` for the active camera
- `Cullable`: the bounding spheres of the scenery that may be left out

Inside `Compose()`:

- Add opaque elements first and translucent ones last: transparency is drawn in order.
- The cameras come before anything that depends on where the active camera is, such as the lamp's beam.
- Every key state needs an active camera; a test checks this. Cuts are made by switching which camera is active.

**Helpers in `Kit.cs`:**

- `Mat` for a lit material; `Glow` for self-lit things, which cast no shadow and bloom in the modern renderer when `glow` is above 1; `Glass` for refraction.
- `Light`: for spots, `cutoff` and `exponent` set the beam, and `dir` gives the spot direction in alpha/beta/gamma.
- `Anchor(a, s)` stands a group on the moon: its local Y is the surface normal. `Aim` points a camera at a target.
- `Smooth`, `Ramp`, `Window` and `Wave` set the timing. `Rnd` gives deterministic randomness, so the jungle is the same on every run.
- `Unwrap` keeps angles from `atan2` continuous. Call `Kit.ResetUnwrap()` before you build again from the start.

**Steps for a new chapter.** If it is a new world, for example beyond the portal:

1. Write a class like `Depths`.
2. In `Program.cs`, after the depths, call `Rest()` on the last key state, append the new key states with `offset = Intro.Duration + Story.Duration + Depths.Duration`, and `Rest()` the first new one.
3. Add its `Sample` shots, including the off-grid key times, before `Culling.Apply`. Pass its `Cullable` dictionary in as well.
4. Update `tests/Overbryce.Core.Tests/LuminaSampleTests.cs`: `EndTime`, and a test for the new cut like the one for `HlbkaPozadie`.

### First-person shots

`KamPrilba` sits in the astronaut's head group, so it turns with the head. The previous chapter used it for about 1/4 of the shots, the target the user set. Check each first-person shot for parts of the suit, the creature or the beam cone filling the lens. The beam is left out where the camera is inside or right beside it.

### Things that went wrong before (check for them)

- **Something passing too close to a low camera.** At the shore the mantas crossed past the shallows camera and filled the frame (4b7b60c). Measure the distances in the *interpolated* animation (`animation.Evaluate(t)`), the way `Program.cs` does for the fly-by, not only at the key states.
- **Things rolled on edge on the small moon.** The ground a few units away is tilted by tens of degrees, so flying things should keep level with the camera's ground, not their own.
- **File size.** `Lumina.ani` is saved zipped (`animation.Compressed = true` in `Program.cs`): 6 MB, holding 37 MB of text. The tool prints both sizes. GitHub warns above 50 MB and refuses files above 100 MB. Keep culling and key-state density in mind, and report the size. The text, not the zip, is what the editor parses on every open.
- **Rendering speed.** The jungle shots render at about 10 fps, so the editor plays them slower than real time. Rendering to frames is unaffected.
- **Lighting.** Lumina is lit for the modern renderer's HDR (`ClassicTextureLight = false`). Check every new shot in both looks: classic is the default, Ctrl+M or `--modern` switches.

## Checking your work: you must look at it

Run these from `Port`.

**Tests:**

```powershell
dotnet build -c Release
dotnet test
```

**A still** (`--modern` for the modern look, `--classic` for the 1998 look, `--raytrace` for the ray tracer):

```powershell
dotnet run --project src\Overbryce.App -c Release -- samples\Lumina\Lumina.ani --snapshot out\still.png --time 125.5 --size 1280x720 --modern
```

**A range of frames** (`--from` and `--to` in seconds, 25 fps):

```powershell
dotnet run --project src\Overbryce.App -c Release -- samples\Lumina\Lumina.ani --frames out\Lumina --from 118 --to 150 --size 1280x720
```

**What to look at:**

- Snapshots at every cut, every half second in fast action, and the first and last frame of each shot. Look at them, don't just render them.
- A contact sheet of about 16 stills per pass.
- At the end, the whole film as video. `out\Lumina.mp4` is the previous one. Check first that `ffmpeg` is on the PATH. If it isn't, ask the user before downloading anything.

**Contact sheet script.** The scratchpad copy is gone, so here it is. Keep it in the session's scratchpad, not in the repo.

```powershell
param([string]$Frames, [string]$Out, [double[]]$Times, [int]$Cols = 4, [int]$W = 480)
Add-Type -AssemblyName System.Drawing
$H = [int]($W * 9 / 16); $pad = 6; $label = 22
$rows = [Math]::Ceiling($Times.Count / $Cols)
$bmp = New-Object System.Drawing.Bitmap ([int]($Cols * ($W + $pad) + $pad)), ([int]($rows * ($H + $label + $pad) + $pad))
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(18, 18, 22))
$g.InterpolationMode = 'HighQualityBicubic'
$font = New-Object System.Drawing.Font 'Segoe UI', 10
$brush = [System.Drawing.Brushes]::Gainsboro
$files = Get-ChildItem $Frames -Filter *.png | Sort-Object Name
for ($i = 0; $i -lt $Times.Count; $i++) {
    $n = [Math]::Min([int][Math]::Round($Times[$i] * 25), $files.Count - 1)
    $img = [System.Drawing.Image]::FromFile($files[$n].FullName)
    $x = $pad + ($i % $Cols) * ($W + $pad); $y = $pad + [Math]::Floor($i / $Cols) * ($H + $label + $pad)
    $g.DrawImage($img, $x, $y, $W, $H); $img.Dispose()
    $g.DrawString(('{0:0.0} s' -f $Times[$i]), $font, $brush, $x, $y + $H + 2)
}
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
```

`$Times` are film times. They index frames rendered from 0 s, so for a partial render subtract `--from` from each time.

## When it's done, update these

- `samples/Lumina/README.md`: the opening summary, the "story and its cameras" table, the hierarchy notes for any new rigs, the textures list, the file table under "Regenerating", the key-state count and the file size.
- `docs/images/`: `lumina-contact-sheet.png` (16 stills from the whole film), plus one or two new stills for the README's table.
- These also give Lumina's length or ending, so update the ones that do: `README.md` (in `Port` and in the root), `docs/port-overview.md`, `docs/blender-export.md`, and `src/Overbryce.App/Dist/README.txt`.
- The final report for the user: what was built, the timing table of the new shots, which shots are first person, the file size, the test results and the contact sheet. Name anything left rough.
