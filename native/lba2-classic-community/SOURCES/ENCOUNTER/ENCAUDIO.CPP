// Encounter HD (c) Mickael "Dbug" Pointier / Defence Force -- native port for LBRA's arcade, with his permission.
//
// audio.s     his sound effect engine: a small byte-code run at 200 Hz, and the PSG update at 50 Hz that mixes the
//             effects with the music
// akyplayer.s the Arkos Tracker 2 "AKY" music player (AKY player by Julien Nevo a.k.a. Targhan/Arkos, PSG trick by
//             Madram/Overlanders, 6502 conversion by Arnaud Cocquiere a.k.a. GROUiK/French Touch), as his build
//             configured it
// the AY-3-8912 the sound chip itself, at the Oric's 1 MHz, which the host's audio thread plays (AudioRender)
//
// All their state lives in the machine's memory at his labels -- the operands the player patches into its own code
// too (auto_pattern_low ... the CLC/SEC of each channel's line state, the RTS/NOP of auto_play_stop) -- so the memory
// comparisons against the original cover them. psgCycle follows the 6502 time inside the interrupt's tick (from his
// code's cycle counts) only to give each register write its moment; it is not the game's CPU time.
#include "ENCPORT.H"
#include <algorithm>
#include <cmath>
#include <cstdio>

namespace Encounter {

namespace {

constexpr uint16_t via_porta = 0x030F, via_pcr = 0x030C;                  // params.h
constexpr uint8_t OPCODE_NOP = 0xEA, OPCODE_RTS = 0x60, OPCODE_CLC = 0x18, OPCODE_SEC = 0x38;

// scripting.h: the sound byte-code
enum : uint8_t {
    SOUND_NOT_PLAYING = 255,
    SOUND_COMMAND_END = 0, SOUND_COMMAND_END_FRAME = 1, SOUND_COMMAND_SET_BANK = 2, SOUND_COMMAND_SET_VALUE = 3,
    SOUND_COMMAND_ADD_VALUE = 4, SOUND_COMMAND_REPEAT = 5, SOUND_COMMAND_ENDREPEAT = 6, SOUND_COMMAND_SET_VALUE2 = 7,
    SOUND_COMMAND_WAIT = 8,
};

// The interrupt's time before its duties (6502 cycles): the IRQ sequence 7, bit $304 4, three pushes 13, jsr 6
constexpr int IRQ_ENTRY_CYCLES = 30;
// From the end of IrqTasksHighSpeed to _PlayMusicFrame on the 50 Hz tick: dec/bne/lda/sta/inc 17, jsr 6, and
// ReadKeyboard to its rts 731 (no key down: no row's inner loop; _joystick_read_nothing; ReadKeyInternal's scan),
// counted on his code as assembled. A key held down lengthens the scan by about 60 cycles a column in its row.
constexpr int IRQ_KEYBOARD_CYCLES = 754;

// His sound code runs in his InterruptHandler, which exists only once the kernel is in memory and _KernelEntry has
// installed it (System_InstallIRQ_SimpleVbl; until then the Oric's ROM handler runs, and no sound code). Natively the
// host's first frame runs the interrupt's duties before the game thread has loaded the kernel: the memory is still all
// zero (_PsgPlayPosition 0, not his 255), which would play "command 0 at $0000". The kernel's image has the 50 Hz
// callback's jsr pointing at _DoNothing, so a zero operand there means: no kernel yet, no interrupt, no sound.
bool KernelInterruptInstalled(Port &p) { return p.VW("_IrqCallback50hz", 1) != 0; }

}

// ==== audio.s ===========================================================================================================

// _PlaySoundAsmXY: start the sound effect at soundData (his byte-code), if sound effects are on. (_PlaySoundAsm, the C
// entry, takes it from _param0: its callers put it there themselves.)
void Port::PlaySound(uint16_t soundData) {
    if (!V("_gSoundEnabled")) return;
    // sei .. cli: natively the interrupt never runs while the game does, so it never sees half of this
    SetVW("_SoundDataPointer", soundData);              // update the register list
    V("_PsgPlayPosition") = 0;                          // 255 = done playing
    V("_PsgPlayDelay") = 0;                             // no delay
    V("_PsgPlayLoopIndex") = 255;                       // reset the loop position
    V("previousCommand") = SOUND_COMMAND_END;
}

namespace {

// The byte-code's commands, under his labels. They run inside the interrupt: psgCycle counts their 6502 cycles.
struct SoundCode {
    Port &p;
    explicit SoundCode(Port &port) : p(port) {}
    void Cy(int n) { p.psgCycle += n; }
    // lda (_SoundDataPointer),y: 5 cycles in the callers' counts, one more when the index crosses a page
    uint8_t Data(uint8_t y) {
        const uint16_t base = p.VW("_SoundDataPointer");
        if ((base & 0xFF) + y > 0xFF) Cy(1);
        return p.M((uint16_t)(base + y));
    }
    uint8_t &Virtual(uint8_t reg) { return p.M((uint8_t)(p.A("_PsgVirtualRegisters") + reg)); }   // zero page, x/y

