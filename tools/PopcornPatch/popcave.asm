; popcave.asm -- the code cave that makes retail LBA2 (DOS, LBA2.DOS, SHA-1 98158bbecd9aaa01be25d4c97b94e6025b13dfb3)
; run Popcorn from the tower terminal in Otringal (scene 85, the life script's LM_POPCORN, opcode 144).
;
; Build: nasm -f bin -o popcave.bin popcave.asm   (gen_patch.py does it and writes popcave_bytes.h)
;
; Where it lives: the zeros after the end of object 1 (code, preferred base 0x10000, virtual size 0x945a0: linear 0xa45a0)
; in its last page (the page is stored whole in the file; 2,656 bytes free). The patcher raises object 1's virtual size to
; 0x95000 so the loader maps them. DoLife's jump table entry 144 (obj 1 offset 0x19534) is reached through a fixup record; the patcher
; retargets that record from 0x195c7 (the shared no-op exit at linear 0x295c7) to 0x945a0 (this cave, linear 0xa45a0).
;
; Everything here is relative: calls are rel32 inside object 1 (no fixup needed), and the data the cave touches is found at
; run time by reading the absolute address the loader already fixed up inside one of the game's own instructions (DISP).
; So the fixup table keeps its size and layout.
;
; What it does, in the order of the game's own LM_PLAY_ACF (0x2b037) and its film-list replay (0x4cfc0):
;   0. POPCORN\POPCORN.EXE missing (int 21h 4300h fails)? Do nothing at all: back to DoLife as the unpatched game.
;   1. SaveTimer()                               0x58534 (nesting counter [0xc53b0], saves TimerRef)
;   2. if (!FlagFade) FadeToBlackAndSamples(PtrPal) 0x10cb0 (eax = PtrPal; fades to black, PauseSamples)
;      FlagFade = TRUE                            [0xdcb54]
;   3. FadeOutVolumeMusic()                      0x3e404 (CD / jingle volume to 0, as before the films)
;   4. getcwd(buf, 0x90)  0x6b0c6;  chdir("POPCORN") 0x6afa0;  the game's keyboard handler out (KbdClear 0x6be70);
;      spawnl(P_WAIT, "POPCORN.EXE", "POPCORN.EXE", NULL) 0x9a3b9;  the keyboard handler back (KbdInit 0x6bd90);
;      chdir(buf)  -- Popcorn opens POPCORN.HSC in the current directory. (As the 1997 AdelineSystem at 0x69c60 did with
;      every subsystem registered by RegisterInitClear 0x69a60: suspend 0x69ab0, system(), resume 0x69b10. Only the
;      keyboard is taken out here: the sound driver, timer and video stay as they are.)
;   5. If it ran: the game's video mode again: [ModeVesa 0xc60e0] (0x4000 = linear frame buffer) by int 10h 4F02
;      (as the game's own mode set at 0x5bb05 does; mode 0x13 by AX=0013h as at 0x5bb01). The LFB stays mapped (same
;      physical address); nothing reallocated.
;   6. The keyboard: Popcorn's own int 9 handler never chains, so the game's (0x63ac0) missed every key going up while it
;      ran: its key bit table (8 dwords at 0xccb8c), its last key [0xccbe0] and its E0 prefix flag [0xccbf4] are cleared.
;   7. FlagFade = TRUE; FirstTime = AFF_ALL_FLIP (1) [0xc46a4]: the next frame redraws everything and fades in to PtrPal
;      (and resumes the samples), as after a film.
;   8. FadeInVolumeMusic()                       0x3e518
;   9. RestoreTimer()                            0x5855c (the game clock doesn't jump)
;  10. jmp 0x295c7: DoLife's shared exit for opcodes that only fall through.

        bits 32
        org 0xa45a0

; game routines (linear, object 1; rel32 calls)
SaveTimer               equ 0x58534
RestoreTimer            equ 0x5855c
FadeToBlackAndSamples   equ 0x10cb0
FadeOutVolumeMusic      equ 0x3e404
FadeInVolumeMusic       equ 0x3e518
w_getcwd                equ 0x6b0c6     ; Watcom getcwd(eax=buf, edx=size) -> eax = buf / 0
w_chdir                 equ 0x6afa0     ; Watcom chdir(eax=path) -> eax = 0 / -1
w_spawnl                equ 0x9a3b9     ; Watcom spawnl(mode, path, arg0, ..., NULL), arguments on the stack
KbdClear                equ 0x6be70     ; the keyboard's clear (registered with its init by RegisterInitClear 0x69a60):
                                        ; int 9 back to what it was (DOS/4GW int 21h 2509h), handler + table unlocked
KbdInit                 equ 0x6bd90     ; the keyboard's init: locks 0x63ac0-0x63bc5 + 0xccb8c-0xccbf5, int 9 -> 0x63ac0
DoLifeNext              equ 0x295c7     ; DoLife's shared exit (cmp dword [ebp-0x18],-1 ...)

; instructions whose disp32 the loader fixed up: [linear address of the disp32] -> the global it points at
DISP_FlagFade           equ 0x2b03e     ; cmp dword [FlagFade],0      (0xdcb54)
DISP_PtrPal             equ 0x2b046     ; mov eax,[PtrPal]            (0xdca08)
DISP_FirstTime          equ 0x2b0cf     ; mov [FirstTime],ecx         (0xc46a4)
DISP_ModeVesa           equ 0x5bae6     ; mov eax,[ModeVesa]          (0xc60e0)
DISP_KeyBits            equ 0x63b1c     ; or ebx,[eax+KeyBits]        (0xccb8c)
DISP_LastKey            equ 0x63b22     ; mov [LastKey],edi           (0xccbe0)
DISP_KeyE0              equ 0x63b2e     ; mov byte [KeyE0],0          (0xccbf4)

%define G(d) [ebp + (d) - here]          ; the runtime address of a global, from a fixed-up disp32

cave:
        pushad
        call    here
here:   pop     ebp                     ; ebp = run-time address of 'here'
%ifdef TESTHOOK
        ; (test build only, never shipped: hooked to LM_IF, the cave runs when F12 is held, then LM_IF as usual)
        mov     esi, G(DISP_KeyBits)
        test    dword [esi + 8], 0x01000000     ; scancode 0x58 (F12): dword 2, bit 24
        jz      .out
%endif

        ; 0. not installed? nothing at all
        lea     edx, [ebp + s_exe_path - here]
        mov     eax, 0x4300             ; get file attributes (DOS/4GW passes DS:EDX down)
        int     0x21
        jc      .out

        ; 1-3
        call    SaveTimer
        mov     esi, G(DISP_FlagFade)
        cmp     dword [esi], 0
        jne     .faded
        mov     eax, G(DISP_PtrPal)
        mov     eax, [eax]
        call    FadeToBlackAndSamples
.faded: mov     dword [esi], 1
        call    FadeOutVolumeMusic

        ; 4. run it from its folder
        sub     esp, 0x90
        mov     eax, esp
        mov     edx, 0x90
        call    w_getcwd
        test    eax, eax
        jz      .nocwd
        lea     eax, [ebp + s_dir - here]
        call    w_chdir
        test    eax, eax
        jnz     .nocwd
        call    KbdClear                ; (else DOS/4GW passes every key up to the game's handler and Popcorn sees none)
        push    dword 0                 ; NULL
        lea     eax, [ebp + s_exe - here]
        push    eax                     ; arg0
        push    eax                     ; path
        push    dword 0                 ; P_WAIT
        call    w_spawnl
        add     esp, 16
        mov     edi, eax                ; -1: it didn't run
        call    KbdInit
        mov     eax, esp
        call    w_chdir
        add     esp, 0x90

        cmp     edi, -1
        je      .after

        ; 5. the game's video mode
        mov     esi, G(DISP_ModeVesa)
        mov     ebx, [esi]
        mov     eax, ebx
        and     eax, 0xbfff
        cmp     eax, 0x13
        jne     .vesa
        mov     eax, 0x0013
        push    ebp
        int     0x10
        pop     ebp
        jmp     .keys
.vesa:  and     ebx, 0x7fff             ; (bit 15 clear: the screen cleared too)
        mov     eax, 0x4f02
        push    ebp
        int     0x10
        pop     ebp

        ; 6. no key held
.keys:  cld
        mov     edi, G(DISP_KeyBits)
        xor     eax, eax
        mov     ecx, 8
        rep     stosd
        mov     edi, G(DISP_LastKey)
        mov     [edi], eax
        mov     edi, G(DISP_KeyE0)
        mov     [edi], al
        jmp     .after

.nocwd: add     esp, 0x90

        ; 7-9
.after: mov     esi, G(DISP_FlagFade)
        mov     dword [esi], 1
        mov     esi, G(DISP_FirstTime)
        mov     dword [esi], 1          ; AFF_ALL_FLIP
        call    FadeInVolumeMusic
        call    RestoreTimer

.out:   popad
%ifdef TESTHOOK
        jmp     TESTHOOK                ; LM_IF's own handler
%else
        jmp     DoLifeNext
%endif

s_exe_path:     db "POPCORN\POPCORN.EXE", 0
s_dir:          db "POPCORN", 0
s_exe:          db "POPCORN.EXE", 0
cave_end:
