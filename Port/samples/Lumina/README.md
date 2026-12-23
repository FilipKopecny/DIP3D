# Lumina

A 215-second animation made with Overbryce for the port. It opens on a planetary system seen from afar: a ringed gas giant circles its sun, and the small moon Lumina and a moonlet circle the giant. A lander comes in from deep space, shoots past the camera and heads for Lumina.

On the moon it touches down, and an astronaut walks down the ramp and hops through a forest of glowing fungi, ferns and spinning-ring trees. Jellyfish drift and manta-like fliers circle overhead. The astronaut touches a crystal, which flares up, and meets one of the locals.

The creature then leads him across the moon, which is covered in jungle: groves of trees, fungi and crystals over a carpet of undergrowth, with a large ocean in the southern hemisphere. The mantas follow them. At the shore the creature leaps into the sea and beckons; he wades in and dives. Under the surface lies a world of its own: a slope down into a canyon with kelp, anemones, starfish, fish schools, a ray and deep jellyfish. The daylight fades, his helmet lamp comes on, and they come to a glowing portal in the canyon wall.

The creature swims into the portal first, in a flash. He follows, pulled into its swirl, and everything turns white. A space-time tunnel unfolds out of the white and drags them in: its walls undulate, lined with the paintings from the 1998 samples, and the two tumble and slide down it wildly until it spits them out into outer space.

There, under the night sky of the opening with far nebulae, milky galaxies and a quasar, two enormous figures fill the sky: a dancer with four arms in a ring of fire, after Shiva Nataraja in his cosmic dance, a dark shadow with a glowing outline against a brighter glow, and the creator of glowing gas as an old bearded man leaning out of the clouds. The creator points at the astronaut, and three flashes flood him with memories: blurred, dreamy photographs, the 1998 `MFK`, `oli` and `Slnko` and four more from the mountains, drifting all round him and melting into one another. Then the dancer's hand and the creator's finger show him the way on: a dark hole in swirling smoke, which draws him into a second tunnel. Its walls carry his memories, which fade one by one into the pink of a birth canal, until he drifts alone in an unknown void.

Then he is born, and the film ends through his eyes. A warm red light gathers in the dark: the light through his closed eyelids. They open, heavily, onto a white blurred glare. Two soft shapes lean in from the sides, and his sight slowly clears: a surgeon in a green cap and mask, his eyes smiling, and a smiling midwife in a pink cap. Then something comes towards him from her side, and his eyes follow it: a pacifier in her hand, which comes right up to his face, on its way to his mouth, and fills nearly all he sees. The faces behind it blur. It stays there a while, and the dark closes in.

![The astronaut waves at the creature in the crystal grove](../../docs/images/lumina-meeting.png)

| | |
|---|---|
| ![The planetary system](../../docs/images/lumina-system.png) | ![The lander shoots past the camera](../../docs/images/lumina-flyby.png) |
| ![Arrival at Lumina](../../docs/images/lumina-arrival.png) | ![The crane-out](../../docs/images/lumina-finale.png) |
| ![The creature beckons from the sea](../../docs/images/lumina-shore.png) | ![The portal in the canyon wall](../../docs/images/lumina-portal.png) |
| ![The space-time tunnel](../../docs/images/lumina-warp.png) | ![The creator, a nebula, points at the astronaut](../../docs/images/lumina-creator.png) |
| ![A memory: the sunset becomes a sun](../../docs/images/lumina-memory.png) | ![The inner ride, lined with memories](../../docs/images/lumina-inner.png) |

The [contact sheet](../../docs/images/lumina-contact-sheet.png) has sixteen stills, from the opening to the inner ride.

Open it in the editor (*File › Open › Lumina\Lumina.ani* next to `Overbryce.exe`), or render it from the `Port` folder:

```powershell
dotnet run --project src\Overbryce.App -- samples\Lumina\Lumina.ani --frames out\Lumina --size 1280x720
```

## The story and its cameras

