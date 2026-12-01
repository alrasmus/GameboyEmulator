# Game Boy Emulator

A Nintendo Game Boy (DMG) emulator written in C# on .NET. It is being built incrementally as a learning project, with a focus on understanding the Game Boy's hardware and CPU instruction set.

## Current Status

The **CPU instruction set is fully implemented**: all 245 valid unprefixed opcodes and all 256 CB-prefixed opcodes. The CPU has not yet been validated against hardware test ROMs, and the rest of the system (timing, interrupts, graphics, input) is still to come.

### Implemented

- **Cartridge:** loads a ROM from a file or byte array and parses the header (title, cartridge type, ROM size code).
- **Memory:** flat 64 KB memory.
- **Memory bus:** routes reads and writes between the cartridge and memory. ROM (`0x0000`–`0x7FFF`) is read-only. Other addresses currently fall through to flat memory.
- **CPU:**
  - 8-bit registers `A`, `B`, `C`, `D`, `E`, `H`, `L`, and 16-bit pairs `AF`, `BC`, `DE`, `HL`, plus `SP` and `PC`.
  - Flag register (`Z`, `N`, `H`, `C`) with the low nibble of `F` always reading as zero.
  - Loads, including immediate, register-to-register, indirect, high-page (`LDH`, `LD (C),A`), and `LD (a16),SP`.
  - 8-bit and 16-bit arithmetic and logic, including `DAA`, `CPL`, `SCF`, `CCF`, `ADD SP,r8`, and `LD HL,SP+r8`.
  - Accumulator rotates (`RLCA`, `RRCA`, `RLA`, `RRA`).
  - Stack operations (`PUSH`, `POP`).
  - Control flow: `JR`, `JP`, `CALL`, `RET`, `RETI`, `RST`, and their conditional forms.
  - Interrupt master enable (`IME`) with `DI`, `EI` (including the one-instruction delay), and `RETI`.
  - All CB-prefixed instructions: rotates, shifts, `SWAP`, `BIT`, `RES`, `SET`.

### Stubbed or not yet implemented

- `HALT` is a no-op and `STOP` only consumes its padding byte. Real behavior depends on interrupts and timing.
- `IME` is tracked but nothing checks it yet, because interrupts are not implemented.
- No cycle counting, so `Step()` does not report how long an instruction takes.
- The CPU currently starts at `PC = 0xC000` so unit tests can load programs into work RAM. Real boot state (`PC = 0x0100`, `SP = 0xFFFE`, etc.) is still to come.

## Project Structure

```
GameboyEmulator/          Emulator source
  Cartridge.cs            ROM loading and header parsing
  CPU.cs                  Registers, flags, and instruction execution
  Memory.cs               64 KB memory
  MemoryBus.cs            Address routing between cartridge and memory
  Program.cs              Console entry point
GameboyEmulator.Tests/    xUnit tests
  CPUTests.cs             Instruction-level CPU tests
```

## Building and Running

Requires the .NET SDK (the projects target `net10.0`).

```bash
# Build
dotnet build

# Run (currently executes a small built-in test program against the given ROM)
dotnet run --project GameboyEmulator -- path/to/rom.gb

# Run the tests
dotnet test
```

## Testing

Tests use **xUnit**. Each CPU test builds a small program, loads it into work RAM at `0xC000`, steps the CPU, and asserts on registers, flags, memory, and the program counter. Theory tests cover whole opcode families (for example the register-to-register loads).

## Roadmap

1. Fill any test gaps in the newer opcodes (jumps, calls, returns, SP arithmetic, `EI`/`DI`).
2. Real boot state: `PC = 0x0100`, `SP = 0xFFFE`, and the post-boot register values.
3. Serial output at `0xFF01`/`0xFF02` so test ROMs can print results.
4. Validate the CPU with Blargg's `cpu_instrs` test ROMs, using [Gameboy Doctor](https://github.com/robert/gameboy-doctor) logs to find the first diverging instruction.
5. Cycle counting, then timers and interrupts (`IE`, `IF`, `IME`), and a real `HALT`.
6. PPU and display.
7. Joypad input.
8. Memory bank controllers (MBC1 first) for larger ROMs.
9. Audio.
