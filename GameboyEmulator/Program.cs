using System;

using GameboyEmulator;

if (args.Length < 1)
{
    Console.WriteLine("Usage: dotnet run --project GameboyEmulator -- <Path to GB ROM file>");
    return;
}

var cartridge = new Cartridge(args[0]);
Console.WriteLine($"Loaded: {cartridge.Title} (type 0x{cartridge.CartridgeType:X2}, {cartridge.FileSize} bytes)");

var memory = new Memory();
var bus = new MemoryBus(cartridge, memory);

var cpu = new CPU(bus);

while (true)
{
    cpu.Step();
}