| Time (s) | Camera | What happens |
|---|---|---|
| 0–5.5 | `VKamera` | The system from afar: the sun, an inner rocky planet, the giant on its orbit, Lumina and the moonlet around the giant |
| 5.5–10.5 | `VKamera` | The camera turns to deep space, where a blinking light grows into the lander and shoots past just over the camera |
| 10.5–16 | `VKamera` | A whip pan catches it again within a second, then follows its engine glow towards Lumina |
| 16–24 | `KamVesmir` | Close to Lumina: the moon, the giant and its moonlet; the lander comes in on a curved approach |
| 24–29 | `KamZostup` | The legs unfold; touchdown at 28.5 s with a *Stop at this state* key; dust ring; the engine dies |
| 29–37 | `KamDvere` | The mast extends and the dish starts scanning; the door swings down into a ramp; the astronaut walks out and waves |
| 37–45 | `KamSled` | A tracking shot of four low-gravity hops along the path |
| 45–48 | `KamPrilba` | Through the helmet visor: something pops up behind the crystals |
| 48–52 | `KamObjav` | He steps up to the heart crystal, crouches and touches it; it flares and the spores burst out |
| 52–55 | `KamStretnutie` | He steps back, turns to the creature and waves |
| 55–64.5 | `KamFinale` | They hop together while the camera cranes out until the whole moon is in view, then swings towards the ocean as the two set off |
| 64.5–67.5 | `KamPrilba` | First person: following the creature through the jungle; the mantas sweep low over him and fly on ahead |
| 67.5–71.5 | `KamCesta` | A tilted tracking shot along the route: the manta flock glides in from the sky and over the pair |
| 71.5–74.5 | `KamRameno` | Over his shoulder: the mantas come from behind, sweep over him as he looks up, and fly on along the way |
| 74.5–77.5 | `KamPole` | A high shot over the jungle as they cross a clearing |
| 77.5–81.5 | `KamBreh` | Low over the water: they reach the shore, the mantas settle round him with their noses turned to him, and the creature leaps |
| 81.5–85 | `KamPozvanie` | It splashes into the sea, turns back and beckons; he waves back, and as he walks in it dives and swims off under the water, the mantas hovering beyond him |
| 85–87 | `KamPrilba` | First person: wading out; he dives at 86.1 s and the sea fog closes in |
| 87–91 | `KamHladina` | Under the surface, in shafts of light: the two swim down together |
| 91–95 | `KamPrilba` | First person: following the creature down towards the canyon, past a fish school |
| 95–100 | `KamSvah` | Down the slope into the canyon, past kelp and rocks |
| 100–104 | `KamKanon` | Between the canyon walls; the light fades to teal |
| 104–107 | `KamPrilba` | First person in the dusk; the helmet lamp flickers on at 105.6 s |
| 107–112 | `KamLuc` | Over his shoulder: the lamp lights the anemones and starfish on the canyon floor |
| 112–115.5 | `KamPrilba` | First person: the portal comes into view in the canyon wall, the creature beside it |
| 115.5–121 | `KamPortal` | They stop in front of the portal; the creature nods towards it |
| 121–123.6 | `KamVstup` | From close beside it: the portal blazes up and its violet light fills the water, sparks spiral into it, and the creature swims round it and in, with a flash |
| 123.6–125.4 | `KamPrilba` | First person: he stretches out like a diver and is pulled into the swirl |
| 125.4–127 | `KamPortal` | From behind: he vanishes in a second flash, and everything turns white |
| 127–130.5 | `KamRozvin` | Out of the white, from a swirl of light in a dark dreamy space: the tunnel unfolds right beside them, its mouth ringed with light, and the two shoot in |
| 130.5–134.5 | `KamTunel` | Chasing them down the undulating tunnel; the walls are the 1998 paintings over swirling light, turning, and the far tunnel sinks into a violet haze |
| 134.5–137.5 | `KamPrilba` | First person: sliding down the tunnel behind the creature |
| 137.5–140.8 | `KamPred` | From ahead: they tumble free, head over heels |
| 140.8–143.5 | `KamTunel` | Chasing them again, now in a corkscrew; light grows at the end |
| 143.5–145 | `KamPrilba` | First person: into the light, white |
| 145–149.5 | `KamVyvrh` | Outer space: the tunnel's mouth spits them out, tumbling, and closes behind them. The tunnel winds away behind the mouth and thins out into the distance |
| 149.5–154.5 | `KamZjavenie` | The camera tilts up from them to the dancer, enormous and whole, from the flame in his hand to the lotus under his foot, condensing out of the sky and dancing in his ring of fire |
| 154.5–158 | `KamPrilba` | First person: he turns to the creator, who opens his eyes and points at him |
| 158–161.5 | `KamSpomienka` | A flash and a ray from the finger: the first memory, the mountains, unfolds before him, and veils of memories gather all round him |
| 161.5–165 | `KamKruh` | The second memory (with no ray: it would pass right by the camera): friends in the mountains; the veils turn to it one after another as they drift round him |
| 165–168.5 | `KamSlnko` | The third: the sunset becomes a sun, glowing; he reaches out to it; a last flash ends the memories |
| 168.5–173.5 | `KamSmer` | Wide: a dark hole in swirling smoke opens below the dancer's hand, the creator's ray points at it, and the creature stays behind and waves |
| 173.5–176.5 | `KamVtah` | Close behind him: the opening draws him in, and all goes dark |
| 176.6–180.6 | `KamTunel2` | The inner ride: a dark, winding tunnel lined with his memories drags him on, limp and turning |
| 180.6–184.6 | `KamVpred` | First person from his head, looking down the tunnel of memories round its bends (the helmet would look straight on, into the wall) |
| 184.6–190.6 | `KamTunel2` | The memories dissolve into pink mucosa with folds and veins, and the dark ahead glows a deep red: a birth canal; then the walls fall away into the dark |
| 190.6–194.6 | `KamPrazdno` | The void: the camera falls back, and he dwindles alone in the dark |
| 194.6–214.6 | `KamNovorodenec` | Birth, through the newborn's eyes: red light through his eyelids, which open (and blink) onto a white glare; the surgeon and the midwife lean in and come into focus; the pacifier comes up to his face and fills the view, while the faces behind it blur; then the dark |