    // read_command: commands until one ends this tick's share
    void ReadCommand() {
        for (;;) {
            uint8_t y = p.V("_PsgPlayPosition");
            if (y == SOUND_NOT_PLAYING) { Cy(9 + 6); return; }             // playing anything? (end_replay)
            if (uint8_t &delay = p.V("_PsgPlayDelay"); delay) {            // are we in a wait command?
                delay--;
                Cy(20 + 6);
                return;
            }
            Cy(15 + 4 + 2);
            uint8_t &previous = p.V("previousCommand");
            if (previous & 0x80) { Cy(3); CommandEndSound(); return; }     // SOUND_FLAG_END?
            Cy(2 + 2);
            if (previous & 0x40) { Cy(3); CommandEndFrameFlag(); return; } // SOUND_FLAG_END_FRAME?
            Cy(2);
            const uint8_t command = Data(y);                               // read the next command
            previous = command;
            y++;
            Cy(13);
            // the compare chain: END_FRAME, SET_BANK, SET_VALUE, SET_VALUE2, ADD_VALUE, REPEAT, ENDREPEAT, WAIT
            static const uint8_t chain[] = {SOUND_COMMAND_END_FRAME, SOUND_COMMAND_SET_BANK, SOUND_COMMAND_SET_VALUE,
                                            SOUND_COMMAND_SET_VALUE2, SOUND_COMMAND_ADD_VALUE, SOUND_COMMAND_REPEAT,
                                            SOUND_COMMAND_ENDREPEAT, SOUND_COMMAND_WAIT};
            const uint8_t op = command & 0x3F;                             // flush the extra flags
            int k = 0;
            while (k < 8 && chain[k] != op) k++;
            // (cmp/beq pairs; in his build the beq to CommandSetValue, CommandLoopStart and CommandLoopEnd crosses
            // into page $06: one cycle more)
            Cy(4 * k + 5 + (k == 2 || k == 5 || k == 6 ? 1 : 0));
            switch (op) {
            case SOUND_COMMAND_END_FRAME: CommandEndFrame(y); return;
            case SOUND_COMMAND_SET_BANK: CommandSetBank(y); continue;
            case SOUND_COMMAND_SET_VALUE: CommandSetValue(y); continue;
            case SOUND_COMMAND_SET_VALUE2: CommandSetValue2(y); continue;
            case SOUND_COMMAND_ADD_VALUE: CommandAddValue(y); continue;
            case SOUND_COMMAND_REPEAT: CommandLoopStart(y); continue;
            case SOUND_COMMAND_ENDREPEAT: CommandLoopEnd(y); continue;
            case SOUND_COMMAND_WAIT: CommandSoundWait(y); return;
            default:
                // Corrupted data or an unsupported command: his jsr _Panic never comes back and the Oric hangs in the
                // interrupt, blinking the screen's corner. The host's thread cannot hang: the corner shows the panic
                // colour and this sound ends instead. (His data never gets here.)
                fprintf(stderr, "Encounter: bad sound command %02X at %04X\n", command, p.VW("_SoundDataPointer") + y - 1);
                p.M(0xBFDF) = 16 + 2;
                CommandEndSound();
                return;
            }
        }
    }

    void CommandEndSound() {
        p.V("previousCommand") = SOUND_COMMAND_END;
        p.V("_PsgPlayPosition") = SOUND_NOT_PLAYING;   // finishes the sound
        Cy(12 + 6);
    }

    void CommandEndFrameFlag() {
        p.V("previousCommand") = SOUND_COMMAND_END;
        Cy(6 + 6);
    }

    // Copies 14 values into the virtual registers; SoundUpdate50hz sends them (once), the envelope shape included
    void CommandSetBank(uint8_t y) {
        for (uint8_t x = 0; x < 14; x++) Virtual(x) = Data(y++);
        p.V("_PsgPlayPosition") = y;                   // save the new command position
        p.V("_PsgNeedUpdate") = 2;
        p.V("_PsgenvReset") = 1;                       // indicate that we want to force the env register
        Cy(2 + 14 * 18 - 1 + 4 + 2 + 4 + 2 + 3 + 3);
    }

    void CommandSoundWait(uint8_t y) {
        p.V("_PsgPlayDelay") = Data(y);
        y++;
        p.V("_PsgPlayPosition") = y;                   // save the new command position and quit
        Cy(21);
    }

    void CommandEndFrame(uint8_t y) {
        const uint8_t x = p.V("_PsgPlayLoopIndex");    // 0 is the first valid loop index
        Cy(4 + 2);
        bool update = x == 255;                        // no active loop?
        if (!update) {
            Cy(2 + 4 + 2);
            update = !p.M((uint16_t)(p.A("_PsgPlayLoopCount") + x));   // we are still looping
            if (!update) Cy(1);
        } else {
            Cy(3);
        }
        if (update) {
            // do_pointer_update: the data pointer moves on past this frame's commands
            p.SetVW("_SoundDataPointer", (uint16_t)(p.VW("_SoundDataPointer") + y));
            p.V("previousCommand") = SOUND_COMMAND_END;
            y = 0;
            Cy(26);
        }
        p.V("_PsgPlayPosition") = y;                   // skip_pointer_update: save the new command position
        Cy(4 + 6);
    }

    // SoundRead2 / SoundRead3: the register and its value(s) into _SoundRoutineTmp
    void SoundRead(uint8_t &y, int count) {
        for (int i = 0; i < count; i++) p.V("_SoundRoutineTmp", i) = Data(y++);
        p.V("_PsgPlayPosition") = y;                   // save the new command position
        Cy(6 + 10 * count + 4 + 6);
    }

    // _PsgSetVirtualAndActualRegister (+ its jsr), then on to read_command
    void SetVirtualAndActual(uint8_t reg, uint8_t value) {
        Cy(6);
        p.PsgSetVirtualAndActualRegister(reg, value);
    }

    // Adds the value to the virtual register (faster than reading the PSG's), then updates the real register
    void CommandAddValue(uint8_t y) {
        SoundRead(y, 2);
        const uint8_t reg = p.V("_SoundRoutineTmp", 0);
        const uint8_t value = (uint8_t)(p.M((uint16_t)(p.A("_PsgVirtualRegisters") + reg)) + p.V("_SoundRoutineTmp", 1));
        Cy(3 + 4 + 2 + 3 + 2 + 3);
        SetVirtualAndActual(reg, value);
        Cy(3);
    }

    // Should not be used to set the envelope shape register (he says): a 16 bit value into two registers
    void CommandSetValue2(uint8_t y) {
        SoundRead(y, 3);
        const uint8_t reg = p.V("_SoundRoutineTmp", 0);
        Cy(6);
        SetVirtualAndActual(reg, p.V("_SoundRoutineTmp", 1));
        Cy(2 + 3 + 3);
        SetVirtualAndActual((uint8_t)(reg + 1), p.V("_SoundRoutineTmp", 2));
        Cy(3);
    }

    void CommandSetValue(uint8_t y) {
        SoundRead(y, 2);
        const uint8_t reg = p.V("_SoundRoutineTmp", 0), value = p.V("_SoundRoutineTmp", 1);
        Cy(3 + 3 + 2 + 3);
        if (reg == 13) { p.V("_PsgenvReset") = reg; Cy(2); }   // sty: 13, any non-zero value forces register 13
        Cy(2 + 3);
        SetVirtualAndActual(reg, value);
        Cy(3);
    }

