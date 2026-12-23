# Graphical quality options

Variables and locations that can be changed or exposed as options to improve graphical quality, increase details and effects, etc.

## Shipped options

The dithered-shading and interior-scaling options are off by default, so a stock run renders exactly as before; the picture size is on, and `gfx_picture_size 0` gives the earlier picture. The two GPU entries below match their original defaults (GPU bilinear is on; quality is native 1×, which is the no-op tier) and expose what the stock GL backend already does. The software filter options get their menu entry from the Display submenu's Bilinear row, which drives whichever renderer is live; GPU-only options are the GPU rows of the same submenu.

| Option | Console | lba2.cfg | Environment | Values | Menu |
|--------|---------|----------|-------------|--------|------|
| Texture filtering | `gfx_texfilter` | `TextureFilter` | `LBA2_TEXFILTER` | 0 off, 1 horizontal 2-tap, 2 bilinear 4-tap | Bilinear (software renderer) |
| Dithered shading | `gfx_dither` | `DitherShading` | (none) | 0 off, 1 on | (none) |
| Picture size | `gfx_picture_size` | `PictureSize` | (none) | 0 original size, 1 fit to screen | Advanced options |
| Interior render scaling | (none) | (none) | `LBA2_ISO_DIV` | 1 off, 2 to 4 | (none) |
| Exterior view | `gfx_fov` | `ExteriorFov` | (none) | 0 the fixed focal, 1 the 1997 vertical view | Camera page, View |
| Interior view | `gfx_iso_view` | `InteriorView` | (none) | 0 the 1997 pixel scale, 1 the 1997 height of room, 2 the same in whole steps | Camera page, View (0 or 1) |
| GPU bilinear sampling | `gpu_texfilter` | `GpuTexFilter` | (none) | 0 nearest, 1 bilinear | Bilinear (GPU renderer) |
| GPU render quality | `quality` | `RenderQuality` | (none) | 1 native, 2 2×, 4 4× | Quality (GPU renderer) |

**Texture filtering** smooths magnified texels on terrain, sea, and sky. The rasterizer works in palette indices, where averaging two entries is meaningless, so the blend is a precomputed table of the nearest palette index to each 25/50/75% RGB mix. Costs roughly 7% of frame time on terrain and 4% on a sea-heavy view at 1728x1080 with the 4-tap setting.

**Dithered shading** applies an ordered dither to Gouraud shade rows, which softens the 16-step banding of the original palette ramps.

**Picture size** scales the 640x480 pictures shown with dialogue (the museum's cross-section of Twinsun, for one) and the slideshow's to the largest size that fits the frame, without distortion or cropping. At original size they stay a centred 640x480 box. It is apart from Movie size, which is the 1997 game's own setting and only covers movies.

**Interior render scaling** renders isometric interiors at 1/N of the chosen resolution and lets the present stretch them back, so the room is drawn larger. Nothing in an interior scales with the framebuffer (bricks are pre-rendered sprites and the iso projectors take no focal argument), so a bigger framebuffer otherwise just reveals more empty space around the room: it covers 29% of the frame at 1728x1080 against 82% at 640x480. Exteriors, whose projection does carry a focal, always render at full resolution.

`LBA2_ISO_DIV` is read once at startup and cannot be changed mid-run. It is also ignored when the divided size would fall below the engine's 320x200 minimum, which is silent: at 640x480 a divisor of 2 works and 3 does nothing.

```
LBA2_ISO_DIV=2 ./lba2cc
```

**Exterior view** keeps the original's vertical field of view at any resolution. The exterior projection has one focal, `ChampX` / `ChampZ` = 600 ([SOURCES/3DEXT/VAR_EXT.CPP](../SOURCES/3DEXT/VAR_EXT.CPP)), so a pixel covers the same piece of the world at 1080 lines as at 480 and a taller frame shows more world rather than more detail: at 1920x1080 the view is about 116 by 84 degrees against the original's 56 by 44, with the extra height spent on sky and distant cube edges, and the hero a smaller part of the frame. With the setting on, the focal follows the height, `600 x h / 480` (`ExtFov_Focal` in [SOURCES/EXTFOV.H](../SOURCES/EXTFOV.H), set by `Init3DExtView`): the frame shows the 1997 height of world, only the width grows with the aspect ratio (about 71 degrees at 16:9), and detail grows with the resolution, 2.25 times at 1080 lines. At 480 lines it changes nothing. The near clip, the Auto camera's recompose for tall frames and the classic camera's margins, which make up for the taller view, stand down or follow with it, and sprites follow the focal like the geometry around them; particle dots, rain, snow, text and the HUD are drawn in pixels and stay as they are.

A change from the console sets the projection again on the next frame of an exterior and draws the whole scene. In the race-track mode the view goes back to the fixed focal while Twinsen is in the car, whose cameras are composed for it, until he is out of it and the race's end is over (`RaceMod_KeepsView`). The original reads what is on screen (the lightning spell strikes the enemies drawn, a life script can test a drawn actor, the classic camera snaps on the hero's projected position), so at any height but 480 the view decides game state, with the setting as without it.