The opening is a miniature of the story's world at about 1/8 scale, with its own sky and camera. The sky sphere travels with that camera, so the system can be up to 95 units away; Overbryce's far plane is at 100. The story's elements first appear in the key state at 16 s, and the intro's last key state is one frame earlier, so the cut is clean.

The moon comes in two versions. The close-up story from 24 to 55 s keeps the original bare moon with its own fungi and crystals. The wide shots before and after it show the jungle moon with its ocean; the switch happens at camera cuts, so it is never seen. The cut into the depths at 87 s is a *motion boundary*: both key states at the cut stop every spline, so the astronaut and the creature can keep their element names in the new world without being dragged across it.

Under water the clear colour would show through the fog, so a large sphere in the fog colour surrounds the scene. The fog grows denser and darker as they descend, and the lamp is a spot light in the helmet: with a soft edge (a high exponent and a wide cutoff). In the last shot a translucent cone also shows the beam. It is left out wherever the camera is inside the cone or close beside it, where it would read as a flat sheet hanging in front of the lens.

Beyond the portal come four more worlds: the warp tunnel (`Tunel…` key states), outer space (`Vesmir…`), the inner ride (`Vnutro…`) and the birth (`Zrodenie…`). Each starts on the first film frame after the last key state of the world before (a frame between the two would show the world before, unveiled), behind a white or black veil (a small glowing sphere around the active camera). Both key states at each cut are motion boundaries, as at the dive, and the scene's own values ease there too, so the fog of one world does not overshoot towards the next.

- **The tunnels** follow a centre line that undulates in time, in segments. The layers of the walls turn in opposite directions. The riders slide along the centre line, rolled round it. The inner tunnel's walls are smooth tubes like the warp tunnel's (below): one picture of the three 1998 photographs flowing into each other in soft clouds (`SnSplyv`), mirrored from patch to patch, so it has no seams, with the dark of an outer cone behind. Towards its end the memories blush pink and fade, segment by segment, into a tube of mucosa just outside them (`Sliznica`).
- **The warp tunnel** opens right by the swirl the portal lets them out of, and its mouth hardly moves while the rest undulates. A glowing torus rings the mouth. Its walls are smooth tubes, polygon meshes (new in 2.4):
  - A lining of swirling light, mirrored from patch to patch, so its pattern runs on without a seam.
  - In front of it the paintings, six round each segment, each on its own curved patch, taken from one picture of all five (`TunelMalby`).
  - The patches overlap their neighbours, and alternate patches are in two meshes. Each painting is feathered at its borders, so it fades straight into the next.
  - The tube is cut into meshes of four segments. Each keeps its vertices from key state to key state, so it morphs smoothly in between.
  - Inside, most of the walls' light comes from two lights that travel with the riders, one of them off the axis. So the walls shade with the tunnel's bends, one side of the pipe is darker than the other, and in the modern look the riders cast shadows on them. Seen from outside, the walls only glow.
  - Inside, a violet fog swallows the far tunnel.