    void CommandLoopStart(uint8_t y) {
        const uint8_t x = ++p.V("_PsgPlayLoopIndex");  // 0 is the first valid loop index
        const uint8_t count = Data(y);                 // loop count
        y++;
        p.V("_PsgPlayPosition") = y;
        p.M((uint16_t)(p.A("_PsgPlayLoopCount") + x)) = count;     // the number of iterations to perform
        p.M((uint16_t)(p.A("_PsgPlayLoopPosition") + x)) = y;      // the looping position
        Cy(36);
    }

    void CommandLoopEnd(uint8_t y) {
        const uint8_t x = p.V("_PsgPlayLoopIndex");
        uint8_t &count = p.M((uint16_t)(p.A("_PsgPlayLoopCount") + x));
        if (--count) {                                 // one more iteration
            p.V("_PsgPlayPosition") = p.M((uint16_t)(p.A("_PsgPlayLoopPosition") + x));
            Cy(24);
        } else {
            p.V("_PsgPlayLoopIndex")--;                // end_loop
            p.V("_PsgPlayPosition") = y;
            Cy(27);
        }
    }
};

// SoundUpdate50hz's work (the interrupt jsr's it; _PsgStopSoundAndForceUpdate falls into it)
void SoundUpdate50hzBody(Port &p) {
    uint8_t &needUpdate = p.V("_PsgNeedUpdate");
    if (!needUpdate) { p.psgCycle += 4 + 2 + 6; return; }
    p.psgCycle += 4 + 3 + 2 + 4;
    // 2 (a sound bank) asks for this one update; 1 (the music, a stop) for one every frame from now on
    needUpdate &= 1;

    // Experimental code (his words): mixing sound effects with a music track. Voice ABC / Noise ABC / Envelope
    const uint8_t mask = p.V("_MusicMixerMask");       // E CBA CBA
    p.psgCycle += 4;
    static const char *const freq[3] = {"_PsgfreqA", "_PsgfreqB", "_PsgfreqC"};
    static const char *const musicFreq[3] = {"_MusicPsgfreqA", "_MusicPsgfreqB", "_MusicPsgfreqC"};
    static const char *const volume[3] = {"_PsgvolumeA", "_PsgvolumeB", "_PsgvolumeC"};
    static const char *const musicVolume[3] = {"_MusicPsgvolumeA", "_MusicPsgvolumeB", "_MusicPsgvolumeC"};
    for (int i = 0; i < 3; i++) {
        if (!(mask & (1 << i))) { p.psgCycle += 5; continue; }
        p.V(freq[i], 0) = p.V(musicFreq[i], 0);
        p.V(freq[i], 1) = p.V(musicFreq[i], 1);
        p.V(volume[i]) = p.V(musicVolume[i]);
        p.psgCycle += 4 + 18;
    }
    if (mask & 8) {                                    // bit 3 (envelope)
        p.V("_PsgfreqShape", 0) = p.V("_MusicPsgfreqShape", 0);
        p.V("_PsgfreqShape", 1) = p.V("_MusicPsgfreqShape", 1);
        p.V("_PsgenvShape") = p.V("_MusicPsgenvShape");
        p.V("_PsgenvReset") = p.V("_MusicPsgenvReset");
        p.psgCycle += 4 + 24;
    } else {
        p.psgCycle += 5;
    }
    uint8_t &mixer = p.V("_Psgmixer");
    p.psgCycle += 4 + 2;
    if (mask) {
        mixer = (uint8_t)((mixer & (mask ^ 255)) | (p.V("_MusicPsgmixer") & mask));
        p.psgCycle += 21;
    } else {
        p.psgCycle += 1;
    }
    mixer |= 0xC0;                                     // making sure we don't break things on the IO ports (the keyboard)
    p.psgCycle += 8 + 2;

    const uint16_t virtualRegisters = p.A("_PsgVirtualRegisters");
    uint8_t y = 0;
    for (; y < 13; y++) {                              // register_loop
        p.psgCycle += 4 + 6;
        p.PsgSetRegister(y, p.M((uint8_t)(virtualRegisters + y)));
        p.psgCycle += y < 12 ? 7 : 6;
    }
    // Special case for the envelope shape: changing it resets the envelope
    uint8_t &envReset = p.V("_PsgenvReset");
    p.psgCycle += 3 + 2;
    if (envReset) {
        p.psgCycle += 4 + 6;
        p.PsgSetRegister(y, p.M((uint8_t)(virtualRegisters + y)));
        envReset = 0;                                  // reset, so we don't update it next time
        p.psgCycle += 5;
    } else {
        p.psgCycle += 1;
    }
    p.psgCycle += 6;
}

}

// IrqTasksHighSpeed / SoundUpdateHighSpeed: the interrupt's first duty in every 200 Hz tick
void Port::SoundUpdateHighSpeed() {
    if (!KernelInterruptInstalled(*this)) return;
    // A new tick on the AY's time line: everything before it has been written
    {
        std::lock_guard<std::mutex> l(psgLock);
        psgTick++;
        psgProduced = psgTick * PSG_TICK_CYCLES;
    }
    if (V("_IrqCounter") == 4) {                       // the first tick of a frame: last frame's audio share
        audioIrqCycles = audioIrqCount;
        audioIrqCount = 0;
    }
    psgCycle = IRQ_ENTRY_CYCLES;
    SoundCode(*this).ReadCommand();
    audioIrqCount += psgCycle - IRQ_ENTRY_CYCLES;
}

// The interrupt's 50 Hz PSG update: the music's reserved channels mixed in, then registers 0-12 sent, and 13 when asked
void Port::SoundUpdate50hz() {
    if (!KernelInterruptInstalled(*this)) return;
    const int start = psgCycle;
    psgCycle += 6;                                     // jsr
    SoundUpdate50hzBody(*this);
    audioIrqCount += psgCycle - start;
}

// The default "StopSound" only works with the interrupt running and does not filter the music mask (his words): this one
// releases the music's channels, silences the three voices and updates the AY at once
void Port::PsgStopSoundAndForceUpdate() {
    V("_MusicMixerMask") = 0;
    psgCycle += 2 + 4 + 6;
    PsgStopSound();
    SoundUpdate50hzBody(*this);
}

// y = register number, x = register value: the virtual register (zero page, stx _PsgVirtualRegisters,y) and the AY
void Port::PsgSetVirtualAndActualRegister(uint8_t reg, uint8_t value) {
    M((uint8_t)(A("_PsgVirtualRegisters") + reg)) = value;
    psgCycle += 4;
    PsgSetRegister(reg, value);
}

// One register written into the AY through the VIA: the register number on port A with BDIR+BC1 (select), idle, the
// value on port A with BDIR (write), idle. The VIA's port A and PCR keep what he wrote; the AY takes the value on the
// write strobe, 33 cycles into the routine.
void Port::PsgSetRegister(uint8_t reg, uint8_t value) {
    M(via_porta) = reg;
    uint8_t pcr = (uint8_t)(M(via_pcr) | 0xEE);        // $EE: BDIR+BC1 = select register
    M(via_pcr) = pcr;
    pcr ^= 0x22;                                       // $EE^$22=$CC: BDIR+BC1 back to idle
    M(via_pcr) = pcr;
    V("_SoundPsgTemp") = pcr;                          // save the idle PCR value
    M(via_porta) = value;                              // the register value, directly from X
    M(via_pcr) = (uint8_t)(pcr | 0x20);                // $CC|$20=$EC: BDIR = write mode
    const uint64_t at = psgTick * PSG_TICK_CYCLES + (uint64_t)std::min(psgCycle + 33, PSG_TICK_CYCLES - 1);
    {
        std::lock_guard<std::mutex> l(psgLock);
        if (reg < 16) psgRegs[reg] = value;
        if (reg < 16 && audioListening) {
            if (psgQueue.size() >= 65536) {            // nobody has listened for a long while: start afresh from psgRegs
                psgQueue.clear();
                audioResync = true;
            } else {
                psgQueue.push_back({at, reg, value});
            }
        }
    }
    if (onPsgWrite && reg < 16) onPsgWrite(reg, value, at);
    M(via_pcr) = V("_SoundPsgTemp");                   // restore the idle state
    psgCycle += 46;
}

void Port::PsgStopSound() {
    V("_PsgvolumeA") = 0;
    V("_PsgvolumeB") = 0;
    V("_PsgvolumeC") = 0;
    V("_PsgNeedUpdate") = 1;
}

// ==== akyplayer.s =======================================================================================================
//
// His build's player configuration (the songs' playerconfig flags gathered at the top of akyplayer.s) has no hardware
// sounds: only "no software no hardware" and "software only" register blocks are assembled, the bits that would pick
// a hardware sound are shifted out and ignored, and registers 11-13 are never touched. The disassembly of his
// KernelProgram.o confirms it.

namespace {

// Each channel's self-modified operands and opcodes
struct AkyChannel { const char *wait, *trackLow, *trackHigh, *lineState, *ptRegisterBlock; };
const AkyChannel kAky[3] = {
    {"PLY_AKY_CHANNEL1_WAITBEFORENEXTREGISTERBLOCK", "auto_chan1_track_low", "auto_chan1_track_high",
     "PLY_AKY_CHANNEL1_REGISTERBLOCKLINESTATE_OPCODE", "PLY_AKY_CHANNEL1_PTREGISTERBLOCK"},
    {"PLY_AKY_CHANNEL2_WAITBEFORENEXTREGISTERBLOCK", "auto_chan2_track_low", "auto_chan2_track_high",
     "PLY_AKY_CHANNEL2_REGISTERBLOCKLINESTATE_OPCODE", "PLY_AKY_CHANNEL2_PTREGISTERBLOCK"},
    {"PLY_AKY_CHANNEL3_WAITBEFORENEXTREGISTERBLOCK", "auto_chan3_track_low", "auto_chan3_track_high",
     "PLY_AKY_CHANNEL3_REGISTERBLOCKLINESTATE_OPCODE", "PLY_AKY_CHANNEL3_PTREGISTERBLOCK"},
};

// PLY_AKY_READREGISTERBLOCK and its branches. The carry is followed as the 6502 has it: its leftovers land in ACCA's
// high bits (then in the volume registers' unused bits) and, through "ror r7", in bit 7 of the music's mixer value.
struct RegisterBlock {
    Port &p;
    bool c;                                            // the 6502's carry
    uint8_t x;                                         // X: the channel's frequency register (0, 2, 4)
    uint8_t &acca, &accb, &volumeRegister, &r7;
    RegisterBlock(Port &port, bool carry, uint8_t frequencyRegister)
        : p(port), c(carry), x(frequencyRegister), acca(port.V("ACCA")), accb(port.V("ACCB")),
          volumeRegister(port.V("volumeRegister")), r7(port.V("r7")) {}
    void Cy(int n) { p.psgCycle += n; }

