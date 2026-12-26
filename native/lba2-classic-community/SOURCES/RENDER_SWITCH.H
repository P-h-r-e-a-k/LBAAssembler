#ifndef RENDER_SWITCH_H
#define RENDER_SWITCH_H

/* Runtime renderer switching: the Display submenu's backend choice, its lba2.cfg
   key, and the boot-time and runtime paths that act on it. The sibling of
   RES_SWITCH.CPP: that module owns the screen size, this one owns which present
   path draws it. */

#include <GPU/GPURENDERER.H> /* GpuRendererBackendId */

/* The renderer that runs, as a GpuRendererBackendId value (0 = software). Owned
   by this module, written by Renderer_ApplyChoice, whether the switch succeeds or
   falls back, and at boot by ReadConfigFile, with what the boot settled on. The
   cfg "Renderer" key's row binds to it and keeps the player's choice apart
   (CONFIG_FILE.CPP). */
extern S32 DisplayRenderer;
/* Bumped by every runtime switch of the present path (Renderer_ApplyChoice, success or fallback) and every setting that changes what
   the GPU renderer's target holds (Renderer_Redraw): what keeps a picture the old renderer drew -- a dialogue's frozen background, the
   terrain a still camera's frames restore -- draws it again (MESSAGE.CPP SpeakAnimation, PERSO.CPP MainLoop). */
extern S32 RendererSwitchCount;

/* The next frame drawn whole on a GPU renderer, as after a switch: for a setting that rebuilt its target or changes how the scene is
   drawn into it (`quality`, `gpuscene`, `gpu_texfilter`, `terrain_far`). Nothing on software. */
void Renderer_Redraw(void);

/* RenderQuality, or the picture's new size, to the live renderer. FALSE when it could make no target there at any quality and stopped:
   the window is the software's again, DisplayRenderer says so, and the next frame is drawn whole. TRUE otherwise, on software too.
   Never inside a present, which goes on into the renderer that called it. */
S32 Renderer_ApplyQuality(void);
S32 Renderer_ApplySize(U32 resX, U32 resY);

/* Renderer_ApplyQuality before the next frame (the `quality` cvar: a command off the control socket runs inside the present), and
   what makes it (Console_ApplyPendingResSwitch, before each frame). */
void Renderer_AskQuality(void);
void Renderer_ApplyAskedQuality(void);

/* The renderer to boot with: the LBA2_GPU_RENDERER env override when present,
   else the cfg "Renderer" value read with the same transient, heap-free
   DefFileBuffer pass InitGraphics needs the answer before. Must run before
   InitGraphics, because an OpenGL window has to be created with the flag set. */
GpuRendererBackendId Renderer_LoadBootChoice(void);
S32 Renderer_LoadBootQuality(void);

/* Switch the live present path to `id` now. Tears down the active backend, makes
   the window match the target (OpenGL flag for the GL backend, plain for the SDL
   GPU backend, SDL renderer + streaming texture for software), and re-inits. On
   any failure it falls back to the software path, the way a boot-time init
   failure does, so a backend that cannot start never strands the player. Returns
   TRUE when the target is live. */
S32 Renderer_ApplyChoice(GpuRendererBackendId id);

/* Boot companion to Renderer_ApplyChoice, run once after InitGraphics with the
   backend Renderer_LoadBootChoice picked. GL inits on the OpenGL-flagged window
   InitGraphics already built; the SDL3 GPU backend needs the software window
   reshaped plain first, because its device refuses the SDL_Renderer that window
   carries — the reshape the runtime switch does. Returns TRUE when the backend is
   live, FALSE on fallback to the software path (which keeps a usable window). */
S32 Renderer_InitBootBackend(GpuRendererBackendId id, U32 resX, U32 resY,
                             bool fullscreen);

#endif // RENDER_SWITCH_H