- **The tunnel in outer space** runs 360 units behind its mouth. Its first 40 units are the same smooth walls. Beyond, only the swirling lining goes on, as cones. It runs off to the left of the opening shot's camera, winds down towards the corner of the picture, and then rises to the upper left, so its end, a thread, stays in view. Its bends follow the distance's logarithm, so each bend turns about as much on the screen, near or far. Towards its end it narrows to a thread.
- **Outer space** is hundreds of units across, so its cameras set the 2.4 far plane (`CameraElement.Far`) to 460. It has the opening's sky: the same nebula sphere travelling with the camera and small twinkling stars. Everything in it is soft:
  - Far nebulae (`Hmla1`, `Hmla2`: the two Haluz pictures, blurred) turn slowly off to the side of the figures.
  - Milky galaxies (`Galaxia1`, `Galaxia2`) lie far away at a slant.
  - The quasar is a soft glow with a hazy disk (`Akrecia`). It fades out while the memories float round him: through their veils its jet looked like a rod right in front of the camera.
  - Its jets and the creator's rays are strips of blurred light (`Luc`), turned along their length to face the camera, so they have no hard rim and no end cap.
  - The flashes of the memories are a brief, faint glint.
- **The figures** are nebulae in the shapes of two 3D figures:
  - The 3D figures are built at about human size from cones between joints. `Kit.Scale` makes them about thirty times larger.
  - The generator ray-traces each pose from where the astronaut floats: 16 poses of the dance, and the creator resting, pointing at the astronaut and pointing at the way on, each in two breaths.
  - Each render of the dancer becomes a dark shadow (`SivaHmla00`–`15`): his shape a deep indigo, darker than the sky, with a few stars inside and a glowing violet outline. His ring of fire is traced as tongues of flame (`SivaPlamene`) and glows orange in a blue haze, a halo; the flame in his hand glows too. A soft violet glow and a turning nebula brighten the sky behind him.
  - Each render of the creator becomes a picture of glowing gas (`StvHmla00`–`21`): the shape blurred into a soft violet body with a glowing rim and a haze, his own colours shining through dimly, a few stars inside.
  - In the film each figure is one rectangle facing the astronaut, with *texture morph* on, so the poses flow into each other between key states. A larger, fainter echo of an earlier pose trails behind it.
- **The memories** come over him as a swarm of see-through veils all round him, at different distances, drifting and rippling. The sky shows through them. The memory of the moment stands large in front of him. Every veil morphs from picture to picture of its memory, and at each flash the veils turn to the next memory one after another.
- **The birth** is seen through the newborn's eyes, so it is about sight. The blur follows real optics: his eye focuses at one distance, and anything nearer or farther blurs by how far out of focus it is (in diopters) times the size of his pupil. The pupil narrows when he looks at something near. At first his sight is blurred anyway, and it clears. The classic and modern renderers have no depth of field, so everything blurred is a picture:
  - The room, the surgeon and the midwife are each one picture facing his eye, in 12 takes from a soft blur to sharp. Each key state picks the take whose blur matches the optics at that moment. *Texture morph* lets the takes flow into each other.
  - The surgeon, the midwife and the pacifier in her hand are 3D models in metres, ray-traced from his eye (`Delivery.cs`). The room is painted. Their bodies go on far below the bottom of the frame, so only the neck, the shoulders and the upper chest show.
  - His eyes rest on the faces until the pacifier comes nearer, then follow it, a moment late. The midwife lifts the pacifier from below the frame, her arm coming from her shoulder. It is ray-traced with depth of field at each of its 21 steps (a key state each), with her arm, in a picture that covers his whole view, with his eye's focus and pupil at that moment. As it comes up to his face the faces behind it blur, more than her hand, which is nearer to him. At the end the shield, 5 cm across and 3.6 cm from his eye, fills nearly all he sees, and the teat, nearer still, is a soft blur going down towards his mouth.
  - The eyelids are two pictures just in front of the camera, glowing red as if the light shone through them. A white haze over everything thins as his sight clears.