    // lda (ptr_music),y (y is 0 all the time) then inc ptr_music, 16 bits
    uint8_t Next() {
        const uint16_t ptr = p.VW("ptr_music");
        p.SetVW("ptr_music", (uint16_t)(ptr + 1));
        Cy((ptr & 0xFF) == 0xFF ? 17 : 13);
        return p.M(ptr);
    }
    void Ror(uint8_t &v) { const bool out = v & 1; v = (uint8_t)((v >> 1) | (c ? 0x80 : 0)); c = out; }
    void Rol(uint8_t &v) { const bool out = v & 0x80; v = (uint8_t)((v << 1) | (c ? 1 : 0)); c = out; }
    uint8_t &MusicRegister(uint8_t index) { return p.M((uint8_t)(p.A("_MusicPsgVirtualRegisters") + index)); }
    // stx save_x / ldx volumeRegister / lda ACCA / sta _MusicPsgVirtualRegisters,x / ldx save_x
    void SendVolume() {
        p.V("save_x") = x;
        MusicRegister(volumeRegister) = acca;
        Cy(18);
    }
    void OpenNoise() { r7 &= 0xDF; Cy(8); }           // reset bit 5 (open)
    void CloseSound() { r7 |= 0x04; Cy(8); }          // set bit 2 (close)
    void ReadNoise() { p.V("PLY_AKY_PSGREGISTER6") = Next(); Cy(4); }

    // In: ptr_music on the first byte, the carry clear for the initial state, set for the others
    void Read() {
        Cy(3);                                         // php
        acca = Next();
        Cy(3 + 4);                                     // sta ACCA, plp
        if (c) { Cy(2 + 3); NonInitialState(); return; }
        Cy(3);
        // Initial state
        Ror(acca);
        Cy(5);
        if (c) { Cy(2 + 3); IsSoftwareOnlyOrSoftwareAndHardware(); return; }
        Cy(3);
        Ror(acca);                                     // (hardware only? not in this configuration)
        Cy(5);
        IsNoSoftwareNoHardware();
    }

