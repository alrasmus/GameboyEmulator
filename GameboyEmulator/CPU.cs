using System;

namespace GameboyEmulator;

public class CPU
{
    private readonly MemoryBus _bus;
    public ushort PC { get; private set; } // Program Counter
    public bool IME {get; private set; } // Interrupt Master Enable
    private int _imeDelay; // Delay for enabling IME after EI instruction
    public byte A { get; private set; } // Accumulator register
    
    // 8-bit registers B, C, D, E, H, L
    public byte B { get; private set; }
    public byte C { get; private set; }
    public byte D { get; private set; }
    public byte E { get; private set; }
    public byte H { get; private set; }
    public byte L { get; private set; }
    public ushort SP { get; private set; } // Stack pointer

    // Flag register, individual flags are stored as bools, Flag register is an expression-bodied property that combines the flags into a single byte
    public bool z { get; private set; } // zero flag
    public bool n { get; private set; } // subtract flag
    public bool h { get; private set; } // half-carry flag
    public bool c { get; private set; } // carry flag

    public byte F
    {
        get => (byte)((z ? 0x80 : 0) | (n ? 0x40 : 0) | (h ? 0x20 : 0) | (c ? 0x10 : 0));
        private set
        {
            z = (value & 0x80) != 0;
            n = (value & 0x40) != 0;
            h = (value & 0x20) != 0;
            c = (value & 0x10) != 0;
        }
    }

    // 16-bit register pairs
    public ushort BC
    {
        get => (ushort)((B << 8) | C);
        private set
        {
            B = (byte)(value >> 8);
            C = (byte)(value & 0xFF);
        }
    }
    public ushort DE
    {
        get => (ushort)((D << 8) | E);
        private set
        {
            D = (byte)(value >> 8);
            E = (byte)(value & 0xFF);
        }
    }
    public ushort HL 
    {
        get => (ushort)((H << 8) | L);
        private set
        {
            H = (byte)(value >> 8);
            L = (byte)(value & 0xFF);
        }
    }
    public ushort AF
    {
        get => (ushort)((A << 8) | F);
        private set { A = (byte)(value >> 8); F = (byte)value; }
    }
    private void InitializeBootState(ushort startAddress)
    {
        // Initialize CPU registers to the state after the boot ROM has run
        PC = startAddress; // Program Counter starts at the specified address after boot
        SP = 0xFFFE; // Stack Pointer starts at 0xFFFE after boot
        A = 0x01;    // Accumulator starts at 0x01 after boot
        F = 0xB0;    // Flag register starts at 0xB0 after boot (Z=1, N=1, H=1, C=0)
        B = 0x00;    // B register starts at 0x00 after boot
        C = 0x13;    // C register starts at 0x13 after boot
        D = 0x00;    // D register starts at 0x00 after boot
        E = 0xD8;    // E register starts at 0xD8 after boot
        H = 0x01;    // H register starts at 0x01 after boot
        L = 0x4D;    // L register starts at 0x4D after boot
    }

