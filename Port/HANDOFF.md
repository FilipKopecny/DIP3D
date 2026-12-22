# Handoff: Overbryce Animator, the project

For a new session picking up work on the animator. [README.md](README.md) describes what the program does and how to use it. This file covers how the work is done: where things are, how to build, check and ship, and the user's rules. For the Lumina film, read [tools/Lumina/HANDOFF.md](tools/Lumina/HANDOFF.md) as well.

## What this is

- **The original:** Overbryce Animator 1.0, a key-frame 3D animation editor from a 1998 diploma thesis (Borland C++ Builder 3, OpenGL 1.1).
- **The port:** version 2.x, on .NET 10, WPF and OpenGL 3.3, ported in 2026.
- **Version:** the current one is **2.4.0**. Each minor version added one feature:

  | Version | Feature |
  |---|---|
  | 2.0 | The port |
  | 2.1 | Modern renderer |
  | 2.2 | Ray tracer |
  | 2.3 | WPF editor with themes |
  | 2.4 | Blender import and the polygon mesh |

- **The repository** is the folder above `Port` (`MOJ DIP`), with `origin` on GitHub and the branch `main`. The other folders there:
  - `DIP/` is the 1998 CD, archival and byte-exact. Never change it. The tests and the build read `DIP/SCENES`, so `Port` must stay next to `DIP`.
  - `TEXT/` (the thesis) and `DIP/DOCS/` are git-ignored at the user's request. Don't add them, and don't describe them in published files.
- **`kaggle/CLAUDE.md`** in a parent folder belongs to another project and does not apply here.

## The user's rules

- **Commit only when asked,** with a sensible message. Push and deploy only when asked.
- **Chains:** when the user starts commit → push → deploy, carry it through without asking at each step, and report once at the end.
- **Downloads:** download nothing without asking. Only MIT, Apache or BSD packages, and preferably none: the app depends only on OpenTK.
- **Quality gate:** 0 warnings and all tests green before every commit.
- **Privacy:**
  - Keep third persons' details out of published files: for example, no thesis supervisor's name. The author's own name, the thesis title, the faculty and the date may stay.
  - Never publish the user's e-mail.
- **System:** don't change Windows system settings. Don't touch the user's running `llama-server`.
- **Pronouns:** refer to the user as they/them.
- **The thesis:** judge the 1998 work by the standards of its time, not today's.
- **Changes from 1998:** behaviour changed on purpose is listed in `docs/changes-from-1998.md`, and bug fixes are marked `FIX:` in the code. Keep both up to date.
- **Writing style:**
  - Docs are plain and concrete, in short sentences, with lists and tables where they help. Record what was measured and what was not.
  - Commit messages have a one-line subject (`Area: what changed`) and a short body of bullets saying why.

## Layout

| Path | What is there |
|---|---|
| `src/Overbryce.Core` | The UI-free model. **Model/:** `Element` and the shapes in `Primitives.cs`, `GroupElement`, `Scene` (one key state), `Animation` (the key states and their evaluation), `Transforms`, `PolyMesh`, and the settings for the modern renderer and the ray tracer. **IO/:** `AniFile` (the 1998 format), `AniExtensions` (the 2.1+ block after the end of the original format), `MeshStore` (the `.meshes` file of the polygon meshes). **Geometry/:** the tessellation shared by the renderers. **Import/:** the Blender import, with `overbryce_import.py` run inside Blender. `SplineWeights.cs` holds the non-uniform Catmull-Rom spline. |
| `src/Overbryce.Raytrace` | The CPU ray tracer: `SceneData` compiles a key state, `Bvh`, `Shapes`, `Raytracer`, `TextureImage`. It depends only on Core. |
| `src/Overbryce.App` | The WPF editor and the OpenGL renderers. **UI/:** `MainWindow` (xaml and code), the property grid, theme, icons and dialogs. **Rendering/:** `SceneRenderer` (classic, a shader that emulates the GL 1.1 fixed pipeline), `SceneRenderer.Modern` with `ModernPipeline` (HDR, shadows, AO, reflections, bloom), `ShaderProgram` (the GLSL source), off-screen targets and the ray-trace bridge. **Export/:** `BlenderExporter`, plus `overbryce_blender.py`, which Blender runs. `Program.cs` holds the command line. |
| `tests/Overbryce.Core.Tests` | xUnit tests: the file format and round trips of every sample, the extension block, interpolation, the polygon mesh, the Blender import and round trip, and Lumina's invariants |
| `tests/Overbryce.Raytrace.Tests` | xUnit tests: intersections, the BVH, the classic lighting, shadows, glass, textures, polygon meshes |
| `tools/Lumina` | The generator of the Lumina film, see its HANDOFF.md |
| `tools/BlenderTest` | `make_test_scene.py` builds a test `.blend`; `image_diff.py` compares two renders |
| `samples/Lumina` | The generated film and its textures. `.ani` files are byte-exact in git (`.gitattributes`). `Lumina.ani` is a ZIP archive of the text (see `docs/ani-format.md`, "Compressed files"). |
| `docs/` | `animation-model`, `ani-format`, `modern-rendering`, `raytracing`, `blender-export`, `blender-import`, `changes-from-1998`, `port-overview`, `thesis-evaluation`; `docs/images/` holds the stills in the READMEs |
| `out/` | Git-ignored: renders, videos, the distributable and its zips |

## Build, test, run

Run these from `Port`. `git` and `dotnet` are on the PATH.

```powershell
dotnet build Overbryce.sln -c Release
```

```powershell
dotnet test Overbryce.sln -c Release
```

```powershell
dotnet run --project src\Overbryce.App -c Release -- "..\DIP\SCENES\NewAni.ani"
```

