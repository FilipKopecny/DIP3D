# Handoff: extending the Lumina film

For the session that writes the next chapter of Lumina. Read this first, then [samples/Lumina/README.md](../../samples/Lumina/README.md): it has the shot list, the story and the reasons behind the tricks.

## Where the film stands

- **Length:** Lumina runs 214.6 s:

  | Film time (s) | Chapter | Class |
  |---|---|---|
  | 0–16 | The opening in the planetary system | `Intro` |
  | 16–87 | On the moon | `Story` |
  | 87–127 | Under the sea, into the portal | `Depths` |
  | 127–145 | The space-time tunnel | `Warp` |
  | 145–176.6 | Outer space: the figures and the memories | `Cosmos` |
  | 176.6–194.6 | The inner ride and the void | `Inner` |
  | 194.6–214.6 | The birth, through the newborn's eyes | `Birth` |

- **The last chapter's request is done.** It asked for:
  - the astronaut and the creature entering the portal, with an effect;
  - an undulating space-time tunnel with dreamy walls textured with all the `Paint*.bmp` from `DIP/SCENES`, and a wild ride down it;
  - outer space with dreamy nebulae, galaxies, quasars and enormous shadowy God-like figures: Shiva Nataraja in his cosmic dance, and a classic bearded God;
  - flashes of memories, dreamy and surreal, made from `MFK`, `oli` and `Slnko`;
  - a second tunnel, and an inner ride into an unknown void.