    // PLY_AKY_RRB_IS_NOSOFTWARENOHARDWARE
    void IsNoSoftwareNoHardware() {
        Ror(acca);                                     // noise?
        Cy(5);
        if (c) { Cy(2); ReadNoise(); OpenNoise(); } else Cy(3);
        // PLY_AKY_RRB_NIS_NOSOFTWARENOHARDWARE_READVOLUME: the volume is now in b0-b3 (no "and %1111", bit 7 was 0)
        SendVolume();
        volumeRegister++;                              // increases the volume register
        x += 2;                                        // increases the frequency register
        Cy(9);
        CloseSound();                                  // closes the sound channel
        Cy(6);
    }

    // PLY_AKY_RRB_IS_SOFTWAREONLYORSOFTWAREANDHARDWARE: software only (the other case is not assembled)
    void IsSoftwareOnlyOrSoftwareAndHardware() {
        Ror(acca);                                     // (software and hardware? not in this configuration)
        Cy(5);
        // Software only. Structure: 0vvvvntt
        Ror(acca);                                     // noise?
        Cy(5);
        if (c) { Cy(2); ReadNoise(); OpenNoise(); } else Cy(3);
        // PLY_AKY_RRB_IS_SOFTWAREONLY_NONOISE: the volume (b0-b3; his comment: no "and %1111" needed), then the period
        SendVolume();
        volumeRegister++;
        Cy(5);
        MusicRegister(x) = Next();                     // LSB of the software period
        x++;
        Cy(4 + 2);
        MusicRegister(x) = Next();                     // MSB of the software period
        x++;
        Cy(4 + 2 + 6);
    }

    // PLY_AKY_RRB_NONINITIALSTATE (and PLY_AKY_RRB_NIS_NOSOFTWARENOHARDWARE_LOOP, which comes back to it)
    void NonInitialState() {
        for (;;) {
            Ror(acca);
            Cy(5);
            if (c) { Cy(4); NisSoftwareOnlyOrSoftwareAndHardware(); return; }   // (the bcs crosses into page $0E)
            Cy(2);
            Ror(acca);                                 // (hardware only? not in this configuration)
            Cy(5);
            // No software, no hardware, OR loop
            accb = acca;
            const uint8_t a = acca & 3;                // bit 3: loop?/volume bit 0, bit 2: volume?
            c = a >= 2;                                // cmp #2
            Cy(3 + 3 + 2 + 2);
            if (a == 2) {                              // no volume, yet the volume is >0: it means loop
                Cy(3);
                // PLY_AKY_RRB_NIS_NOSOFTWARENOHARDWARE_LOOP: the next pointer to this register block, then its first
                // byte; the carry is the cmp's (set): we know it is not an initial state
                acca = Next();
                Cy(3);
                const uint16_t ptr = p.VW("ptr_music");
                p.V("ptr_music", 1) = p.M(ptr);
                p.V("ptr_music", 0) = acca;
                Cy(5 + 3 + 3 + 3);
                acca = Next();
                Cy(3);
                continue;
            }
            Cy(2);
            // No loop: so "no software no hardware". Closes the sound channel
            CloseSound();
            uint8_t v = accb;                          // volume? bit 2 - 2
            Ror(v);
            Cy(3 + 2);
            if (c) {
                acca = v & 15;
                Cy(2 + 2 + 3);
                SendVolume();
            } else {
                Cy(3);
            }
            // PLY_AKY_RRB_NIS_NOVOLUME: this must be done in all cases
            volumeRegister++;
            x += 2;
            Cy(9 + 5);
            if (!(accb & 0x20)) { Cy(2 + 6); return; }  // noise? was on bit 7, but there has been two shifts
            Cy(3);
            ReadNoise();
            OpenNoise();
            Cy(6);
            return;
        }
    }

