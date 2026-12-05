using GameboyEmulator;

namespace GameboyEmulator.Tests;

public class CpuTests
{
    private static (CPU cpu, MemoryBus bus, Memory memory) CreateSystem(byte[] program)
    {
        var cartridge = new Cartridge(new byte[0x8000]); // Create a dummy cartridge with 32KB of empty ROM
        var memory = new Memory();

        // load test program into working memory at 0xC000
        for (int i = 0; i < program.Length; i++)
        {
            memory.WriteByte((ushort)(0xC000 + i), program[i]);
        }

        // create memory bus and CPU
        var bus = new MemoryBus(cartridge, memory);
        var cpu = new CPU(bus, 0xC000, false);

        return (cpu, bus, memory);
    }

    public static IEnumerable<object[]> RegisterLoadOpcodes()
    {
        for (int opcode = 0x40; opcode <= 0x7F; opcode++)
        {
            if (opcode != 0x76)
            {
                yield return new object[] { (byte)opcode };
            }
        }
    }

    [Theory]
    [MemberData(nameof(RegisterLoadOpcodes))]
    public void RegisterToRegisterLdTests(byte opcode)
    {
        var program = new byte[]
        {
            0x06, 0x22, // LD B, 0x22
            0x0E, 0x33, // LD C, 0x33
            0x16, 0x44, // LD D, 0x44
            0x1E, 0x55, // LD E, 0x55
            0x26, 0xC1, // LD H, 0xC1
            0x2E, 0x00, // LD L, 0x00
            0x3E, 0x11, // LD A, 0x11
            opcode      // Instruction being tested
        };

        var (cpu, bus, _) = CreateSystem(program);

        // Give address 0xC100 a known value.
        bus.WriteByte(0xC100, 0x66);

        // Execute the seven setup instructions.
        for (int i = 0; i < 7; i++)
        {
            cpu.Step();
        }

        // Decode the source and destination registers.
        int destination = (opcode >> 3) & 0x07;
        int source = opcode & 0x07;

        // Capture the source value before executing the instruction.
        byte expected = source switch
        {
            0 => cpu.B,
            1 => cpu.C,
            2 => cpu.D,
            3 => cpu.E,
            4 => cpu.H,
            5 => cpu.L,
            6 => bus.ReadByte(cpu.HL),
            7 => cpu.A,
            _ => throw new InvalidOperationException()
        };

        cpu.Step();

        // Verify that the destination received the source value.
        switch (destination)
        {
            case 0:
                Assert.Equal(expected, cpu.B);
                break;
            case 1:
                Assert.Equal(expected, cpu.C);
                break;
            case 2:
                Assert.Equal(expected, cpu.D);
                break;
            case 3:
                Assert.Equal(expected, cpu.E);
                break;
            case 4:
                Assert.Equal(expected, cpu.H);
                break;
            case 5:
                Assert.Equal(expected, cpu.L);
                break;
            case 6:
                Assert.Equal(expected, bus.ReadByte(0xC100));
                break;
            case 7:
                Assert.Equal(expected, cpu.A);
                break;
        }

        Assert.Equal((ushort)0xC00F, cpu.PC);
    }
    [Fact]
    public void LdAImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x3E, 0x42}); // LD A, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.A);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdBImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x06, 0x42}); // LD B, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.B);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdCImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x0E, 0x42}); // LD C, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.C);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdDImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x16, 0x42}); // LD D, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.D);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdEImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x1E, 0x42}); // LD E, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.E);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdHImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x26, 0x42}); // LD H, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.H);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdLImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x2E, 0x42}); // LD L, 0x42

        cpu.Step(); // Execute instruction

        Assert.Equal((byte)0x42, cpu.L);
        Assert.Equal((ushort)0xC002, cpu.PC);
    }
    [Fact]
    public void LdBCImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x01, 0x34, 0x12}); // LD BC, 0x1234

        cpu.Step(); // Execute instruction

        Assert.Equal((ushort)0x1234, cpu.BC);
        Assert.Equal((ushort)0xC003, cpu.PC);
    }
    [Fact]
    public void LdDEImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x11, 0x34, 0x12}); // LD DE, 0x1234

        cpu.Step(); // Execute instruction

        Assert.Equal((ushort)0x1234, cpu.DE);
        Assert.Equal((ushort)0xC003, cpu.PC);
    }
    [Fact]
    public void LdHLImmediateTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(new byte[] {0x21, 0x34, 0x12}); // LD HL, 0x1234

        cpu.Step(); // Execute instruction

        Assert.Equal((ushort)0x1234, cpu.HL);
        Assert.Equal((ushort)0xC003, cpu.PC);
    }
    [Fact]
    public void WriteAndReadFromMemoryThroughHLTest()
    {
        // create system and get CPU and MemoryBus
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC1, // LD HL, 0xC100
            0x3E, 0x42,       // LD A, 0x42
            0x77,             // LD (HL), A
            0x3E, 0x00,       // LD A, 0x00
            0x7E              // LD A, (HL)
        });

        // Execute instructions
        for (int i = 0; i < 5; i++)
        {
            cpu.Step();
        }

        Assert.Equal((byte)0x42, cpu.A);
        Assert.Equal((byte)0x42, bus.ReadByte(0xC100));
        Assert.Equal((ushort)0xC009, cpu.PC);
    }
    [Fact]
    public void UnsupportedOpcodeTest()
    {
        // create system and get CPU
        var (cpu, _, _) = CreateSystem(
            new byte[] { 0xD3 });

        // Execute instruction and assert that NotImplementedException is thrown
        var exception = Assert.Throws<NotImplementedException>(
            () => cpu.Step());

        // Assert the exception message correctly indicates the unsupported opcode
        Assert.Contains("0xD3", exception.Message);
    }
    [Fact]
    public void FlagsInitializeAsZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[] { 0x00 });

        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);

        Assert.Equal((byte)0x00, cpu.F);
    }
    [Fact]
    public void AddABBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 20, // LD B, 20
            0x80       // ADD A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)30, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
        Assert.Equal((ushort)0xC005, cpu.PC);
    }
    [Fact]
    public void AddABZeroCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 250, // LD A, 250
            0x06, 6,   // LD B, 6
            0x80       // ADD A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void AddABHalfCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 15, // LD A, 15
            0x06, 1,  // LD B, 1
            0x80      // ADD A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)16, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AddABFullCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 240, // LD A, 240
            0x06, 32,  // LD B, 32
            0x80       // ADD A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)16, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void AddAHLBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC1, // LD HL, 0xC100
            0x36, 20,         // LD (HL), 20
            0x3E, 10,         // LD A, 10
            0x86              // ADD A, (HL)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)30, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
        Assert.Equal((ushort)0xC008, cpu.PC);
    }
    [Fact]
    public void AddAHLZeroCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC1, // LD HL, 0xC100
            0x36, 6,          // LD (HL), 6
            0x3E, 250,        // LD A, 250
            0x86              // ADD A, (HL)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void AddAImmediateBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0xC6, 20  // ADD A, 20
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)30, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
        Assert.Equal((ushort)0xC004, cpu.PC);
    }
    [Fact]
    public void AddAImmediateZeroCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 250, // LD A, 250
            0xC6, 6    // ADD A, 6
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void AdcABBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 5,  // LD B, 5
            0x88      // ADC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)15, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AdcABCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 255, // LD A, 255
            0xC6, 1,   // ADD A, 1 (sets carry)
            0x06, 5,   // LD B, 5
            0x88       // ADC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)6, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AdcABHalfCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 255, // LD A, 255
            0xC6, 1,   // ADD A, 1 (sets carry)
            0x3E, 15,  // LD A, 15 (doesn't affect flags)
            0x06, 0,   // LD B, 0
            0x88       // ADC A, B
        });

        for (int i = 0; i < 5; i++)
        {
            cpu.Step();
        }

        Assert.Equal((byte)16, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AdcABZeroResultTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 255, // LD A, 255
            0xC6, 1,   // ADD A, 1 (sets carry)
            0x06, 255, // LD B, 255
            0x88       // ADC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void SubBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 5,  // LD B, 5
            0x90      // SUB B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)5, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SubBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 10, // LD B, 10
            0x90      // SUB B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SubBHalfBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x10, // LD A, 0x10
            0x06, 0x01, // LD B, 0x01
            0x90        // SUB B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)15, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SubBFullBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x05,  // LD A, 5
            0x06, 0x07, // LD B, 7
            0x90      // SUB B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)254, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void SubBFullBorrowWithoutHalfBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x01, // LD A, 0x01
            0x06, 0x10, // LD B, 0x10
            0x90        // SUB B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)241, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void SbcBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 5,  // LD B, 5
            0x98      // SBC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)5, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SbcBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 5,  // LD B, 5
            0x90,     // SUB B (sets C = false)
            0x98      // SBC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SbcBHalfBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x00, // LD A, 0x00
            0x06, 0x01, // LD B, 0x01
            0x90,       // SUB B (sets C = true)
            0x3E, 0x10, // LD A, 0x10
            0x06, 0x0F, // LD B, 0x0F
            0x98        // SBC A, B
        });

        for (int i = 0; i < 6; i++)
            cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void SbcBFullBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x00, // LD A, 0x00
            0x06, 0x01, // LD B, 0x01
            0x90,       // SUB B (sets C = true)
            0x3E, 5,    // LD A, 5
            0x06, 7,    // LD B, 7
            0x98        // SBC A, B
        });

        for (int i = 0; i < 6; i++)
            cpu.Step();

        Assert.Equal((byte)253, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void SbcBMaximumValueWithCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10,  // LD A, 10
            0x06, 255, // LD B, 255
            0x90,      // SUB B (sets C = true)
            0x3E, 10,  // LD A, 10 (preserves C)
            0x06, 255, // LD B, 255
            0x98       // SBC A, B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)10, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void AndBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0xD5,  // LD A, 0xD5 (11010101)
            0x06, 0x47, // LD B, 0x47 (01000111)
            0xA0
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)69, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AndBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0xD5,  // LD A, 0xD5 (11010101)
            0x06, 0x00, // LD B, 0x00 (00000000)
            0xA0
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void XorBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0xD5,  // LD A, 0xD5 (11010101)
            0x06, 0x47, // LD B, 0x47 (01000111)
            0xA8
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)146, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void XorBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0xD5,  // LD A, 0xD5 (11010101)
            0x06, 0xD5, // LD B, 0xD5 (11010101)
            0xA8
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void OrBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0xD5,  // LD A, 0xD5 (11010101)
            0x06, 0x47, // LD B, 0x47 (01000111)
            0xB0
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)215, cpu.A);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void OrBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x00,  // LD A, 0x00 (00000000)
            0x06, 0x00, // LD B, 0x00 (00000000)
            0xB0
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0, cpu.A);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void CPBBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 5,  // LD B, 5
            0xB8      // CP B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)10, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void CPBZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 10, // LD A, 10
            0x06, 10, // LD B, 10
            0xB8      // CP B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)10, cpu.A);
        Assert.True(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void CPBHalfBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x10, // LD A, 0x10
            0x06, 0x01, // LD B, 0x01
            0xB8      // CP B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)16, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void CPBFullBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x05,  // LD A, 5
            0x06, 0x07, // LD B, 7
            0xB8      // CP B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)5, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void CPBFullBorrowWithoutHalfBorrowTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x01, // LD A, 0x01
            0x06, 0x10, // LD B, 0x10
            0xB8      // CP B
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)1, cpu.A);
        Assert.False(cpu.z);
        Assert.True(cpu.n);
        Assert.False(cpu.h);
        Assert.True(cpu.c);
    }
    [Fact]
    public void LdBCMemoryTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
            0x01, 0x00, 0xC0, // LD BC, 0xC000
            0x3E, 0x42,       // LD A, 0x42
            0x02,             // LD (BC), A
            0x3E, 0x00,       // LD A, 0x00
            0x0A              // LD A, (BC)
        });

        for (int i = 0; i < 5; i++)
            cpu.Step();

        Assert.Equal((byte)0x42, cpu.A);
        Assert.Equal((byte)0x42, bus.ReadByte(0xC000));
        Assert.Equal((ushort)0xC000, cpu.BC);
    }
    [Fact]
    public void LdHLIncrementStoreTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC0, // LD HL, 0xC000
            0x3E, 0x42,       // LD A, 0x42
            0x22              // LD (HL+), A
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0x42, bus.ReadByte(0xC000));
        Assert.Equal((ushort)0xC001, cpu.HL);
    }
    [Fact]
    public void LdHLIncrementLoadTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC0, // LD HL, 0xC000
            0x36, 0x77,       // LD (HL), 0x77
            0x2A              // LD A, (HL+)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0x77, cpu.A);
        Assert.Equal((ushort)0xC001, cpu.HL);
    }
    [Fact]
    public void LdHLDecrementStoreTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
            0x21, 0x01, 0xC0, // LD HL, 0xC001
            0x3E, 0x42,       // LD A, 0x42
            0x32              // LD (HL-), A
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0x42, bus.ReadByte(0xC001));
        Assert.Equal((ushort)0xC000, cpu.HL);
    }
    [Fact]
    public void LdHLDecrementLoadTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x01, 0xC0, // LD HL, 0xC001
            0x36, 0x77,       // LD (HL), 0x77
            0x3A              // LD A, (HL-)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((byte)0x77, cpu.A);
        Assert.Equal((ushort)0xC000, cpu.HL);
    }
    [Fact]
    public void AddHLBCTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC0, // LD HL, 0xC000
            0x01, 0x00, 0x10, // LD BC, 0x1000
            0x09              // ADD HL, BC
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((ushort)0xD000, cpu.HL);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AddHLDEHalfCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0xFF, 0x0F, // LD HL, 0x0FFF
            0x11, 0x01, 0x00, // LD DE, 0x0001
            0x19              // ADD HL, DE
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((ushort)0x1000, cpu.HL);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void AddHLBCFullCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0xFF, 0xFF, // LD HL, 0xFFFF
            0x01, 0x01, 0x00, // LD BC, 0x0001
            0x09              // ADD HL, BC
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((ushort)0x0000, cpu.HL);
        Assert.True(cpu.h);
        Assert.True(cpu.c);
        Assert.False(cpu.n);
    }
    [Fact]
    public void AddHLSPTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x21, 0x00, 0xC0, // LD HL, 0xC000
            0x31, 0x00, 0x10, // LD SP, 0x1000
            0x39              // ADD HL, SP
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal((ushort)0xD000, cpu.HL);
        Assert.Equal((ushort)0x1000, cpu.SP);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void RLCABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x81, // LD A, 0x81
            0x07        // RLCA
        });

        cpu.Step(); 
        cpu.Step(); 

        Assert.Equal(0x03, cpu.A);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void RRCABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x3E, 0x81, // LD A, 0x81
            0x0F        // RRCA
        });

        cpu.Step(); 
        cpu.Step(); 

        Assert.Equal(0xC0, cpu.A);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void RLABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x37,        // SCF
        0x3E, 0x80,  // LD A, 0x80
        0x17         // RLA
        });

        cpu.Step(); 
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x01, cpu.A);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void RRABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x37,        // SCF
        0x3E, 0x01,  // LD A, 0x80
        0x1F         // RRA
        });

        cpu.Step(); 
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x80, cpu.A);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixRLCBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x81, // LD B, 0x81
        0xCB, 0x00  // RLC B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x03, cpu.B);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixRRCBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0x36, 0x81, // LD (HL), 0x81
        0xCB, 0x0E  // RRC (HL) (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0xC0, bus.ReadByte(0xC000));
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixRRBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x3E, 255, // LD A, 255
        0xC6, 1,   // ADD A, 1 (sets carry)
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0x36, 0x80, // LD (HL), 0x80
        0xCB, 0x1E  // RR (HL) (CB-prefixed opcode)
        });

        for (int i = 0; i < 5; i++)
            cpu.Step();

        Assert.Equal(0xC0, bus.ReadByte(0xC000));
        Assert.False(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixRLBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x3E, 255, // LD A, 255
        0xC6, 1,   // ADD A, 1 (sets carry)
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0x36, 0x01, // LD (HL), 0x80
        0xCB, 0x16  // RL (HL) (CB-prefixed opcode)
        });

        for (int i = 0; i < 5; i++)
            cpu.Step();

        Assert.Equal(0x03, bus.ReadByte(0xC000));
        Assert.False(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSLABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x81, // LD B, 0x81
        0xCB, 0x20  // SLA B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x02, cpu.B);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSRABasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x81, // LD B, 0x81
        0xCB, 0x28  // SRA B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xC0, cpu.B);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSRANonCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x80, // LD B, 0x80
        0xCB, 0x28  // SRA B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xC0, cpu.B);
        Assert.False(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSLANonCarryTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x01, // LD B, 0x01
        0xCB, 0x20  // SLA B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x02, cpu.B);
        Assert.False(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSwapBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0xE8, // LD B, 0xE8
        0xCB, 0x30  // SWAP B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x8E, cpu.B);
        Assert.False(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSRLBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0xE9, // LD B, 0xE9
        0xCB, 0x38  // SRL B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x74, cpu.B);
        Assert.True(cpu.c);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixSRLZeroTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x01, // LD B, 0x01
        0xCB, 0x38  // SRL B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x00, cpu.B);
        Assert.True(cpu.c);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
    }
    [Fact]
    public void CBPrefixBITPositiveTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x08, // LD B, 0x08
        0xCB, 0x58  // BIT 3, B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x08, cpu.B);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
    }
    [Fact]
    public void CBPrefixBITNegativeTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0x04, // LD B, 0x04
        0xCB, 0x58  // BIT 3, B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x04, cpu.B);
        Assert.True(cpu.z);
        Assert.False(cpu.n);
        Assert.True(cpu.h);
    }
    [Fact]
    public void CBPrefixRESBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x06, 0xFF, // LD B, 0xFF
        0xCB, 0x80  // RES 0, B (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xFE, cpu.B);
    }
    [Fact]
    public void CBPrefixSETBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0x36, 0x00,       // LD (HL), 0x00
        0xCB, 0xC6  // SET 0, (HL) (CB-prefixed opcode)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x01, bus.ReadByte(0xC000));
    }
    [Fact]
    public void POPandPUSHBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x31, 0x00, 0xD0, // LD SP, 0xD000
        0x01, 0x34, 0x12, // LD BC, 0x1234
        0xC5,             // PUSH BC
        0xD1              // POP DE
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x1234, cpu.DE);
        Assert.Equal(0xD000, cpu.SP);
    }
    [Fact]
    public void Loada16ABasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x3E, 0x42,       // LD A, 0x42
        0xEA, 0x00, 0xC0  // LD (0xC000), A 
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
        Assert.Equal(0x42, bus.ReadByte(0xC000));
    }
    [Fact]
    public void LoadAa16BasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0x36, 0x42,       // LD (HL), 0x42
        0xFA, 0x00, 0xC0  // LD A, (0xC000)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
    }
    [Fact]
    public void Loada8ABasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x3E, 0x42,       // LD A, 0x42
        0xE0, 0x00        // LD (0xFF00 + 0x00), A 
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
        Assert.Equal(0x42, bus.ReadByte(0xFF00));
    }
    [Fact]
    public void LoadAa8BasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x21, 0x00, 0xFF, // LD HL, 0xFF00
        0x36, 0x42,       // LD (HL), 0x42
        0xF0, 0x00        // LD A, (0xFF00 + 0x00)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
    }
    [Fact]
    public void LoadCABasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x3E, 0x42,       // LD A, 0x42
        0x0E, 0x10,       // LD C, 0x10
        0xE2              // LD (0xFF00 + C), A 
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
        Assert.Equal(0x42, bus.ReadByte(0xFF10));
    }
    [Fact]
    public void LoadACBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x21, 0x10, 0xFF, // LD HL, 0xFF10
        0x36, 0x42,       // LD (HL), 0x42
        0x0E, 0x10,       // LD C, 0x10
        0xF2              // LD A, (0xFF00 + C)
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0x42, cpu.A);
    }
    [Fact]
    public void Loada16SPBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x31, 0xEF, 0xCD, // LD SP, 0xCDEF
        0x08, 0x00, 0xC0  // LD (0xC000), SP
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xCDEF, cpu.SP);
        Assert.Equal(0xEF, bus.ReadByte(0xC000));
        Assert.Equal(0xCD, bus.ReadByte(0xC001));
    }
    [Fact]
    public void LoadSPHLBasicTest()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
        0x31, 0xEF, 0xCD, // LD SP, 0xCDEF
        0x21, 0x00, 0xC0, // LD HL, 0xC000
        0xF9              // LD SP, HL
        });

        cpu.Step();
        cpu.Step();
        cpu.Step();

        Assert.Equal(0xC000, cpu.SP);
    }
    [Fact]
    public void JumpRelativeBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x18, 0x02, // JR +2
        });

        cpu.Step();

        Assert.Equal(0xC004, cpu.PC);
    }
    [Fact]
    public void JumpUnconditionalBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0xC3, 0x20, 0xC0, // JP 0xC020
        });

        cpu.Step();

        Assert.Equal(0xC020, cpu.PC);
    }
    [Fact]
    public void JumpHLBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0x21, 0x20, 0xC0, // LD HL, 0xC020
        0xE9              // JP HL
        });

        cpu.Step();
        cpu.Step();

        Assert.Equal(0xC020, cpu.PC);
    }
    [Fact]
    public void RSTBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
        0xC7, // RST 0 (because PC starts at 0xC000 at the moment, this will set PC to 0x0000)
        });

        cpu.Step();

        Assert.Equal(0x0000, cpu.PC);
    }
    [Fact]
    public void CallA16_ThenRet_ReturnsToInstructionAfterCall()
    {
        var (cpu, bus, _) = CreateSystem(new byte[]
        {
            0x31, 0x00, 0xD0, // 0xC000: LD SP, 0xD000
            0xCD, 0x10, 0xC0, // 0xC003: CALL 0xC010
            0x3E, 0x99,       // 0xC006: LD A, 0x99
        });

        // Subroutine at 0xC010: LD B, 0x55 ; RET
        bus.LoadTestBytes(0xC010, new byte[] { 0x06, 0x55, 0xC9 });

        cpu.Step(); // LD SP
        cpu.Step(); // CALL

        Assert.Equal(0xC010, cpu.PC);
        Assert.Equal(0xCFFE, cpu.SP);
        Assert.Equal(0xC0, bus.ReadByte(0xCFFF)); // return address 0xC006, high byte
        Assert.Equal(0x06, bus.ReadByte(0xCFFE)); // low byte

        cpu.Step(); // LD B, 0x55
        cpu.Step(); // RET

        Assert.Equal(0xC006, cpu.PC);
        Assert.Equal(0xD000, cpu.SP);

        cpu.Step(); // LD A, 0x99
        Assert.Equal(0x55, cpu.B);
        Assert.Equal(0x99, cpu.A);
    }
    [Fact]
    public void AddSPBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x31, 0x00, 0xD0, // LD SP, 0xD000
            0xE8, 0x10        // ADD SP, 0x10
        });

        cpu.Step(); // LD SP
        cpu.Step(); // ADD SP

        Assert.Equal(0xD010, cpu.SP);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void LoadHLSPs8BasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0x31, 0x00, 0xD0, // LD SP, 0xD000
            0xF8, 0x10        // LD HL, SP + 0x10
        });

        cpu.Step(); // LD SP
        cpu.Step(); // LD HL

        Assert.Equal(0xD010, cpu.HL);
        Assert.False(cpu.z);
        Assert.False(cpu.n);
        Assert.False(cpu.h);
        Assert.False(cpu.c);
    }
    [Fact]
    public void EIDIBasicTest()
    {
        var (cpu, _, _) = CreateSystem(new byte[]
        {
            0xFB, // EI
            0xF3  // DI
        });

        cpu.Step();

        Assert.True(cpu.IME);

        cpu.Step();

        Assert.False(cpu.IME);
    }
}