- **A polish pass followed** (the user's review):
  - The portal entry keeps the lighting of the shots before it.
  - The warp tunnel opens at the teleport, with a glowing collar and a violet fog inside. Its walls are smooth tube meshes instead of flat tiles.
  - Outer space has the opening's sky.
  - The figures are blurred nebulae rendered from the 3D figures, with texture morph between poses.
  - The memories are see-through veils all round him.
  - The user added pictures to `samples/Lumina` for it: the paintings as JPEGs at a higher resolution, two neon swirls (`Haluz1`, `Haluz2`), four mountain photographs and later a photograph of a swim in a pond (`20181014_132401-r`), which replaced one of the mountains (`___MyVelHincPleso`, no longer used). `Pictures.cs` makes the 2.4 pictures from them; the scene uses only what it makes.
- **First person:** 13 of the 70 new seconds are through the helmet (about 1/5). The birth adds 20 s, all of it through his eyes.
- **The film now ends with a birth** (`Birth.cs`, after the void): the user's idea. From the dark, first person: red light through his eyelids, then a white glare; a surgeon (green cap and mask) and a midwife (pink cap) lean in as his sight clears; a pacifier in her hand comes up to his face and fills nearly all he sees; then the dark. The user wanted the end held a while, the pacifier large at the end, the blur by real optics (not just where asked), and no one ending in the air.
- **Anything after it** would start at 214.68 s, in the black of the last fade. The creature stayed behind in outer space, by the second tunnel's entrance (`Cosmos.cs`, `Pair()`).
- **The film is generated, not edited by hand.** All of it is C# in `tools/Lumina`, and running the tool rewrites `samples/Lumina/Lumina.ani` and every texture.

## Ground rules from the user

- Commit only when asked, with a sensible message. Never push unless asked.
- Deploy only when asked. A deploy is the zip in `out\` and the folder `out\dist\Overbryce`.
- Download nothing without asking. Lumina's textures are painted in code, taken from `DIP/SCENES`, or made from the pictures the user put in `samples/Lumina`, and the README says so.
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
   - `Intro`, `Story` and `Depths` each add key states with `Build(t, offset)`.
   - Then `Warp`, `Cosmos`, `Inner` and `Birth`, in a loop: each starts on the first film frame (a multiple of 0.04 s) after the last key state before it, with `Rest()` on both key states at the cut. A check stops the tool if one of their top-level names is also the name of culled scenery.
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
  - One texture per element.
  - A BMP is stretched to 128×128. Pure white texels are transparent: the outlines of the ferns, flowers, badge and rings use this.
  - Since 2.4 a PNG or JPEG keeps its own resolution (up to 4096), and a PNG its alpha channel. The 2.4 pictures in `Pictures.cs` and `Apparitions.cs` are 256–512 pixel PNGs with soft alpha.
  - *Texture morph* (`Element.TextureMorph`, new in 2.4): the texture blends into the next key state's texture, following the motion weights. The figures and the memories use it.
  - A torus's texture is sphere-mapped and follows the view, so a spinning torus looks still. Use textured disks for anything that spins.
- **Far plane:** 100 by default. The opening's sky sphere travels with its camera for this reason. Since 2.4 a camera can set its own `Near` and `Far`; outer space uses `Far = 460` on every camera, the helmet's included.
- **Fog:** `scene.FogMode`, `FogColor`, `FogStart` and `FogEnd`, per key state. Beyond the fog the black clear colour shows through, so `Depths` puts a large glowing sphere in the fog's colour around everything (`HlbkaPozadie`), and so does `Inner` (`VnutroPozadie`): without it the tunnel's end showed as a black hole when its walls fell away.
- **Motion:** whole-scene key states, joined by a time-aware Catmull-Rom spline per element. An element is matched across key states by its name.
  - **Names must be unique in each key state.** A test checks this.
  - **To restart an element somewhere else at a camera cut, do one of these:**
    - Rename it. The manta flock does this, with a key state one frame before the cut.
    - Make a *motion boundary*: in `Program.cs`, `Rest()` both key states at the cut, so no spline reaches across it. The cut into the depths does this, so the astronaut and the creature keep their names. So do the cuts into the three worlds beyond the portal. Since 2.4 the flag on the key state itself also stops the state's own fog there (before, the fog overshot into black at a cut one frame long).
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

**The worlds beyond the portal** have no scenery to cull, so they are simpler than `Depths`: `Duration`, `KeyTimes()` and `Build(t, offset)` only. Their shared parts:

- `Tunnel.cs`: a tunnel along a centre line `Center(s, t)` with a radius `Radius(s, t)`. `At(s, t)` gives its frame, `Point(s, t, phi, rho)` a point in it, and `Build` its walls, layer by layer.
  - `Panels > 0` makes a ring of flat tiles, so a painting is not stretched.
  - `Smooth` makes the layer a smooth tube of polygon meshes instead: a patch per painting from an atlas (`Cell`), and `Overlap` to cross-fade the patches. `Lit` is the share of a wall's colour that comes from the lights instead of its glow. The warp's walls are lit inside (`Warp.Walls`) and pure glow outside (`Warp.WallsOutside`, also the tube's end in `Cosmos`), because their faces look at the axis.
  - Each mesh holds four whole segments (`Chunk` sets another number) and keeps its vertex count, so it morphs between key states. A mesh whose vertex count changed would jump.
  - Overlapping patches alternate between two meshes, a checkerboard, so they need an even number round. `OverlapAlong: false` overlaps them round the ring only: patches overlapping along the tunnel showed jagged corners or dark planks close to the camera. The inner tunnel no longer uses patches at all: one picture of its memories flowing into each other (`Pictures.Collage`), mirrored, has no seams to hide.
  - `Opacity` fades a layer out along the tunnel, a mesh at a time, into a layer added before it, further out; where it is 0 the layer is left out. The inner tunnel's memories fade so into the mucosa of the birth canal, with `Chunk: 1`, so the fade is even.
  - Layers that are not smooth are cones, one per segment, in a group turned to `Axis` (the tunnel's main direction). Give a tunnel that runs along world ±X an `Axis`: a cone's angles from `PointZ` flip near that direction (gimbal lock), and between two key states it then swings across the screen. Inside the group the cones point roughly along local Z, far from the lock.
  - Give `Build` the `eye` (where the camera is: the rider, in the tunnel shots). The meshes are then added from the farthest to the nearest, the two halves of a chunk in order.
- `Riders.cs`: `Astronaut(...)` and `Creature(...)` place the two in any frame (`Kit.Orient`), `Float` and `Superman` are poses, and `Veil` is the white or black sphere around the camera at the cuts.
- `Figures.cs`: the dancer and the creator, built from `Limb` cones between joints computed per key state.
- `Apparitions.cs`: the figures as pictures. Each pose is ray-traced (`Overbryce.Raytrace`) from where the astronaut floats, in colour and as a mask, and for the dancer once more with only his fire. The creator becomes a picture of gas (`Nebula`), the dancer a dark shadow with a glowing outline and glowing fire (`Shadow`). In the film each figure is a rectangle at `DancerFrame` or `CreatorFrame`, facing the astronaut (`Axes`). If you move a figure or the astronaut's resting place, the pictures follow on the next run.
- `Delivery.cs`: the birth's pictures. The surgeon, the midwife and the pacifier with her hand are models in metres, seen from the newborn's eye at the origin. They are ray-traced in the modern way with a mask pass for alpha. His eye is there too: where it focuses (`Diopters`), its pupil (`Pupil`) and so how blurred a thing at a distance is (`Defocus`). The faces are traced sharp, with their bodies, then blurred into `Levels` takes (premultiplied, so no dark fringe); `Birth` picks the take that matches `Defocus`. The pacifier is traced with a lens (`Aperture` is the pupil's radius, `Focus` his focus: depth of field, which only the ray tracer has) at each key state of its way. A picture traced far off its middle is enlarged by the slant: a face's picture reaches well above the head, or the cap is cut. Her lifting arm is in the pacifier's pictures, from her shoulder (`Shoulder`, bent at the elbow by `Arm`), and her body's pictures switch to ones without that arm (`MidwifeHolding`) at the key state where the pacifier's pictures start; she keeps still while she holds it. Remember that a group turns about its parent's origin: `Placed` puts the turn in a group inside the placed one.
- `Birth.cs`: the birth. Every blurred thing is a rectangle facing the eye with *texture morph*, its take chosen per key state by how clear his sight is. The eyelids sit 0.5 units in front of the camera, at two depths so they never fight where they overlap. A picture that is see-through along one edge must be see-through along the opposite edge too: the texture wraps, and an opaque row bleeds into the other edge as a thin line.
- `Pictures.cs`: the 2.4 pictures made from the ones in `samples/Lumina`: the tunnel's walls, the far glows and the memories. `Pictures.Memories` lists which pictures flow through each memory.

**Steps for a new chapter.** If it is a new world, for example in the void:

1. Write a class like `Inner` (or like `Depths`, if it has scenery to cull).
2. In `Program.cs`, add it to the list of worlds after `Birth`. If it has scenery to cull, add its `Sample` shots (with the off-grid key times) before `Culling.Apply`, and its `Cullable` dictionary.
3. Add it to the `--preview` switch in `Program.cs`, so you can render it alone.
4. Update `tests/Overbryce.Core.Tests/LuminaSampleTests.cs`: `EndTime`, and the list of worlds in the test of the cuts.

**Previewing one chapter:** `--preview <chapter> <folder>` writes only that chapter (`depths` for its end, `warp`, `cosmos`, `inner` or `birth`), with the textures, into a folder of your choice. It takes seconds, and a still from it renders much faster than from the whole film.

```powershell
dotnet run --project tools\Lumina -c Release -- --preview cosmos $env:TEMP\lumina-preview
```

### First-person shots

`KamPrilba` sits in the astronaut's head group, so it turns with the head. The chapters on the moon and under the sea used it for about 1/4 of the shots, the target the user set; beyond the portal it is about 1/5. In a tunnel he must look down it: he is moved towards the axis and his head pitched further back (`Warp.cs`, `Middle` and `HeadPitch`), or the lens sees only the wall. Check each first-person shot for parts of the suit, the creature or the beam cone filling the lens. The beam is left out where the camera is inside or right beside it.

### Things that went wrong before (check for them)

- **Something passing too close to a low camera.** At the shore the mantas crossed past the shallows camera and filled the frame (4b7b60c). Measure the distances in the *interpolated* animation (`animation.Evaluate(t)`), the way `Program.cs` does for the fly-by, not only at the key states.
- **Things rolled on edge on the small moon.** The ground a few units away is tilted by tens of degrees, so flying things should keep level with the camera's ground, not their own.
- **File size.** `Lumina.ani` is saved zipped (`animation.Compressed = true` in `Program.cs`): 7 MB, holding 44 MB of text, plus 18 MB of tube meshes in `Lumina.meshes`. The tool prints the sizes of the `.ani`. GitHub warns above 50 MB and refuses files above 100 MB. Keep culling and key-state density in mind, and report the size. The text, not the zip, is what the editor parses on every open.
- **Rendering speed.** The jungle shots render at about 10 fps, so the editor plays them slower than real time. Rendering to frames is unaffected.
- **A picture upside down or mirrored** on a Bezier sheet: check the photographs in a still, against the original. A Bezier patch takes a texture's width along its second direction and its height along its first, so a picture laid on it the obvious way turns a quarter. `Canvas` in `Cosmos.cs` accounts for this.
- **Card edges and white holes.** A JPEG has no alpha channel, so its pure white turns see-through and makes ragged holes. Make a PNG with alpha from it (`Pictures.Wall`), feathered at its borders if its edges would show.
- **See-through layers out of order.** Translucent elements are drawn in the order they are added: add them from the farthest to the nearest, as the memory veils are sorted. A near one hides what is added after it behind it, even where it is almost clear: the sun's halo of six stacked disks showed as dark rings, now one soft glow (`Svit.png`).
- **Hard edges in space.** A cone of light, a sphere or a plain disk has a sharp rim. For rays use `Cosmos.Ray` (a blurred strip facing the camera); for glows a disk with `Svit.png`.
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