    // PLY_AKY_RRB_NIS_SOFTWAREONLYORSOFTWAREANDHARDWARE: software only (the other case is not assembled)
    void NisSoftwareOnlyOrSoftwareAndHardware() {
        Ror(acca);                                     // (software and hardware? not in this configuration)
        Cy(5);
        // Software only. Structure: mspnoise lsp v v v v (0 1)
        accb = acca;
        acca &= 15;                                    // the volume (already shifted)
        Cy(3 + 3 + 2 + 3);
        SendVolume();
        volumeRegister++;
        Cy(5 + 5);
        if (accb & 0x10) {                             // LSP? (least significant byte of the period) was bit 6
            Cy(2);
            MusicRegister(x) = Next();                 // the frequency register is not increased on purpose
            Cy(4);
        } else {
            Cy(3);
        }
        // PLY_AKY_RRB_NIS_SOFTWAREONLY_NOLSP: MSP and/or noise? (most significant byte of the period) was bit 7
        Cy(5);
        if (!(accb & 0x20)) {
            Cy(2);
            x += 2;
            Cy(4 + 6);
            return;
        }
        Cy(3);
        // PLY_AKY_RRB_NIS_SOFTWAREONLY_MSPANDMAYBENOISE: nipppp (n = new noise? i = is noise? p = MSB period)
        acca = Next();
        Cy(3);
        x++;                                           // was not increased before
        MusicRegister(x) = acca;                       // useless bits at the end, not a problem (his words)
        x++;
        Cy(2 + 3 + 4 + 2);
        Rol(acca);                                     // carry = is noise?
        Cy(5);
        if (!c) { Cy(2 + 6); return; }
        Cy(3);
        OpenNoise();
        Rol(acca);                                     // is there a new noise value?
        Cy(5);
        if (!c) { Cy(2 + 6); return; }
        Cy(3);
        ReadNoise();
        Cy(6);
    }
};

// PLY_AKY_CHANNELn_WAITBEFORENEXTREGISTERBLOCK: frames to wait before the channel's next register block. When it runs
// out (or the pattern is new: over), the next block comes from the channel's track, read from its initial state.
void ChannelWait(Port &p, int ch, bool over) {
    const AkyChannel &k = kAky[ch];
    uint8_t &acca = p.V("ACCA");
    if (!over) {
        acca = (uint8_t)(p.V(k.wait, 1) - 1);          // lda #n / sta ACCA / dec ACCA
        p.psgCycle += 2 + 3 + 5;
        if (acca) {
            p.psgCycle += 3;
            p.V(k.wait, 1) = acca;                     // PLY_AKY_CHANNELn_REGISTERBLOCK_PROCESS
            p.psgCycle += 7;
            return;
        }
        p.psgCycle += 2;
    }
    // _WAITBEFORENEXTREGISTERBLOCK_OVER: this register block is finished; obviously, the next starts at the initial state
    p.V(k.lineState) = OPCODE_CLC;
    // _PTTRACK: the track gives the block's duration and address
    uint8_t &dtLo = p.V("pt2_DT", 0), &dtHi = p.V("pt2_DT", 1);
    dtLo = p.V(k.trackLow);
    dtHi = p.V(k.trackHigh);
    const uint16_t track = p.VW("pt2_DT");
    p.psgCycle += ((track & 0xFF) + 2 > 0xFF) + ((track & 0xFF) + 1 > 0xFF);   // lda (pt2_DT),y crossing a page
    acca = p.M(track);
    p.V("ptr_music", 0) = p.M((uint16_t)(track + 1));
    p.V("ptr_music", 1) = p.M((uint16_t)(track + 2));
    const uint16_t next = (uint16_t)(track + 3);
    p.V(k.trackLow) = (uint8_t)next;
    p.V(k.trackHigh) = (uint8_t)(next >> 8);
    p.V(k.ptRegisterBlock, 1) = p.V("ptr_music", 0);
    p.V(k.ptRegisterBlock, 5) = p.V("ptr_music", 1);
    p.V(k.wait, 1) = acca;                             // _REGISTERBLOCK_PROCESS
    p.psgCycle += 6 + 10 + 2 + 8 + 2 + 8 + 2 + 8 + 20 + 14 + 7;
}

}

// _StartMusic, as his PlayMusic(mixer,music) macro calls it: param0 = the song, MusicMixerMask = the channels it takes.
// Skips the song's header (its PSGs) to the linker and arms the player.
void Port::StartMusic(uint8_t mixerMask, uint16_t music) {
    SetVW("_param0", music);
    V("_MusicMixerMask") = mixerMask;
    if (!V("_gMusicEnabled")) return;
    V("_MusicLoopIndex") = 0;
    V("_MusicEvent") = 0;
    uint16_t ptr = VW("_param0");                      // save the pointer to the music
    SetVW("ptr_music", ptr);
    uint8_t &acca = V("ACCA");
    acca = M((uint16_t)(ptr + 1));                     // skips the format version; the channel count
    ptr = (uint16_t)(ptr + 2);
    SetVW("ptr_music", ptr);
    for (;;) {                                         // scan_header_loop: there is always at least one PSG to skip
        ptr = (uint16_t)(ptr + 4);
        SetVW("ptr_music", ptr);
        const bool carry = acca >= 3;                  // sec / sbc #3: a PSG is three channels
        const uint8_t a = (uint8_t)(acca - 3);
        if (!a) break;
        acca = a;
        if (!carry) break;                             // security in case the channels are not a multiple of 3
    }
    V("auto_linker_low") = (uint8_t)ptr;               // ptData now points on the linker
    V("auto_linker_high") = (uint8_t)(ptr >> 8);
    for (const AkyChannel &k : kAky) V(k.lineState) = OPCODE_CLC;
    V("auto_pattern_low") = 1;
    V("auto_pattern_high") = 0;
    V("auto_play_stop") = OPCODE_NOP;                  // enable the music player frame callback
}

// _EndMusic (= _ByteStreamCommand_STOP_MUSIC): releases the music's channels, stops the player, silences the voices
void Port::StopMusic() {
    V("_MusicMixerMask") = 0;                          // release all the reserved channels
    V("_MusicLoopIndex") = 0;
    V("auto_play_stop") = OPCODE_RTS;                  // disable the music player frame callback
    PsgStopSound();
}

// _PlayMusicFrame: one 50 Hz frame of the song into _MusicPsgVirtualRegisters (SoundUpdate50hz sends them)
void Port::PlayMusicFrame() {
    if (!KernelInterruptInstalled(*this)) return;
    psgCycle += IRQ_KEYBOARD_CYCLES;                   // the interrupt has scanned the keyboard first
    const int start = psgCycle;
    psgCycle += 6;                                     // jsr
    if (V("auto_play_stop") == OPCODE_RTS) {           // no music: the patched RTS
        psgCycle += 6;
        audioIrqCount += psgCycle - start;
        return;
    }
    V("_PsgNeedUpdate") = 1;
    psgCycle += 2 + 6;
    uint8_t &ptrLo = V("ptr_music", 0), &ptrHi = V("ptr_music", 1);

    // PLY_AKY_PATTERNFRAMECOUNTER: the frames left in the pattern
    ptrLo = V("auto_pattern_low");
    ptrHi = V("auto_pattern_high");
    psgCycle += 13;
    if (!ptrLo) { ptrHi--; psgCycle += 2 + 5; } else psgCycle += 3;
    ptrLo--;
    psgCycle += 5 + 6;
    if (ptrLo | ptrHi) {
        V("auto_pattern_low") = ptrLo;
        V("auto_pattern_high") = ptrHi;
        psgCycle += 2 + 17;
        ChannelWait(*this, 0, false);
    } else {
        psgCycle += 3;
        // PLY_AKY_PATTERNFRAMECOUNTER_OVER: the pattern is over; the linker gives the next one
        V("_MusicLoopIndex")++;                        // just a simple counter incrementing each time a new pattern starts
        uint8_t &dtLo = V("pt2_DT", 0), &dtHi = V("pt2_DT", 1);
        dtLo = V("auto_linker_low");
        dtHi = V("auto_linker_high");
        auto linker = [&](uint8_t y) {                 // lda (pt2_DT),y: one cycle more when it crosses a page
            const uint16_t base = VW("pt2_DT");
            if ((base & 0xFF) + y > 0xFF) psgCycle++;
            return M((uint16_t)(base + y));
        };
        uint8_t y = 0;
        ptrLo = linker(y);                             // the duration of the pattern, or 0 at the end of the song
        y++;
        ptrHi = linker(y);
        psgCycle += 6 + 10 + 2 + 8 + 2 + 8 + 3 + 3;
        if (!(ptrLo | ptrHi)) {
            // end_of_song: Y is 1 here, which tells the game the song has passed its end. Where to loop?
            V("_MusicEvent") = y;
            y++;
            ptrLo = linker(y);
            y++;
            dtHi = linker(y);                          // read through the old pointer, kept as the new one's high byte
            dtLo = ptrLo;                              // we directly point on the frame counter of the pattern to loop to
            y = 0;
            ptrLo = linker(y);                         // the duration again (the song has at least one pattern)
            y++;
            ptrHi = linker(y);
            psgCycle += 49;                            // (the bne above was not taken: one cycle less)
        }
        // PLY_AKY_LINKERNOTENDSONG
        V("auto_pattern_low") = ptrLo;
        V("auto_pattern_high") = ptrHi;
        for (const AkyChannel &k : kAky) {
            y++;
            V(k.trackLow) = linker(y);
            y++;
            V(k.trackHigh) = linker(y);
        }
        const uint16_t next = (uint16_t)(VW("pt2_DT") + 8);
        V("auto_linker_low") = (uint8_t)next;
        V("auto_linker_high") = (uint8_t)(next >> 8);
        // Resets the register blocks of the channels >1 (the first one is skipped so it does not need it)
        V(kAky[1].wait, 1) = 1;
        V(kAky[2].wait, 1) = 1;
        psgCycle += 113;
        ChannelWait(*this, 0, true);
    }
    ChannelWait(*this, 1, false);
    ChannelWait(*this, 2, false);

    // Reading the register blocks: R7 starts fully sound-open but noise-closed, shifted twice to the left; the
    // channels shift it back as they go
    V("volumeRegister") = 8;                           // the first volume register
    uint8_t x = 0;                                     // the first frequency register
    uint8_t &r7 = V("r7");
    r7 = 0xE0;
    psgCycle += 2 + 3 + 2 + 2 + 2 + 3;
    bool carry = false;
    for (int ch = 0; ch < 3; ch++) {
        const AkyChannel &k = kAky[ch];
        if (ch == 1) { carry = r7 & 1; r7 >>= 1; psgCycle += 5; }                                  // lsr r7
        if (ch == 2) { const bool out = r7 & 1; r7 = (uint8_t)((r7 >> 1) | (carry ? 0x80 : 0)); carry = out; psgCycle += 5; }   // ror r7
        V("ptr_music", 0) = V(k.ptRegisterBlock, 1);   // points on the data of the register block to read
        V("ptr_music", 1) = V(k.ptRegisterBlock, 5);
        carry = V(k.lineState) == OPCODE_SEC;          // clc (initial state) / sec (non initial state)
        psgCycle += 10 + 2 + 6;
        RegisterBlock block(*this, carry, x);
        block.Read();
        carry = block.c;
        x = block.x;
        V(k.lineState) = OPCODE_SEC;                   // no more initial state
        V(k.ptRegisterBlock, 1) = V("ptr_music", 0);   // the new pointer on the register block
        V(k.ptRegisterBlock, 5) = V("ptr_music", 1);
        psgCycle += 6 + 14;
    }
    // Almost all the channel registers are set: now the remaining ones (7, 6). Register 7 first, on purpose
    V("_MusicPsgmixer") = r7;                          // he notes: should probably avoid overwriting the effects' channels
    V("_MusicPsgfreqNoise") = V("PLY_AKY_PSGREGISTER6");
    psgCycle += 6 + 7 + 6;
    audioIrqCount += psgCycle - start;
}

// ==== the AY-3-8912 =====================================================================================================
//
// The chip at the Oric's 1 MHz, ticking at a 1/8 of it like the real one's counters:
//   tone     three counters; a channel's square wave flips every TP steps (TP 0 acts as 1): 1 MHz / (16 TP)
//   noise    a 17-bit LFSR (taps 0 and 3) shifted every 2 NP steps (NP 0 acts as 1): 1 MHz / (16 NP)
//   envelope 16 levels per segment, a step every 2 EP steps (EP 0 acts as 1): a segment lasts 256 EP cycles; all 16
//            shapes; writing register 13 restarts it
//   mixer    a channel sounds while (tone or tone off) and (noise or noise off); register 7, bits 0-2 / 3-5
//   volume   4 bits through the chip's logarithmic DAC, or the envelope when bit 4 is set
// The Oric ties the three outputs together: mono, the sum of the channels. Its amplifier is AC coupled: a gentle
// 20 Hz high-pass takes away the DC (a channel with tone and noise off at volume > 0 is a level, not a sound).

namespace {

// The AY-3-8910/8912 DAC: the 16 volume levels measured on a real chip, normalised (as published with Peter
// Sovietov's Ayumi). Roughly 3 dB per step at the top, flatter at the bottom.
const double kAyLevel[16] = {
    0.0, 0.00999465934234, 0.0144502937362, 0.0210574502174, 0.0307011520562, 0.0455481803616, 0.0644998855573,
    0.107362478065, 0.126588845655, 0.20498970016, 0.292210269322, 0.372838941024, 0.492530708782, 0.635324635691,
    0.805584802014, 1.0,
};

// Envelope shapes as two segments; after a sliding second segment the shape goes back to the first
enum : uint8_t { ENV_DOWN, ENV_UP, ENV_HOLD_TOP, ENV_HOLD_BOTTOM };
const uint8_t kEnvelope[16][2] = {
    {ENV_DOWN, ENV_HOLD_BOTTOM}, {ENV_DOWN, ENV_HOLD_BOTTOM}, {ENV_DOWN, ENV_HOLD_BOTTOM}, {ENV_DOWN, ENV_HOLD_BOTTOM},   // \___
    {ENV_UP, ENV_HOLD_BOTTOM}, {ENV_UP, ENV_HOLD_BOTTOM}, {ENV_UP, ENV_HOLD_BOTTOM}, {ENV_UP, ENV_HOLD_BOTTOM},           // /___
    {ENV_DOWN, ENV_DOWN},         // 8  \\\\  .
    {ENV_DOWN, ENV_HOLD_BOTTOM},  // 9  \___
    {ENV_DOWN, ENV_UP},           // 10 \/\/
    {ENV_DOWN, ENV_HOLD_TOP},     // 11 \"""
    {ENV_UP, ENV_UP},             // 12 ////
    {ENV_UP, ENV_HOLD_TOP},       // 13 /"""
    {ENV_UP, ENV_DOWN},           // 14 /\/\  .
    {ENV_UP, ENV_HOLD_BOTTOM},    // 15 /___
};

void EnvelopeSegmentStart(Port::AySynth &s) {
    const uint8_t k = kEnvelope[s.regs[13] & 15][s.envSegment];
    s.envLevel = (k == ENV_DOWN || k == ENV_HOLD_TOP) ? 15 : 0;
}

void AyWrite(Port::AySynth &s, uint8_t reg, uint8_t value) {
    if (reg > 13) return;                              // the I/O port (the keyboard's columns) makes no sound
    s.regs[reg] = value;
    if (reg == 13) {                                   // a new shape restarts the envelope
        s.envCount = 0;
        s.envSegment = 0;
        EnvelopeSegmentStart(s);
    }
}

// One step of the chip's counters (1 MHz / 8)
void AyStep(Port::AySynth &s) {
    for (int i = 0; i < 3; i++) {
        int period = ((s.regs[2 * i + 1] & 15) << 8) | s.regs[2 * i];
        if (!period) period = 1;
        if (++s.tone[i] >= period) { s.tone[i] = 0; s.toneOut[i] ^= 1; }
    }
    int noise = s.regs[6] & 31;
    if (!noise) noise = 1;
    if (++s.noiseCount >= 2 * noise) {
        s.noiseCount = 0;
        const uint32_t bit = (s.lfsr ^ (s.lfsr >> 3)) & 1;
        s.lfsr = (s.lfsr >> 1) | (bit << 16);
    }
    int envelope = s.regs[11] | (s.regs[12] << 8);
    if (!envelope) envelope = 1;
    if (++s.envCount >= 2 * envelope) {
        s.envCount = 0;
        switch (kEnvelope[s.regs[13] & 15][s.envSegment]) {
        case ENV_DOWN:
            if (--s.envLevel < 0) { s.envSegment ^= 1; EnvelopeSegmentStart(s); }
            break;
        case ENV_UP:
            if (++s.envLevel > 15) { s.envSegment ^= 1; EnvelopeSegmentStart(s); }
            break;
        default:
            break;
        }
    }
}

// The three channels' sum, 0..3
double AyOutput(const Port::AySynth &s) {
    const uint8_t mixer = s.regs[7];
    const int noise = s.lfsr & 1;
    double sum = 0;
    for (int i = 0; i < 3; i++) {
        const int toneOff = (mixer >> i) & 1, noiseOff = (mixer >> (i + 3)) & 1;
        if (!((s.toneOut[i] | toneOff) & (noise | noiseOff))) continue;
        const uint8_t v = s.regs[8 + i];
        sum += kAyLevel[(v & 0x10) ? s.envLevel : (v & 15)];
    }
    return sum;
}

}

// The host's audio thread: <samples> mono samples at <sampleRate>. The register writes play at their times, a few
// frames (audioLatencyFrames) behind the newest tick, so the host's frames may come unevenly. If the frames stop
// (pause), the chip holds its last registers, as the real one would; if they come faster or slower than the sound
// plays, the writes' time line is eased by up to 0.5 % (their timing only: the pitch stays exact), and pulled back
// in one jump when it drifts beyond 8 frames.
int Port::AudioRender(int16_t *out, int samples, int sampleRate) {
    AySynth &s = ay;
    uint64_t produced;
    bool resync = false;
    uint8_t regs[16];
    {
        std::lock_guard<std::mutex> l(psgLock);
        if (audioResync) {
            resync = true;
            audioResync = false;
            psgQueue.clear();
            std::copy(psgRegs, psgRegs + 16, regs);
        }
        audioListening = true;
        s.pending.insert(s.pending.end(), psgQueue.begin(), psgQueue.end());
        psgQueue.clear();
        produced = psgProduced;
    }
    if (resync) {
        const double dcIn = s.dcIn, dcOut = s.dcOut;
        s = AySynth();
        s.dcIn = dcIn;
        s.dcOut = dcOut;
        for (uint8_t r = 0; r < 14; r++) AyWrite(s, r, regs[r]);
        s.level = AyOutput(s);
    }
    if (sampleRate <= 0 || samples <= 0) return 0;

    const double frame = 4.0 * PSG_TICK_CYCLES;
    const double latency = std::max(1, audioLatencyFrames) * frame;
    if (!s.started) {
        s.eventTime = (double)produced - latency;
        s.started = true;
    }
    const double lag = (double)produced - s.eventTime;
    if (lag < 0 || lag > latency + 8 * frame) s.eventTime = (double)produced - latency;
    const double rate = 1.0 + std::max(-0.005, std::min(0.005, (lag - latency) / 4e6));
    const double cyclesPerSample = 1e6 / sampleRate;
    const double stepsPerSample = cyclesPerSample / 8.0;
    const double dcPole = std::exp(-2.0 * 3.14159265358979323846 * 20.0 / sampleRate);
    const double scale = 32767.0 / 3.0 * audioGain;

    size_t next = 0;
    for (int n = 0; n < samples; n++) {
        bool wrote = false;
        while (next < s.pending.size() && (double)s.pending[next].cycle <= s.eventTime) {
            AyWrite(s, s.pending[next].reg, s.pending[next].value);
            next++;
            wrote = true;
        }
        if (wrote) s.level = AyOutput(s);
        s.eventTime += cyclesPerSample * rate;

        // The chip's output averaged over the sample (a box filter over its 125 kHz steps)
        double sum = 0, left = stepsPerSample;
        while (left > 1e-12) {
            const double take = std::min(left, 1.0 - s.phase);
            sum += take * s.level;
            s.phase += take;
            left -= take;
            if (s.phase >= 1.0 - 1e-12) {
                s.phase = 0;
                AyStep(s);
                s.level = AyOutput(s);
            }
        }
        const double x = sum / stepsPerSample;
        const double y = x - s.dcIn + dcPole * s.dcOut;   // AC coupling; stays within +-3, the input's range
        s.dcIn = x;
        s.dcOut = y;
        const double v = std::round(y * scale);
        out[n] = (int16_t)std::max(-32767.0, std::min(32767.0, v));
    }
    s.pending.erase(s.pending.begin(), s.pending.begin() + (std::ptrdiff_t)next);
    return samples;
}

// Drop whatever is queued and let the chip take the registers as they are now (call when the game restarts)
void Port::AudioReset() {
    std::lock_guard<std::mutex> l(psgLock);
    psgQueue.clear();
    audioResync = true;
}

}
