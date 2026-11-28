using System.IO.Compression;
using System.Text;
using System.Buffers.Binary;
namespace LubcubsLauncher.Core;
// Minimal bounded NBT reader: only compound/list/string values are retained.
public static class NbtMetadata {
 public static (string? Minecraft,string? Forge) Read(string file){
  using var input=File.OpenRead(file);using var gzip=new GZipStream(input,CompressionMode.Decompress);using var memory=new MemoryStream();var buffer=new byte[8192];int n;while((n=gzip.Read(buffer))>0){if(memory.Length+n>64*1024*1024)throw new InvalidDataException("NBT is too large.");memory.Write(buffer,0,n);}memory.Position=0;using var reader=new BinaryReader(memory);
  byte B()=>reader.ReadByte();
  short S(){var b=reader.ReadBytes(2);if(b.Length!=2)throw new EndOfStreamException();return BinaryPrimitives.ReadInt16BigEndian(b);}
  int I(){var b=reader.ReadBytes(4);if(b.Length!=4)throw new EndOfStreamException();return BinaryPrimitives.ReadInt32BigEndian(b);}
  string Str(){var len=(ushort)S();var b=reader.ReadBytes(len);if(b.Length!=len)throw new EndOfStreamException();return Encoding.UTF8.GetString(b);}
  void Skip(long length){if(length<0||length>memory.Length-memory.Position)throw new InvalidDataException("Invalid NBT length.");memory.Position+=length;}
  object? Payload(byte type,int depth){if(depth>64)throw new InvalidDataException("NBT nesting too deep.");switch(type){
   case 1:Skip(1);return null;case 2:Skip(2);return null;case 3:Skip(4);return null;case 4:Skip(8);return null;case 5:Skip(4);return null;case 6:Skip(8);return null;
   case 7:Skip(I());return null;case 8:return Str();
   case 9:var child=B();var count=I();if(count<0||count>1000000)throw new InvalidDataException("Invalid NBT list.");var list=new List<object?>();for(int i=0;i<count;i++)list.Add(Payload(child,depth+1));return list;
   case 10:var dict=new Dictionary<string,object?>();byte t;while((t=B())!=0){var name=Str();dict[name]=Payload(t,depth+1);}return dict;
   case 11:Skip(checked((long)I()*4));return null;case 12:Skip(checked((long)I()*8));return null;default:throw new InvalidDataException("Unsupported NBT tag.");
  }}
  if(memory.Length<3)throw new InvalidDataException("World NBT is empty or truncated.");
  if(B()!=10)throw new InvalidDataException("Expected NBT root compound.");Str();var root=(Dictionary<string,object?>)Payload(10,0)!;
  string? mc=null,forge=null;
  if(root.GetValueOrDefault("FML") is Dictionary<string,object?> fml&&fml.GetValueOrDefault("ModList") is List<object?> mods)foreach(var item in mods.OfType<Dictionary<string,object?>>()){
   var id=item.GetValueOrDefault("ModId") as string;var version=item.GetValueOrDefault("ModVersion") as string;if(id=="minecraft")mc=version;if(id=="forge")forge=version;
  }
  if(mc==null&&root.GetValueOrDefault("Data") is Dictionary<string,object?> data&&data.GetValueOrDefault("Version") is Dictionary<string,object?> ver)mc=ver.GetValueOrDefault("Name") as string;
  return(mc,forge);
 }
}