```
gfx_fov 1
```

**Interior view** does for a room what the exterior view does outdoors. An interior is drawn at one pixel scale at every resolution (a brick is 48 pixels wide at 480 lines and at 1080), so a taller frame shows more of the room and more black around it. With the setting at 1 the iso view is scaled by `h / 480` (`IsoView_Scale` in [SOURCES/ISOVIEW.H](../SOURCES/ISOVIEW.H), set by `Init3DView` in [SOURCES/GAMEMENU.CPP](../SOURCES/GAMEMENU.CPP)), so the frame shows the 1997 height of room, 2.25 times larger at 1080 lines, and only the width of the view grows with the aspect ratio. 3D models are projected at that size and gain the detail; bricks, doors and the room's sprites are the 1997 pixel art enlarged, each screen pixel taking the one 1997 pixel it falls on, so a brick's pixels are two and three screen pixels wide in turn at 1080 lines. At 2 the scale is a whole number, 2 at 1080 lines, so they are all the same size and the frame shows an eighth more room than the original's. At 480 lines and below both are the original.

The scale is one global (`IsoScale`, [LIB386/H/3D/CAMERA.H](../LIB386/H/3D/CAMERA.H)) multiplied into the two iso projectors, the sphere radius and the brick lattice (`Map2Screen`); at 1.0 each is the original arithmetic. The pieces a room's frame is drawn from each take it at their own call site: bricks and the wall pasted back over an actor ([SOURCES/GRILLE.CPP](../SOURCES/GRILLE.CPP)), doors and goodies, animated sprites, extras, particle dots, the interior follow's pan, the classic camera's off-screen margins, and the distance a sound is heard across the room at. The behaviour menu's pictures keep the 1997 scale. The constants are listed in [ISO_SPACE_AUDIT.md](ISO_SPACE_AUDIT.md).

It is the software room, which is also what the GPU renderers show while `GpuScene` is off, the default. Under `GpuScene` the GPU draws the room and the view stays at the 1997 scale; so it does in the race-track mode's car driven indoors. As outdoors, what is on screen decides some game state, so a recording's header names the setting.

```
gfx_iso_view 1
```

## Ideas not yet wired up

- DetailLevel and Shadow are stored in lba2.cfg and exposed via the Options menu; see [CONFIG.md](CONFIG.md) for the full key list.
- `RAIN_RANGE` in `SOURCES/3DEXT/LINERAIN.ASM` controls how far the rain effect is drawn in the original ASM implementation.
- In the community build, the rain line routine is compiled from `SOURCES/3DEXT/LINERAIN.CPP` by default; the ASM file is kept for historical reference. If you want a user-facing option for rain draw distance in modern builds, consider wiring it through the C++ implementation rather than only tweaking the ASM constant.