## Hierarchical motion

Most of the motion comes from nested groups. Each group rotates about its parent's origin, so a joint is a translated group with a rotated group inside it:

- **The system in the opening:** orbits are translated groups with a permanent rotation, so they carry their children round in a circle.
  - `VObrDraha` (the giant's orbit around the sun) › `VObrOs` › `VObrNaklon` (axial tilt), with the planet and rings inside. `VObrOs` turns back by the same angle as `VObrDraha`, so the axis keeps its direction in space.
  - Inside the tilt, `VMesiacDraha` (Lumina) and `VDrobecDraha` (the moonlet) orbit the giant in the plane of its rings, at their own periods.
  - The flying lander is `VSonda` (position) › `VSondaSmer` (heading) › `VSondaNaklon` (pitch) › `VSondaRot` (a slow permanent roll). Inside is the story's lander, scaled down with its legs folded.
- **Astronaut**, 9 levels down to a glove: `AstroRig` (place on the moon) › `Astronaut` (height, heading) › `Panva` (pelvis drop) › `Trup` (lean, twist) › `RamenoLKlb` › `RamenoL` (swing, raise) › `LaketLKlb` › `LaketL` (elbow, wave) › `RukavicaL`. The legs, head and helmet lamp work the same way. The helmet camera `KamPrilba` sits in the head, so the point of view follows the head's turns.
- **Lander:** `LanderMiesto` › `Lander` (flight path) › `LanderTrup` (attitude), with these groups inside:
  - four leg hinges that unfold;
  - the door hinge, which turns the door into a ramp;
  - a telescopic mast › `Antena` (permanent rotation) › `AntenaMisa` (tilt).
- **Manta flock:** `Kridla` (tilted orbit plane) › `KridlaRot` (permanent rotation around the moon) › `MantaKolo` › `Manta` › `MantaTelo` (banking). The wings are Bezier meshes that flap.
- **Gas giant:** `ObrSystem` › `ObrNaklon` (axial tilt) with the spinning planet, its rings and the moonlet `Drobec` on a permanent orbit.
- **Fungi and trees:** whole mushrooms sway about their foot. A spinning spore group sits inside each swaying mushroom. Whorls of fern fronds spin around the trees in alternate directions. They are flat disks with a pinwheel texture: a torus would not do, because Overbryce sphere-maps a torus's texture, which follows the view direction rather than the object, so a spinning torus looks still.
- **Placement:** every object stands in an anchor group turned to the moon's surface normal, so its own Y axis points up wherever it is on the sphere. The journey's cameras sit in such anchors too, so they stay upright as they travel round the moon; `KamCesta` is tilted on purpose.
- **Under water:** the astronaut swims in `AstroRigV` (position) › `AstroSmer` (heading) › `AstroSklon` (pitch) › `Astronaut`, which puts the glove eleven levels down.
- **Beyond the portal:** the astronaut rides in `AstroRigW` (position) › `AstroOs` (his axes along the tunnel) › `AstroKotrmelec` (somersault and roll) › `Astronaut`; the creature in `TvorRigW` › `TvorOs` › `Tvor`.
- **The figures:** `Siva` (place) › `SivaSmer` (turned to the astronaut) › `SivaTelo`, dozens of limbs and ornaments, with the ring of fire `SivaKruh` turning behind him. `Stvoritel` › `StvoritelSmer` › `StvoritelSklon` (leaning out) › `StvoritelTelo`.
- **The memories** are Bezier sheets that ripple, in a group turned to face the viewer (`Kit.Orient`). They are see-through, so they are added from the farthest to the nearest.

Key states are 0.04 to 1 s apart, closer where the motion is fast, 505 in all. Overbryce's time-aware Catmull-Rom spline fills in the nearly 4,800 frames in between.

The manta flock that follows the pair changes its element names at two camera cuts, with a key state one frame before each, the same way as the cut from the opening. Each of its three sweeps can then start where its shot needs it. On so small a moon the ground under a manta a few units away is tilted by tens of degrees, so in the tracking shot the mantas fly level with the camera's ground rather than their own, or they would look rolled on edge. At the shore they gather in a loose arc behind him, noses to him and tails outwards; on the way they arc high over him, so that none of them passes close to the low camera in the shallows. Their tails are softer than the circling flock's glowing spikes: three short, dim, jointed pieces that droop and curl after the wing beat.

The jungle has about 2,700 elements in the busiest key state. To keep the file and the rendering manageable, the generator samples the cameras every 0.1 s and at every key state, and leaves out each scenery group that no camera sees between a key state and the next: outside the view, beyond the fog, or behind the moon's horizon. The file is a ZIP archive of 7 MB, holding 44 MB of text (see [the file format](../../docs/ani-format.md#compressed-files-24)). The meshes of the two tunnels' walls are in `Lumina.meshes` next to it (18 MB). The jungle shots render at roughly 10 frames per second, so the editor plays them slower than real time; rendered to video, the film runs at full speed.

## Modern rendering

Lumina opens in the classic 1998 look. Press Ctrl+M, or render with `--modern`, to see it with the [modern renderer](../../docs/modern-rendering.md). The generator sets the 2.1 element properties where they matter:

- **Glow:** the sun, the lamp, the antenna light and the portal's runes glow strongly enough to bloom, and they cast no shadows.
- **Reflectivity:** the astronaut's visor reflects the surroundings.
- **Glass:** the crystals (refractive index 1.45) and the bubbles under the sea (1.33).

The jungle floor, the seabed and the gas giant also show shadows and ambient occlusion. These values are in the file's extension block, which older versions ignore.

## Textures

None were downloaded. They come from two sources:

- **From the 1998 samples (`DIP/SCENES`):**
  - `Horec` (flowers) and `Hriby` (toadstools)
  - `Ryby` (the fossil slab)
  - `Voda` (the pond)
  - `TmaveDrevo` (tree trunks)
  - `ModroRuzovyMramor` (the hoops on the trees)
  - `FialovyMramor` and `ZelenyMramor` (the creature)
  - `SivyKamen`, `DrsnyKamen` and `Pieskovec` (rocks)
  - `Folia`: the lander's gold foil, tinted from `Papier`
  - `MFK`, `oli` and `Slnko` (the memories, made dreamy: see below, and the inner tunnel's walls)
- **Pictures added to this folder by hand** (the generator only reads them):
  - `Paint001`, `Paint002`, `Paint006`, `Paint012` and `Paint016` (JPEG): the paintings of the 1998 samples at a higher resolution, on the warp tunnel's walls (`TunelMalby`, all five in one picture);
  - `Haluz1` and `Haluz2` (JPEG): swirls of neon light, the warp tunnel's lining and collar (`TunelSen`, `TunelVir`) and the far glows of space (`Ziara1`, `Ziara2`);
  - three photographs from the mountains (`__FurkotskyStit1`, `__MlynickaDolina1`, `___TemnosmrecinskePlesa`) and a swim in a pond (`20181014_132401-r`): more memories (`SnFurkot`, `SnMlynicka`, `SnTemno`, `SnKupanie`). `___MyVelHincPleso` is no longer used.
- **Painted by `tools/Lumina`** with tileable value noise:
  - sky and moon: the nebula, the gas giant and its rings, the moon surface and the moss;
  - astronaut and lander: the suit, visor, chest panel, hull panels, mission badge and flame;
  - flora: the mushroom caps, gills and stems, the fern fronds, and the frond whorls on the trees (`Praslen`);
  - fauna and effects: the crystals, the manta wings, the jellyfish and the dust;
  - the jungle and the sea: the undergrowth (`Podrast`), the ocean, the moon seen from afar with its jungle and ocean (`PovrchMore`);
  - the depths: the seabed, the canyon rock, kelp, fish, starfish, the portal's swirl and the lamp's beam;
  - beyond the portal: the dark (`Tma`), a soft glow (`Svit`, also the sun's corona in the opening), the far nebulae (`Hmla1`, `Hmla2`), the galaxies (`Galaxia1`, `Galaxia2`), the quasar's disk (`Akrecia`), a soft ray (`Luc`) the mucosa of the birth canal (`Sliznica`, repeating seamlessly both ways), the inner tunnel's memories flowing into each other (`SnSplyv`), the swirls of smoke round the way on (`Vir1`, `Vir2`) and the dancer's ring of flame (`SivaPlamene`);
  - the birth (see below): the delivery room's ceiling with the operating lamp (`ZrIzba00`–`11`), the surgeon and the midwife (`ZrChirurg00`–`11`, `ZrPorodna00`–`11`, and `ZrPorodnaBez00`–`11` without the arm she lifts), the pacifier in her hand with her arm (`ZrCumel00`–`20`) and the eyelid (`ZrViecko`);
  - the 3D figures' materials, which their pictures are rendered from: the dreamy marbling (`Snivy`), the ring of fire (`OhnivyKruh`), the shadow (`Tien`) and the beard (`Brada`). The film itself does not use them;
  - the figures as nebulae (`SivaHmla…`, `StvHmla…`), see above;
  - the memories (`SnMFK0`/`1`, `SnOli0`/`1`, `SnSlnko0`/`1` and the four photographs): each picture blurred and enlarged to 512 pixels, gently swirled, with more colour and a bloom of its own light, tinted, and fading into the sky through a long, wispy edge. Each 1998 photograph comes in two takes, which morph into each other. The inner tunnel's lining keeps the 2.3 versions (`SnMFK`, `SnOli`, `SnSlnko`).

Pure white is transparent in Overbryce. The fern, flower, badge, ring and dust textures use it for their outlines. The 2.4 pictures are PNGs with an alpha channel instead, with soft edges, and keep their own resolution (512 pixels).

## Regenerating

The scene is described in code, in [tools/Lumina](../../tools/Lumina):

| File | Content |
|---|---|
| `Intro.cs` | The opening: the miniature system, the lander's flight and the camera that follows it |
| `Story.cs` | The actors, cameras and timing on the moon; `Build(t, offset)` returns the key state at story time `t` |
| `Journey.cs` | The walk to the ocean: the paths, the gaits, the manta flock's sweeps, the leap, the wading and the dive, and the journey's cameras |
| `Planet.cs` | The jungle moon: terrain, ocean, the route to the shore, and the flora grown in colonies and carpets around the cameras' sightlines |
| `SpherePath.cs` | A smooth path over the moon's surface, measured in ground units |
| `Depths.cs` | The underwater world: the canyon, its flora and fauna, the swimmers, the lamp, the portal and the way into it |
| `Tunnel.cs` | A tunnel along a moving centre line: its frame, and its walls as cones, painted tiles or smooth tube meshes |
| `Riders.cs` | The astronaut and the creature beyond the portal, their poses, and the white or black veil at the cuts |
| `Warp.cs` | The space-time tunnel and the ride down it |
| `Cosmos.cs` | Outer space: the sky, the figures, the memories and the way on |
| `Figures.cs` | The cosmic dancer and the creator, as limbs between computed joints |
| `Apparitions.cs` | The figures as nebulae: their poses ray-traced and turned into pictures of gas |
| `Pictures.cs` | The 2.4 pictures: the tunnel's walls, the glows and the memories, made from the pictures in this folder |
| `Inner.cs` | The inner ride and the void |
| `Birth.cs` | The birth, through the newborn's eyes |
| `Delivery.cs` | The birth's pictures: the room, the surgeon, the midwife and the pacifier with her hand, modelled and ray-traced |
| `Culling.cs` | Leaves out scenery that no camera sees |
| `Kit.cs` | Helpers for materials, placement on the moon, camera aiming and easing curves |
| `Textures.cs` | The procedural textures |

```powershell
dotnet run --project tools\Lumina
```

This rewrites `Lumina.ani` (zipped) and the textures in this folder.

To work on one chapter beyond the portal, `--preview <chapter> <folder>` writes only that chapter, with its textures, into another folder. The chapters are `depths` (its end), `warp`, `cosmos`, `inner` and `birth`. A preview is quick to open in the editor.
