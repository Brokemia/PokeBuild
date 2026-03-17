using PokemonRomTools;
using System.Text;

const string RomPath = @"C:\Users\rrwth\OneDrive\Documents\Pokemon Romhack\POKEMON_W2_IRDO01_00.nds";
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var romReader = new RomReader();

using var stream = new FileStream(RomPath, FileMode.Open);
var rom = romReader.LoadRom(stream);
stream.Dispose();

var romWriter = new RomWriter();
romWriter.WriteRom(new MemoryStream(), rom);

Console.WriteLine(rom.Header.GameTitle);