    public CPU(MemoryBus bus, ushort startAddress = 0x0100, bool useBootState = true)
    {
        _bus = bus;
        if (useBootState)
        {
            InitializeBootState(startAddress);
        }
        else
        {
            PC = startAddress;
        }
    }
    public byte FetchByte()
    {
        // Fetches next byte from memory at current PC and increments PC
        byte value = _bus.ReadByte(PC);
        PC++;
        return value;
    }
    public ushort FetchWord()
    {
        // Fetches next two bytes from memory at current PC, combines them into a 16-bit word, and increments PC by 2
        byte low = _bus.ReadByte(PC);
        PC++;
        byte high = _bus.ReadByte(PC);
        PC++;
        return (ushort)((high << 8) | low);
    }
    private void ADD(byte value) // helper method for ADD opcodes
    {
        int result = A + value;

        z = (byte)result == 0;
        n = false;
        h = ((A & 0x0F) + (value & 0x0F)) > 0x0F;
        c = result > 0xFF;

        A = (byte)result;
        return;
    }
    private void ADC(byte value) // helper method for ADC opcodes
    {
        byte carry = (byte)(c ? 1 : 0);
        int result = A + value + carry;

        z = (byte)result == 0;
        n = false;
        h = ((A & 0x0F) + (value & 0x0F) + carry) > 0x0F;
        c = result > 0xFF;
        
        A = (byte)result;
        return;
    }
    private void SUB(byte value) // helper method for SUB opcodes
    {
        int result = A - value;

        z = (byte)result == 0;
        n = true;
        h = (A & 0x0F) < (value & 0x0F);
        c = A < value;

        A = (byte)result;
        return;
    }
    private void SBC(byte value) // helper method for SBC opcodes
    {
        byte carry = (byte)(c ? 1 : 0);
        int result = A - value - carry;

        z = (byte)result == 0;
        n = true;
        h = (A & 0x0F) < ((value & 0x0F) + carry);
        c = A < (value + carry);

        A = (byte)result;
        return;
    }
    private void AND(byte value) // helper method for AND opcodes
    {
        int result = A & value;

        z = (byte)result == 0;
        n = false;
        h = true;
        c = false;

        A = (byte)result;
        return;
    }
    private void XOR(byte value) // helper method for XOR opcodes
    {
        int result = A ^ value;

        z = (byte)result == 0;
        n = false;
        h = false;
        c = false;

        A = (byte)result;
        return;
    }
    private void OR(byte value) // helper method for OR opcodes
    {
        int result = A | value;

        z = (byte)result == 0;
        n = false;
        h = false;
        c = false;

        A = (byte)result;
        return;
    }
    private void CP(byte value) // helper method for CP (compare) opcodes
    {
        int result = A - value;

        z = (byte)result == 0;
        n = true;
        h = (A & 0x0F) < (value & 0x0F);
        c = A < value;

        return;
    }
    private byte INC(byte value) // helper method for INC opcodes
    {
        byte result = (byte)(value + 1);

        z = result == 0;
        n = false;
        h = (value & 0x0F) == 0x0F;

        return result;
    }
    private byte DEC(byte value) // helper method for DEC opcodes
    {
        byte result = (byte)(value - 1);

        z = result == 0;
        n = true;
        h = (value & 0x0F) == 0x00;

        return result;
    }
    private void ADDHL(ushort value) // helper method for ADD HL, rr opcodes
    {
        int result = HL + value;

        n = false;
        h = ((HL & 0x0FFF) + (value & 0x0FFF)) > 0x0FFF; // half carry occurs if the lower 12 bits overflow
        c = result > 0xFFFF;

        HL = (ushort)result;
        return;
    }
    private void DAA() // helper method for DAA opcode
    {
        int correction = 0;

        if(!n) // after an addition
        {
            if(h || (A & 0x0F) > 0x09)
            {
                correction |= 0x06;
            }
            if(c || A > 0x99)
            {
                correction |= 0x60;
                c = true;
            }
        }
        else // after a subtraction
        {
            if(h)
            {
                correction |= 0x06;
            }
            if(c)
            {
                correction |= 0x60;
            }
        }

        A = (byte)(n ? A - correction: A + correction);
        z = A ==0;
        h = false;
        return;
    }
    private void RLCA() // helper method for RLCA opcode
    {
        c = (A & 0x80) != 0; // set carry flag if bit 7 is set
        A = (byte)((A << 1) | (c ? 1 : 0)); // rotate left
        z = false;
        n = false;
        h = false;
    }
    private void RRCA() // helper method for RRCA opcode
    {
        c = (A & 0x01) != 0; // set carry flag if bit 1 is set
        A = (byte)((A >> 1) | (c ? 0x80 : 0)); // rotate right
        z = false;
        n = false;
        h = false;
    }
    private void RLA() // helper method for RLA opcode
    {
        bool oldCarry = c;
        c = (A & 0x80) != 0; // set carry flag
        A = (byte)((A << 1) | (oldCarry ? 1 : 0)); // rotate left through carry
        z = false;
        n = false;
        h = false;
    }
    private void RRA() // helper method for RRA opcode
    {
        bool oldCarry = c;
        c = (A & 0x01) != 0; // set carry flag
        A = (byte)((A >> 1) | (oldCarry ? 0x80 : 0)); // rotate right through carry
        z = false;
        n = false;
        h = false;
    }
    private ushort POP() // helper method for POP opcodes
    {
        byte low = _bus.ReadByte(SP);
        SP++;
        byte high = _bus.ReadByte(SP);
        SP++;

        return (ushort)((high << 8) | low);
    }
    private void PUSH(ushort value) // helper method for PUSH opcodes
    {
        SP--;
        _bus.WriteByte(SP, (byte)(value >> 8)); // write high byte
        SP--;
        _bus.WriteByte(SP, (byte)(value & 0xFF)); // write low byte
    }
    private void Loada16SP() // helper method for LD (a16), SP opcode
    {
        ushort address = FetchWord();
        _bus.WriteByte(address, (byte)(SP & 0xFF)); // write low byte
        _bus.WriteByte((ushort)(address + 1), (byte)(SP >> 8)); // write high byte
    } 
    private bool Condition(int conditionCode) // helper method to evaluate condition codes for conditional jumps and calls
    {
        return conditionCode switch
        {
            0 => !z, // NZ
            1 => z,  // Z
            2 => !c, // NC
            3 => c,  // C
            _ => throw new ArgumentException($"Invalid condition code: {conditionCode}")
        };
    }
    private void JumpRelativeConditional(int conditionCode) // helper method for JR cc, s8 opcodes
    {
        sbyte offset = (sbyte)FetchByte();
        if (Condition(conditionCode))
        {
            PC = (ushort)(PC + offset);
        }
    }
    private void JumpAbsoluteConditional(int conditionCode) // helper method for JP cc, a16 opcodes
    {
        ushort address = FetchWord();
        if (Condition(conditionCode))
        {
            PC = address;
        }
    }
    private void CALL(int conditionCode) // helper method for CALL cc, a16 opcodes
    {
        ushort address = FetchWord();
        if (conditionCode == 4 || Condition(conditionCode))
        {
            PUSH(PC);
            PC = address;
        }
    }
    private void RET(int conditionCode) // helper method for RET opcodes
    {
        if (conditionCode == 4 || conditionCode == 5 || Condition(conditionCode))
        {
            PC = POP();
        }
        if (conditionCode == 5)
        {
            IME = true;
        }
    }
    private ushort ADDSP(sbyte offset) // helper method for ADD SP, s8 opcode
    {
        int result = SP + offset;

        z = false;
        n = false;
        h = ((SP & 0x0F) + (offset & 0x0F)) > 0x0F;
        c = ((SP & 0xFF) + (offset & 0xFF)) > 0xFF;

        return (ushort)result;
    }
    public void Step()
    {
        // Fetch next instruction byte and execute it
        byte instruction = FetchByte();

        // Switch statement to handle different instructions (aka opcodes)
        switch (instruction)
        {
            case 0x00: // NOP (No Operation)
                // do nothing
                break;
            case 0x01: // LD BC, d16
                C = FetchByte();
                B = FetchByte();
                break;
            case 0x02: // LD (BC), A
                _bus.WriteByte(BC, A);
                break;
            case 0x03: // INC BC
                BC++;
                break;
            case 0x04: // INC B
                B = INC(B);
                break;
            case 0x05: // DEC B
                B = DEC(B);
                break;
            case 0x06: // LD B, d8
                B = FetchByte();
                break;
            case 0x07: // RLCA (Rotate A left)
                RLCA();
                break;
            case 0x08: // LD (a16), SP
                Loada16SP();
                break;
            case 0x09: // ADD HL, BC
                ADDHL(BC);
                break;
            case 0x0A: // LD A, (BC)
                A = _bus.ReadByte(BC);
                break;
            case 0x0B: // DEC BC
                BC--;
                break;
            case 0x0C: // INC C
                C = INC(C);
                break;
            case 0x0D: // DEC C
                C = DEC(C);
                break;
            case 0x0E: // LD C, d8
                C = FetchByte();
                break;
            case 0x0F: // RRCA (Rotate A right)
                RRCA();
                break;
            case 0x10: // STOP
                FetchByte(); // Skip the next byte (0x00)
                break;
            case 0x11: // LD DE, d16
                E = FetchByte();
                D = FetchByte();
                break;
            case 0x12: // LD DE, A
                _bus.WriteByte(DE, A);
                break;
            case 0x13: // INC DE
                DE++;
                break;
            case 0x14: // INC D
                D = INC(D);
                break;
            case 0x15: // DEC D
                D = DEC(D);
                break;
            case 0x16: // LD D, d8
                D = FetchByte();
                break;
            case 0x17: // RLA (Rotate A left through carry)
                RLA();
                break;
            case 0x18: // JR s8
                PC = (ushort)((sbyte)FetchByte() + PC);
                break;
            case 0x19: // ADD HL, DE
                ADDHL(DE);
                break;
            case 0x1A: // LD A, (DE)
                A = _bus.ReadByte(DE);
                break;
            case 0x1B: // DEC DE
                DE--;
                break;
            case 0x1C: // INC E
                E = INC(E);
                break;
            case 0x1D: // DEC E
                E = DEC(E);
                break;
            case 0x1E: // LD E, d8
                E = FetchByte();
                break;
            case 0x1F: // RRA (Rotate A right through carry)
                RRA();
                break;
            case 0x20: // JR NZ, s8
                JumpRelativeConditional(0);
                break;
            case 0x21: // LD HL, d16
                L = FetchByte();
                H = FetchByte();
                break;
            case 0x22: // LD (HL+), A
                _bus.WriteByte(HL, A);
                HL++;
                break;
            case 0x23: // INC HL
                HL++;
                break;
            case 0x24: // INC H
                H = INC(H);
                break;
            case 0x25: // DEC H
                H = DEC(H);
                break;
            case 0x26: // LD H, d8
                H = FetchByte();
                break;
            case 0x27: // DAA (Decimal Adjust Accumulator)
                DAA();
                break;
            case 0x28: // JR Z, s8
                JumpRelativeConditional(1);
                break;
            case 0x29: // ADD HL, HL
                ADDHL(HL);
                break;
            case 0x2A: // LD A, (HL+)
                A = _bus.ReadByte(HL);
                HL++;
                break;
            case 0x2B: // DEC HL
                HL--;
                break;
            case 0x2C: // INC L
                L = INC(L);
                break;
            case 0x2D: // DEC L
                L = DEC(L);
                break;
            case 0x2E: // LD L, d8
                L = FetchByte();
                break;
            case 0x2F: // CPL (Complement A)
                A = (byte)~A;
                n = true;
                h = true;
                break;
            case 0x30: // JR NC, s8
                JumpRelativeConditional(2);
                break;
            case 0x31: // LD SP, d16
                SP = (ushort)(FetchByte() | (FetchByte() << 8));
                break;
            case 0x32: // LD (HL-), A
                _bus.WriteByte(HL, A);
                HL--;
                break;
            case 0x33: // INC SP
                SP++;
                break;
            case 0x34: // INC (HL)
                _bus.WriteByte(HL, INC(_bus.ReadByte(HL)));
                break;
            case 0x35: // DEC (HL)
                _bus.WriteByte(HL, DEC(_bus.ReadByte(HL)));
                break;
            case 0x36: // LD (HL), d8
                _bus.WriteByte(HL, FetchByte());
                break;
            case 0x37: // SCF (Set Carry Flag)
                c = true;
                n = false;
                h = false;
                break;
            case 0x38: // JR C, s8
                JumpRelativeConditional(3);
                break;
            case 0x39: // ADD HL, SP
                ADDHL(SP);
                break;
            case 0x3A: // LD A, (HL-)
                A = _bus.ReadByte(HL);
                HL--;
                break;
            case 0x3B: // DEC SP
                SP--;
                break;
            case 0x3C: // INC A
                A = INC(A);
                break;
            case 0x3D: // DEC A
                A = DEC(A);
                break;
            case 0x3E: // LD A, d8 
                A = FetchByte();
                break;
            case 0x3F: // CCF (Complement Carry Flag)
                c = !c;
                n = false;
                h = false;
                break;
            case 0x40: // LD B, B
                B = B;
                break;
            case 0x41: // LD B, C
                B = C;
                break;
            case 0x42: // LD B, D
                B = D;
                break;
            case 0x43: // LD B, E
                B = E;
                break;
            case 0x44: // LD B, H
                B = H;
                break;
            case 0x45: // LD B, L
                B = L;
                break;
            case 0x46: // LD B, (HL)
                B = _bus.ReadByte(HL);
                break;
            case 0x47: // LD B, A
                B = A;
                break;
            case 0x48: // LD C, B
                C = B;
                break;
            case 0x49: // LD C, C
                C = C;
                break;
            case 0x4A: // LD C, D
                C = D;
                break;
            case 0x4B: // LD C, E
                C = E;
                break;
            case 0x4C: // LD C, H
                C = H;
                break;
            case 0x4D: // LD C, L
                C = L;
                break;
            case 0x4E: // LD C, (HL)
                C = _bus.ReadByte(HL);
                break;
            case 0x4F: // LD C, A
                C = A;
                break;
            case 0x50: // LD D, B
                D = B;
                break;
            case 0x51: // LD D, C
                D = C;
                break;
            case 0x52: // LD D, D
                D = D;
                break;
            case 0x53: // LD D, E
                D = E;
                break;
            case 0x54: // LD D, H
                D = H;
                break;
            case 0x55: // LD D, L
                D = L;
                break;
            case 0x56: // LD D, (HL)
                D = _bus.ReadByte(HL);
                break;
            case 0x57: // LD D, A
                D = A;
                break;
            case 0x58: // LD E, B
                E = B;
                break;
            case 0x59: // LD E, C
                E = C;
                break;
            case 0x5A: // LD E, D
                E = D;
                break;
            case 0x5B: // LD E, E
                E = E;
                break;
            case 0x5C: // LD E, H
                E = H;
                break;
            case 0x5D: // LD E, L
                E = L;
                break;
            case 0x5E: // LD E, (HL)
                E = _bus.ReadByte(HL);
                break;
            case 0x5F: // LD E, A
                E = A;
                break;
            case 0x60: // LD H, B
                H = B;
                break;
            case 0x61: // LD H, C
                H = C;
                break;
            case 0x62: // LD H, D
                H = D;
                break;
            case 0x63: // LD H, E
                H = E;
                break;
            case 0x64: // LD H, H
                H = H;
                break;
            case 0x65: // LD H, L
                H = L;
                break;
            case 0x66: // LD H, (HL)
                H = _bus.ReadByte(HL);
                break;
            case 0x67: // LD H, A
                H = A;
                break;
            case 0x68: // LD L, B
                L = B;
                break;
            case 0x69: // LD L, C
                L = C;
                break;
            case 0x6A: // LD L, D
                L = D;
                break;
            case 0x6B: // LD L, E
                L = E;
                break;
            case 0x6C: // LD L, H
                L = H;
                break;
            case 0x6D: // LD L, L
                L = L;
                break;
            case 0x6E: // LD L, (HL)
                L = _bus.ReadByte(HL);
                break;
            case 0x6F: // LD L, A
                L = A;
                break;
            case 0x70: // LD (HL), B
                _bus.WriteByte(HL, B);
                break;
            case 0x71: // LD (HL), C
                _bus.WriteByte(HL, C);
                break;
            case 0x72: // LD (HL), D
                _bus.WriteByte(HL, D);
                break;
            case 0x73: // LD (HL), E
                _bus.WriteByte(HL, E);
                break;
            case 0x74: // LD (HL), H
                _bus.WriteByte(HL, H);
                break;
            case 0x75: // LD (HL), L
                _bus.WriteByte(HL, L);
                break;
            case 0x76: // HALT
                // Stub for now, will implement later
                break;
            case 0x77: // LD (HL), A
                _bus.WriteByte(HL, A);
                break;
            case 0x78: // LD A, B
                A = B;
                break;
            case 0x79: // LD A, C
                A = C;
                break;
            case 0x7A: // LD A, D
                A = D;
                break;
            case 0x7B: // LD A, E
                A = E;
                break;
            case 0x7C: // LD A, H
                A = H;
                break;
            case 0x7D: // LD A, L
                A = L;
                break;
            case 0x7E: // LD A, (HL)
                A = _bus.ReadByte(HL);
                break;
            case 0x7F: // LD A, A
                A = A;
                break;
            case 0x80: // ADD A, B
                ADD(B);
                break;
            case 0x81: // ADD A, C
                ADD(C);
                break;
            case 0x82: // ADD A, D
                ADD(D);
                break;
            case 0x83: // ADD A, E
                ADD(E);
                break;
            case 0x84: // ADD A, H
                ADD(H);
                break;
            case 0x85: // ADD A, L
                ADD(L);
                break;
            case 0x86: // ADD A, (HL)
                ADD(_bus.ReadByte(HL));
                break;
            case 0x87: // ADD A, A
                ADD(A);
                break;
            case 0x88: // ADC A, B
                ADC(B);
                break;
            case 0x89: // ADC A, C
                ADC(C);
                break;
            case 0x8A: // ADC A, D
                ADC(D);
                break;
            case 0x8B: // ADC A, E
                ADC(E);
                break;
            case 0x8C: // ADC A, H
                ADC(H);
                break;
            case 0x8D: // ADC A, L
                ADC(L);
                break;
            case 0x8E: // ADC A, (HL)
                ADC(_bus.ReadByte(HL));
                break;
            case 0x8F: // ADC A, A
                ADC(A);
                break;
            case 0x90: // SUB B
                SUB(B);
                break;
            case 0x91: // SUB C
                SUB(C);
                break;
            case 0x92: // SUB D
                SUB(D);
                break;
            case 0x93: // SUB E
                SUB(E);
                break;
            case 0x94: // SUB H
                SUB(H);
                break;
            case 0x95: // SUB L
                SUB(L);
                break;
            case 0x96: // SUB HL
                SUB(_bus.ReadByte(HL));
                break;
            case 0x97: // SUB A
                SUB(A);
                break;
            case 0x98: // SBC A, B
                SBC(B);
                break;
            case 0x99: // SBC A, C
                SBC(C);
                break;
            case 0x9A: // SBC A, D
                SBC(D);
                break;
            case 0x9B: // SBC A, E
                SBC(E);
                break;
            case 0x9C: // SBC A, H
                SBC(H);
                break;
            case 0x9D: // SBC A, L
                SBC(L);
                break;
            case 0x9E: // SBC A, (HL)
                SBC(_bus.ReadByte(HL));
                break;
            case 0x9F: // SBC A, A
                SBC(A);
                break;
            case 0xA0: // AND B
                AND(B);
                break;
            case 0xA1: // AND C
                AND(C);
                break;
            case 0xA2: // AND D
                AND(D);
                break;
            case 0xA3: // AND E
                AND(E);
                break;
            case 0xA4: // AND H
                AND(H);
                break;
            case 0xA5: // AND L
                AND(L);
                break;
            case 0xA6: // AND (HL)
                AND(_bus.ReadByte(HL));
                break;
            case 0xA7: // AND A
                AND(A);
                break;
            case 0xA8: // XOR B
                XOR(B);
                break;
            case 0xA9: // XOR C
                XOR(C);
                break;
            case 0xAA: // XOR D
                XOR(D);
                break;
            case 0xAB: // XOR E
                XOR(E);
                break;
            case 0xAC: // XOR H
                XOR(H);
                break;
            case 0xAD: // XOR L
                XOR(L);
                break;
            case 0xAE: // XOR (HL)
                XOR(_bus.ReadByte(HL));
                break;
            case 0xAF: // XOR A
                XOR(A);
                break;
            case 0xB0: // OR B
                OR(B);
                break;
            case 0xB1: // OR C
                OR(C);
                break;
            case 0xB2: // OR D
                OR(D);
                break;
            case 0xB3: // OR E
                OR(E);
                break;
            case 0xB4: // OR H
                OR(H);
                break;
            case 0xB5: // OR L
                OR(L);
                break;
            case 0xB6: // OR (HL)
                OR(_bus.ReadByte(HL));
                break;
            case 0xB7: // OR A
                OR(A);
                break;
            case 0xB8: // CP B
                CP(B);
                break;
            case 0xB9: // CP C
                CP(C);
                break;
            case 0xBA: // CP D
                CP(D);
                break;
            case 0xBB: // CP E
                CP(E);
                break;
            case 0xBC: // CP H
                CP(H);
                break;
            case 0xBD: // CP L
                CP(L);
                break;
            case 0xBE: // CP (HL)
                CP(_bus.ReadByte(HL));
                break;
            case 0xBF: // CP A
                CP(A);
                break;
            case 0xC0: // RET NZ
                RET(0);
                break;
            case 0xC1: // POP BC
                BC = POP();
                break;
            case 0xC2: // JP NZ, a16
                JumpAbsoluteConditional(0);
                break;
            case 0xC3: // JP a16
                PC = FetchWord();
                break;
            case 0xC4: // CALL NZ, a16
                CALL(0);
                break;
            case 0xC5: // PUSH BC
                PUSH(BC);
                break;
            case 0xC6: // ADD A, d8
                ADD(FetchByte());
                break;
            case 0xC7: // RST 0
                PUSH(PC);
                PC = 0x00;
                break;
            case 0xC8: // RET Z
                RET(1);
                break;
            case 0xC9: // RET
                RET(4);
                break;
            case 0xCA: // JP Z, a16
                JumpAbsoluteConditional(1);
                break;
            case 0xCB: // Prefix for extended opcodes, redirects to CB-prefixed instruction handler
                ExecuteCB();
                break;
            case 0xCC: // CALL Z, a16
                CALL(1);
                break;
            case 0xCD: // CALL a16
                CALL(4);
                break;
            case 0xCE: // ADC A, d8
                ADC(FetchByte());
                break;
            case 0xCF: // RST 1
                PUSH(PC);
                PC = 0x08;
                break;
            case 0xD0: // RET NC
                RET(2);
                break;
            case 0xD1: // POP DE
                DE = POP();
                break;
            case 0xD2: // JP NC, a16
                JumpAbsoluteConditional(2);
                break;
            case 0xD4: // CALL NC, a16
                CALL(2);
                break;
            case 0xD5: // PUSH DE
                PUSH(DE);
                break;
            case 0xD6: // SUB d8
                SUB(FetchByte());
                break;
            case 0xD7: // RST 2
                PUSH(PC);
                PC = 0x10;
                break;
            case 0xD8: // RET C
                RET(3);
                break;
            case 0xD9: // RETI
                RET(5);
                break;
            case 0xDA: // JP C, a16
                JumpAbsoluteConditional(3);
                break;
            case 0xDC: // CALL C, a16
                CALL(3);
                break;
            case 0xDE: // SBC d8
                SBC(FetchByte());
                break;
            case 0xDF: // RST 3
                PUSH(PC);
                PC = 0x18;
                break;
            case 0xE0: // LDH (a8), A
                _bus.WriteByte((ushort)(0xFF00 + FetchByte()), A);
                break;
            case 0xE1: // POP HL
                HL = POP();
                break;
            case 0xE2: // LD (C), A
                _bus.WriteByte((ushort)(0xFF00 + C), A);
                break;
            case 0xE5: // PUSH HL
                PUSH(HL);
                break;
            case 0xE6: // AND d8
                AND(FetchByte());
                break;
            case 0xE7: // RST 4
                PUSH(PC);
                PC = 0x20;
                break;
            case 0xE8: // ADD SP, s8
                SP = ADDSP((sbyte)FetchByte());
                break;
            case 0xE9: // JP HL
                PC = HL;
                break;
            case 0xEA: // LD (a16), A
                _bus.WriteByte(FetchWord(), A);
                break;
            case 0xEE: // XOR d8
                XOR(FetchByte());
                break;
            case 0xEF: // RST 5
                PUSH(PC);
                PC = 0x28;
                break;
            case 0xF0: // LDH A, (a8)
                A = _bus.ReadByte((ushort)(0xFF00 + FetchByte()));
                break;
            case 0xF1: // POP AF
                AF = POP();
                break;
            case 0xF2: // LD A, (C)
                A = _bus.ReadByte((ushort)(0xFF00 + C));
                break;
            case 0xF3: // DI (Disable Interrupts)
                IME = false;
                _imeDelay = 0; // Clear any pending IME delay
                break;
            case 0xF5: // PUSH AF
                PUSH(AF);
                break;
            case 0xF6: // OR d8
                OR(FetchByte());
                break;
            case 0xF7: // RST 6
                PUSH(PC);
                PC = 0x30;
                break;
            case 0xF8: // LD HL, SP+r8
                HL = ADDSP((sbyte)FetchByte());
                break;
            case 0xF9: // LD SP, HL
                SP = HL;
                break;
            case 0xFA: // LD A, (a16)
                A = _bus.ReadByte(FetchWord());
                break;
            case 0xFB: // EI (Enable Interrupts)
                _imeDelay = 1; // Set IME delay to enable interrupts after the next instruction
                break;
            case 0xFE: // CP d8
                CP(FetchByte());
                break;
            case 0xFF: // RST 7
                PUSH(PC);
                PC = 0x38;
                break;
            default:
                throw new NotImplementedException($"Opcode 0x{instruction:X2} not implemented.");
        }
        if (_imeDelay > 0)
        {
            _imeDelay--;
            if (_imeDelay == 0)
            {
                IME = true; // Enable interrupts after the delay
            }
        }
    }
    private byte RLC(byte value) // Rotate left circular through carry for CB-prefixed instructions
    {
        int result = (value << 1) | (value >> 7); // Rotate left
        c = (value & 0x80) != 0; // Set carry flag if bit 7 was set
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte RRC(byte value) // Rotate right circular through carry for CB-prefixed instructions
    {
        int result = (value >> 1) | (value << 7); // Rotate right
        c = (value & 0x01) != 0; // Set carry flag if bit 0 was set
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte RL(byte value) // Rotate left through carry for CB-prefixed instructions
    {
        bool oldCarry = c;
        c = (value & 0x80) != 0; // Set carry flag if bit 7 was set
        int result = (value << 1) | (oldCarry ? 1 : 0); // Rotate left through carry
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte RR(byte value) // Rotate right through carry for CB-prefixed instructions
    {
        bool oldCarry = c;
        c = (value & 0x01) != 0; // Set carry flag if bit 0 was set
        int result = (value >> 1) | (oldCarry ? 0x80 : 0); // Rotate right through carry
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte SLA(byte value) // Shift left arithmetic for CB-prefixed instructions
    {
        c = (value & 0x80) != 0; // Set carry flag if bit 7 was set
        int result = value << 1; // Shift left
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte SRA(byte value) // Shift right arithmetic for CB-prefixed instructions
    {
        c = (value & 0x01) != 0; // Set carry flag if bit 0 was set
        int result = (value >> 1) | (value & 0x80); // Shift right, preserving bit 7
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private byte SWAP(byte value) // swap upper and lower nibbles for CB-prefixed instructions
    {
        int result = ((value & 0x0F) << 4) | ((value & 0xF0) >> 4); // swap nibbles
        z = (byte)result == 0;
        n = false;
        h = false;
        c = false;

        return (byte)result;
    }
    private byte SRL(byte value) // Shift right logical for CB-prefixed instructions
    {
        c = (value & 0x01) != 0; // Set carry flag if bit 0 was set
        int result = value >> 1; // Shift right
        z = (byte)result == 0;
        n = false;
        h = false;

        return (byte)result;
    }
    private void BIT(byte value, int bit) // Test bit for CB-prefixed instruction
    {
        z = ((value >> bit) & 0x01) == 0; // Set zero flag if the tested bit is 0
        n = false;
        h = true;
    }
    private byte RES(byte value, int bit) // Reset bit for CB-prefixed instruction
    {
        return (byte)(value & ~(1 << bit)); // Reset the specified bit to 0
    }
    private byte SET(byte value, int bit) // Set bit for CB-prefixed instruction
    {
        return (byte)(value | (1 << bit)); // Set the specified bit to 1
    }
    private void ExecuteCB() // CB-prefixed instruction handler
    {
        // Fetch next instruction byte after 0xCB prefix
        byte instruction = FetchByte();

        // Switch statement for handling CB-prefixed opcodes
        switch (instruction)
        {
            case 0x00: // RLC B
                B = RLC(B);
                break;
            case 0x01: // RLC C
                C = RLC(C);
                break;
            case 0x02: // RLC D
                D = RLC(D);
                break;
            case 0x03: // RLC E
                E = RLC(E);
                break;
            case 0x04: // RLC H
                H = RLC(H);
                break;
            case 0x05: // RLC L
                L = RLC(L);
                break;
            case 0x06: // RLC (HL)
                _bus.WriteByte(HL, RLC(_bus.ReadByte(HL)));
                break;
            case 0x07: // RLC A
                A = RLC(A);
                break;
            case 0x08: // RRC B
                B = RRC(B);
                break;
            case 0x09: // RRC C
                C = RRC(C);
                break;
            case 0x0A: // RRC D
                D = RRC(D);
                break;
            case 0x0B: // RRC E
                E = RRC(E);
                break;
            case 0x0C: // RRC H
                H = RRC(H);
                break;
            case 0x0D: // RRC L
                L = RRC(L);
                break;
            case 0x0E: // RRC (HL)
                _bus.WriteByte(HL, RRC(_bus.ReadByte(HL)));
                break;
            case 0x0F: // RRC A
                A = RRC(A);
                break;
            case 0x10: // RL B
                B = RL(B);
                break;
            case 0x11: // RL C
                C = RL(C);
                break;
            case 0x12: // RL D
                D = RL(D);
                break;
            case 0x13: // RL E
                E = RL(E);
                break;
            case 0x14: // RL H
                H = RL(H);
                break;
            case 0x15: // RL L
                L = RL(L);
                break;
            case 0x16: // RL (HL)
                _bus.WriteByte(HL, RL(_bus.ReadByte(HL)));
                break;
            case 0x17: // RL A
                A = RL(A);
                break;
            case 0x18: // RR B
                B = RR(B);
                break;
            case 0x19: // RR C
                C = RR(C);
                break;
            case 0x1A: // RR D
                D = RR(D);
                break;
            case 0x1B: // RR E
                E = RR(E);
                break;
            case 0x1C: // RR H
                H = RR(H);
                break;
            case 0x1D: // RR L
                L = RR(L);
                break;
            case 0x1E: // RR (HL)
                _bus.WriteByte(HL, RR(_bus.ReadByte(HL)));
                break;
            case 0x1F: // RR A
                A = RR(A);
                break;
            case 0x20: // SLA B
                B = SLA(B);
                break;
            case 0x21: // SLA C
                C = SLA(C);
                break;
            case 0x22: // SLA D
                D = SLA(D);
                break;
            case 0x23: // SLA E
                E = SLA(E);
                break;
            case 0x24: // SLA H
                H = SLA(H);
                break;
            case 0x25: // SLA L
                L = SLA(L);
                break;
            case 0x26: // SLA (HL)
                _bus.WriteByte(HL, SLA(_bus.ReadByte(HL)));
                break;
            case 0x27: // SLA A
                A = SLA(A);
                break;
            case 0x28: // SRA B
                B = SRA(B);
                break;
            case 0x29: // SRA C
                C = SRA(C);
                break;
            case 0x2A: // SRA D
                D = SRA(D);
                break;
            case 0x2B: // SRA E
                E = SRA(E);
                break;
            case 0x2C: // SRA H
                H = SRA(H);
                break;
            case 0x2D: // SRA L
                L = SRA(L);
                break;
            case 0x2E: // SRA (HL)
                _bus.WriteByte(HL, SRA(_bus.ReadByte(HL)));
                break;
            case 0x2F: // SRA A
                A = SRA(A);
                break;
            case 0x30: // SWAP B
                B = SWAP(B);
                break;
            case 0x31: // SWAP C
                C = SWAP(C);
                break;
            case 0x32: // SWAP D
                D = SWAP(D);
                break;
            case 0x33: // SWAP E
                E = SWAP(E);
                break;
            case 0x34: // SWAP H
                H = SWAP(H);
                break;
            case 0x35: // SWAP L
                L = SWAP(L);
                break;
            case 0x36: // SWAP (HL)
                _bus.WriteByte(HL, SWAP(_bus.ReadByte(HL)));
                break;
            case 0x37: // SWAP A
                A = SWAP(A);
                break;
            case 0x38: // SRL B
                B = SRL(B);
                break;
            case 0x39: // SRL C
                C = SRL(C);
                break;
            case 0x3A: // SRL D
                D = SRL(D);
                break;
            case 0x3B: // SRL E
                E = SRL(E);
                break;
            case 0x3C: // SRL H
                H = SRL(H);
                break;
            case 0x3D: // SRL L
                L = SRL(L);
                break;
            case 0x3E: // SRL (HL)
                _bus.WriteByte(HL, SRL(_bus.ReadByte(HL)));
                break;
            case 0x3F: // SRL A
                A = SRL(A);
                break;
            case 0x40: // BIT 0, B
                BIT(B, 0);
                break;
            case 0x41: // BIT 0, C
                BIT(C, 0);
                break;
            case 0x42: // BIT 0, D
                BIT(D, 0);
                break;
            case 0x43: // BIT 0, E
                BIT(E, 0);
                break;
            case 0x44: // BIT 0, H
                BIT(H, 0);
                break;
            case 0x45: // BIT 0, L
                BIT(L, 0);
                break;
            case 0x46: // BIT 0, (HL)
                BIT(_bus.ReadByte(HL), 0);
                break;
            case 0x47: // BIT 0, A
                BIT(A, 0);
                break;
            case 0x48: // BIT 1, B
                BIT(B, 1);
                break;
            case 0x49: // BIT 1, C
                BIT(C, 1);
                break;
            case 0x4A: // BIT 1, D
                BIT(D, 1);
                break;
            case 0x4B: // BIT 1, E
                BIT(E, 1);
                break;
            case 0x4C: // BIT 1, H
                BIT(H, 1);
                break;
            case 0x4D: // BIT 1, L
                BIT(L, 1);
                break;
            case 0x4E: // BIT 1, (HL)
                BIT(_bus.ReadByte(HL), 1);
                break;
            case 0x4F: // BIT 1, A
                BIT(A, 1);
                break;
            case 0x50: // BIT 2, B
                BIT(B, 2);
                break;
            case 0x51: // BIT 2, C
                BIT(C, 2);
                break;
            case 0x52: // BIT 2, D
                BIT(D, 2);
                break;
            case 0x53: // BIT 2, E
                BIT(E, 2);
                break;
            case 0x54: // BIT 2, H
                BIT(H, 2);
                break;
            case 0x55: // BIT 2, L
                BIT(L, 2);
                break;
            case 0x56: // BIT 2, (HL)
                BIT(_bus.ReadByte(HL), 2);
                break;
            case 0x57: // BIT 2, A
                BIT(A, 2);
                break;
            case 0x58: // BIT 3, B
                BIT(B, 3);
                break;
            case 0x59: // BIT 3, C
                BIT(C, 3);
                break;
            case 0x5A: // BIT 3, D
                BIT(D, 3);
                break;
            case 0x5B: // BIT 3, E
                BIT(E, 3);
                break;
            case 0x5C: // BIT 3, H
                BIT(H, 3);
                break;
            case 0x5D: // BIT 3, L
                BIT(L, 3);
                break;
            case 0x5E: // BIT 3, (HL)
                BIT(_bus.ReadByte(HL), 3);
                break;
            case 0x5F: // BIT 3, A
                BIT(A, 3);
                break;
            case 0x60: // BIT 4, B
                BIT(B, 4);
                break;
            case 0x61: // BIT 4, C
                BIT(C, 4);
                break;
            case 0x62: // BIT 4, D
                BIT(D, 4);
                break;
            case 0x63: // BIT 4, E
                BIT(E, 4);
                break;
            case 0x64: // BIT 4, H
                BIT(H, 4);
                break;
            case 0x65: // BIT 4, L
                BIT(L, 4);
                break;
            case 0x66: // BIT 4, (HL)
                BIT(_bus.ReadByte(HL), 4);
                break;
            case 0x67: // BIT 4, A
                BIT(A, 4);
                break;
            case 0x68: // BIT 5, B
                BIT(B, 5);
                break;
            case 0x69: // BIT 5, C
                BIT(C, 5);
                break;
            case 0x6A: // BIT 5, D
                BIT(D, 5);
                break;
            case 0x6B: // BIT 5, E
                BIT(E, 5);
                break;
            case 0x6C: // BIT 5, H
                BIT(H, 5);
                break;
            case 0x6D: // BIT 5, L
                BIT(L, 5);
                break;
            case 0x6E: // BIT 5, (HL)
                BIT(_bus.ReadByte(HL), 5);
                break;
            case 0x6F: // BIT 5, A
                BIT(A, 5);
                break;
            case 0x70: // BIT 6, B
                BIT(B, 6);
                break;
            case 0x71: // BIT 6, C
                BIT(C, 6);
                break;
            case 0x72: // BIT 6, D
                BIT(D, 6);
                break;
            case 0x73: // BIT 6, E
                BIT(E, 6);
                break;
            case 0x74: // BIT 6, H
                BIT(H, 6);
                break;
            case 0x75: // BIT 6, L
                BIT(L, 6);
                break;
            case 0x76: // BIT 6, (HL)
                BIT(_bus.ReadByte(HL), 6);
                break;
            case 0x77: // BIT 6, A
                BIT(A, 6);
                break;
            case 0x78: // BIT 7, B
                BIT(B, 7);
                break;
            case 0x79: // BIT 7, C
                BIT(C, 7);
                break;
            case 0x7A: // BIT 7, D
                BIT(D, 7);
                break;
            case 0x7B: // BIT 7, E
                BIT(E, 7);
                break;
            case 0x7C: // BIT 7, H
                BIT(H, 7);
                break;
            case 0x7D: // BIT 7, L
                BIT(L, 7);
                break;
            case 0x7E: // BIT 7, (HL)
                BIT(_bus.ReadByte(HL), 7);
                break;
            case 0x7F: // BIT 7, A
                BIT(A, 7);
                break;
            case 0x80: // RES 0, B
                B = RES(B, 0);
                break;
            case 0x81: // RES 0, C
                C = RES(C, 0);
                break;
            case 0x82: // RES 0, D
                D = RES(D, 0);
                break;
            case 0x83: // RES 0, E
                E = RES(E, 0);
                break;
            case 0x84: // RES 0, H
                H = RES(H, 0);
                break;
            case 0x85: // RES 0, L
                L = RES(L, 0);
                break;
            case 0x86: // RES 0, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 0));
                break;
            case 0x87: // RES 0, A
                A = RES(A, 0);
                break;
            case 0x88: // RES 1, B
                B = RES(B, 1);
                break;
            case 0x89: // RES 1, C
                C = RES(C, 1);
                break;
            case 0x8A: // RES 1, D
                D = RES(D, 1);
                break;
            case 0x8B: // RES 1, E
                E = RES(E, 1);
                break;
            case 0x8C: // RES 1, H
                H = RES(H, 1);
                break;
            case 0x8D: // RES 1, L
                L = RES(L, 1);
                break;
            case 0x8E: // RES 1, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 1));
                break;
            case 0x8F: // RES 1, A
                A = RES(A, 1);
                break;
            case 0x90: // RES 2, B
                B = RES(B, 2);
                break;
            case 0x91: // RES 2, C
                C = RES(C, 2);
                break;
            case 0x92: // RES 2, D
                D = RES(D, 2);
                break;
            case 0x93: // RES 2, E
                E = RES(E, 2);
                break;
            case 0x94: // RES 2, H
                H = RES(H, 2);
                break;
            case 0x95: // RES 2, L
                L = RES(L, 2);
                break;
            case 0x96: // RES 2, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 2));
                break;
            case 0x97: // RES 2, A
                A = RES(A, 2);
                break;
            case 0x98: // RES 3, B
                B = RES(B, 3);
                break;
            case 0x99: // RES 3, C
                C = RES(C, 3);
                break;
            case 0x9A: // RES 3, D
                D = RES(D, 3);
                break;
            case 0x9B: // RES 3, E
                E = RES(E, 3);
                break;
            case 0x9C: // RES 3, H
                H = RES(H, 3);
                break;
            case 0x9D: // RES 3, L
                L = RES(L, 3);
                break;
            case 0x9E: // RES 3, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 3));
                break;
            case 0x9F: // RES 3, A
                A = RES(A, 3);
                break;
            case 0xA0: // RES 4, B
                B = RES(B, 4);
                break;
            case 0xA1: // RES 4, C
                C = RES(C, 4);
                break;
            case 0xA2: // RES 4, D
                D = RES(D, 4);
                break;
            case 0xA3: // RES 4, E
                E = RES(E, 4);
                break;
            case 0xA4: // RES 4, H
                H = RES(H, 4);
                break;
            case 0xA5: // RES 4, L
                L = RES(L, 4);
                break;
            case 0xA6: // RES 4, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 4));
                break;
            case 0xA7: // RES 4, A
                A = RES(A, 4);
                break;
            case 0xA8: // RES 5, B
                B = RES(B, 5);
                break;
            case 0xA9: // RES 5, C
                C = RES(C, 5);
                break;
            case 0xAA: // RES 5, D
                D = RES(D, 5);
                break;
            case 0xAB: // RES 5, E
                E = RES(E, 5);
                break;
            case 0xAC: // RES 5, H
                H = RES(H, 5);
                break;
            case 0xAD: // RES 5, L
                L = RES(L, 5);
                break;
            case 0xAE: // RES 5, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 5));
                break;
            case 0xAF: // RES 5, A
                A = RES(A, 5);
                break;
            case 0xB0: // RES 6, B
                B = RES(B, 6);
                break;
            case 0xB1: // RES 6, C
                C = RES(C, 6);
                break;
            case 0xB2: // RES 6, D
                D = RES(D, 6);
                break;
            case 0xB3: // RES 6, E
                E = RES(E, 6);
                break;
            case 0xB4: // RES 6, H
                H = RES(H, 6);
                break;
            case 0xB5: // RES 6, L
                L = RES(L, 6);
                break;
            case 0xB6: // RES 6, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 6));
                break;
            case 0xB7: // RES 6, A
                A = RES(A, 6);
                break;
            case 0xB8: // RES 7, B
                B = RES(B, 7);
                break;
            case 0xB9: // RES 7, C
                C = RES(C, 7);
                break;
            case 0xBA: // RES 7, D
                D = RES(D, 7);
                break;
            case 0xBB: // RES 7, E
                E = RES(E, 7);
                break;
            case 0xBC: // RES 7, H
                H = RES(H, 7);
                break;
            case 0xBD: // RES 7, L
                L = RES(L, 7);
                break;
            case 0xBE: // RES 7, (HL)
                _bus.WriteByte(HL, RES(_bus.ReadByte(HL), 7));
                break;
            case 0xBF: // RES 7, A
                A = RES(A, 7);
                break;
            case 0xC0: // SET 0, B
                B = SET(B, 0);
                break;
            case 0xC1: // SET 0, C
                C = SET(C, 0);
                break;
            case 0xC2: // SET 0, D
                D = SET(D, 0);
                break;
            case 0xC3: // SET 0, E
                E = SET(E, 0);
                break;
            case 0xC4: // SET 0, H
                H = SET(H, 0);
                break;
            case 0xC5: // SET 0, L
                L = SET(L, 0);
                break;
            case 0xC6: // SET 0, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 0));
                break;
            case 0xC7: // SET 0, A
                A = SET(A, 0);
                break;
            case 0xC8: // SET 1, B
                B = SET(B, 1);
                break;
            case 0xC9: // SET 1, C
                C = SET(C, 1);
                break;
            case 0xCA: // SET 1, D
                D = SET(D, 1);
                break;
            case 0xCB: // SET 1, E
                E = SET(E, 1);
                break;
            case 0xCC: // SET 1, H
                H = SET(H, 1);
                break;
            case 0xCD: // SET 1, L
                L = SET(L, 1);
                break;
            case 0xCE: // SET 1, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 1));
                break;
            case 0xCF: // SET 1, A
                A = SET(A, 1);
                break;
            case 0xD0: // SET 2, B
                B = SET(B, 2);
                break;
            case 0xD1: // SET 2, C
                C = SET(C, 2);
                break;
            case 0xD2: // SET 2, D
                D = SET(D, 2);
                break;
            case 0xD3: // SET 2, E
                E = SET(E, 2);
                break;
            case 0xD4: // SET 2, H
                H = SET(H, 2);
                break;
            case 0xD5: // SET 2, L
                L = SET(L, 2);
                break;
            case 0xD6: // SET 2, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 2));
                break;
            case 0xD7: // SET 2, A
                A = SET(A, 2);
                break;
            case 0xD8: // SET 3, B
                B = SET(B, 3);
                break;
            case 0xD9: // SET 3, C
                C = SET(C, 3);
                break;
            case 0xDA: // SET 3, D
                D = SET(D, 3);
                break;
            case 0xDB: // SET 3, E
                E = SET(E, 3);
                break;
            case 0xDC: // SET 3, H
                H = SET(H, 3);
                break;
            case 0xDD: // SET 3, L
                L = SET(L, 3);
                break;
            case 0xDE: // SET 3, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 3));
                break;
            case 0xDF: // SET 3, A
                A = SET(A, 3);
                break;
            case 0xE0: // SET 4, B
                B = SET(B, 4);
                break;
            case 0xE1: // SET 4, C
                C = SET(C, 4);
                break;
            case 0xE2: // SET 4, D
                D = SET(D, 4);
                break;
            case 0xE3: // SET 4, E
                E = SET(E, 4);
                break;
            case 0xE4: // SET 4, H
                H = SET(H, 4);
                break;
            case 0xE5: // SET 4, L
                L = SET(L, 4);
                break;
            case 0xE6: // SET 4, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 4));
                break;
            case 0xE7: // SET 4, A
                A = SET(A, 4);
                break;
            case 0xE8: // SET 5, B
                B = SET(B, 5);
                break;
            case 0xE9: // SET 5, C
                C = SET(C, 5);
                break;
            case 0xEA: // SET 5, D
                D = SET(D, 5);
                break;
            case 0xEB: // SET 5, E
                E = SET(E, 5);
                break;
            case 0xEC: // SET 5, H
                H = SET(H, 5);
                break;
            case 0xED: // SET 5, L
                L = SET(L, 5);
                break;
            case 0xEE: // SET 5, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 5));
                break;
            case 0xEF: // SET 5, A
                A = SET(A, 5);
                break;
            case 0xF0: // SET 6, B
                B = SET(B, 6);
                break;
            case 0xF1: // SET 6, C
                C = SET(C, 6);
                break;
            case 0xF2: // SET 6, D
                D = SET(D, 6);
                break;
            case 0xF3: // SET 6, E
                E = SET(E, 6);
                break;
            case 0xF4: // SET 6, H
                H = SET(H, 6);
                break;
            case 0xF5: // SET 6, L
                L = SET(L, 6);
                break;
            case 0xF6: // SET 6, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 6));
                break;
            case 0xF7: // SET 6, A
                A = SET(A, 6);
                break;
            case 0xF8: // SET 7, B
                B = SET(B, 7);
                break;
            case 0xF9: // SET 7, C
                C = SET(C, 7);
                break;
            case 0xFA: // SET 7, D
                D = SET(D, 7);
                break;
            case 0xFB: // SET 7, E
                E = SET(E, 7);
                break;
            case 0xFC: // SET 7, H
                H = SET(H, 7);
                break;
            case 0xFD: // SET 7, L
                L = SET(L, 7);
                break;
            case 0xFE: // SET 7, (HL)
                _bus.WriteByte(HL, SET(_bus.ReadByte(HL), 7));
                break;
            case 0xFF: // SET 7, A
                A = SET(A, 7);
                break;
            default:
                throw new NotImplementedException($"Opcode 0xCB{instruction:X2} not implemented.");
        }
    }
}