- **Tests:** there were 122 tests, all passing, at f630cbd.
  - The Blender tests need Blender, which is installed in `C:\Program Files\Blender Foundation\`. The `BLENDER` environment variable can point to another `blender.exe`.
- **Checking by eye:** for anything visible, render and look at the picture; a passing test is not enough. The command line renders without the editor:
  - `--snapshot out.png --time T`, or `--frames folder --from A --to B`;
  - with `--size WxH`, and the look chosen by `--classic`, `--modern` or `--raytrace`.

  The README lists every option. Render into `out\` or the session's scratchpad.
- **Comparing two renders:** the earlier work compared the mean per-pixel difference (out of 255) with System.Drawing in PowerShell, or with `tools/BlenderTest/image_diff.py`. A real change in the classic look should be deliberate and recorded.

## Ship a version

1. **Version.** Raise `<Version>` in `src/Overbryce.App/Overbryce.App.csproj`. The exe then reports `2.4.0+<commit>`.
2. **Docs.** Update all of these:
   - `README.md`: the title, a "New in 2.x" section, the features, the command line;
   - `src/Overbryce.App/Dist/README.txt`, which goes into the distributable;
   - `docs/port-overview.md`;
   - the root `README.md` one level up.
3. **Commit** (when asked), then **push** (when asked).
4. **Deploy** (when asked):
   - Close any `Overbryce.exe` running from `out\dist\Overbryce`, then publish:

     ```powershell
     dotnet publish src\Overbryce.App -p:PublishProfile=win-x64
     ```

   - This writes `out\dist\Overbryce\`: one self-contained `Overbryce.exe`, `Scenes\` (the 1998 samples and Lumina), `README.txt` and `Lumina.cmd`.
   - Zip that folder as `out\Overbryce-<major.minor>-<short hash>-win-x64.zip`. The earlier zips are in `out\`.
   - **Smoke test:** check `(Get-Item out\dist\Overbryce\Overbryce.exe).VersionInfo.ProductVersion`. Render a snapshot with the published exe and compare it with the same render from the dev build.

## How the code fits together

- **Animation model:**
  - An `Animation` is a list of `Scene`s (key states), each a tree of elements.
  - An element is matched across key states **by its name**, and every numeric attribute is interpolated with the time-aware Catmull-Rom spline.
  - *Stop at this state* (`MotionBoundary`) and permanent rotation/orbit are per element.
  - See `docs/animation-model.md`.
- **Transforms:** a group rotates first, then translates. Elements and groups have no scale. One texture per element. A BMP is stretched to the texture size (128) and its pure white is transparent; since 2.4 a PNG or JPEG keeps its resolution and a PNG its alpha, and *texture morph* blends a texture into the next key state's (see `docs/ani-format.md`, "Texture files"). At most 8 lights and 8 cameras, one camera active.
- **File format:**
  - The 1998 part must stay readable by the original program.
  - Everything newer goes into the extension block after `KoniecAnimacie`. Its keys are written only when they differ from the default, so a file with nothing new has no block.
  - Unknown keys are kept and written back.
  - See `docs/ani-format.md`.
- **Adding an element property** (the way `Reflectivity`, `Glow` and others were added):
  1. In `Element.cs`: the property with its category, name and description (these drive the property panel), the copy in `CopyCommonFrom`, and `Interpolate`.
  2. A key in `AniExtensions.cs`, with its default.
  3. Its use in the renderers: `ShaderProgram`, `SceneRenderer.Modern` and the ray tracer's `SceneData`.
  4. `PropertyAdapters.cs`, if the panel should show or hide it per element type.
  5. The Blender export (`BlenderExporter.cs`, `overbryce_blender.py`) and the import's round trip (`BlenderSceneImporter.RoundTrip.cs`).
  6. A round-trip test in `ExtensionTests.cs`.
  7. The docs.
- **Adding an element type:** grep for `PolyMeshElement`, the newest type. It shows every place a type must be handled: model, file format, tessellation, both OpenGL renderers, picking, the ray tracer, the editor's insert menu and icons, the Blender export and import.
- **Renderers must agree.** The classic look is the 1998 OpenGL 1.1 look. With their effects off, the modern renderer and the ray tracer must match it closely. Under textures, the light is clamped at 1 (`ClassicTextureLight`, on by default; Lumina turns it off for HDR).
- **The editor** is WPF hosting OpenTK's WinForms `GLControl` for the 3D view, so `System.Windows` and `System.Windows.Forms` type names clash. The project removes the global usings for that reason.
  - Long operations (frame export, Blender import and export) run with a status line. Esc cancels them, and so does closing the window.

## Environment notes

- **Shell:** the shell is Windows PowerShell 5.1.
  - Piping a here-string into `git commit -F -` turned the message into pathspecs. Write the message to a file in the scratchpad and run `git commit -F <file>`.
  - Use `;` and `if ($?)` instead of `&&`.
- **Locale:** the machine uses Slovak formats (decimal comma). The code parses and writes with `CultureInfo.InvariantCulture`; keep it that way.
- **Element names:** names in the samples and Lumina are Slovak (`KamPrilba`, `Hlbka…`), and new ones follow the same style.

## Open threads

- **Branches:**
  - `claude/blender-import-e053e7` (local and on GitHub) is the Blender import's work branch, already merged into `main`. Delete it only if the user asks.
  - A linked session, "legacy-opengl-animation", worked in the main checkout earlier; it is idle.
- **Lumina:** the film ends at 190.6 s, with the astronaut alone in a void, and the story continues there next. See `tools/Lumina/HANDOFF.md`.
- **2.4:** the latest zip in `out\` is the one named after the newest commit; `Overbryce-2.4-c5e6b8e-win-x64.zip` predates Lumina's chapters beyond the portal.
