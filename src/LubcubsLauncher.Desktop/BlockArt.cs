using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
namespace LubcubsLauncher.Desktop;
// Original vector pixel artwork. These are category illustrations, never map screenshots.
public sealed class BlockArt(string category,int seed=1):Control {
 static IBrush B(string s)=>Brush.Parse(s);
 public override void Render(DrawingContext context){base.Render(context);var w=Bounds.Width;var h=Bounds.Height;var sx=w/80;var sy=h/40;
  void R(double x,double y,double width,double height,string color)=>context.FillRectangle(B(color),new Rect(x*sx,y*sy,width*sx,height*sy));
  R(0,0,80,40,"#80C4C3");R(0,23,80,17,"#3A6141");R(0,28,80,12,"#5D4434");R(0,25,80,3,"#709947");R(8,6,15,3,"#D6E9D3");R(12,4,8,2,"#D6E9D3");R(57,9,17,3,"#D6E9D3");
  var random=new Random(seed);for(var i=0;i<45;i++)R(random.Next(80),random.Next(29,40),2,1,"#75533B");
  switch(category){
   case "Tycoon":R(23,13,35,17,"#B6A17D");R(20,11,41,3,"#5A5143");R(28,18,7,7,"#536B68");R(40,18,7,7,"#536B68");R(51,16,4,12,"#765942");R(29,5,6,6,"#645F53");R(30,2,8,2,"#B8C9BE");R(8,28,62,3,"#333C32");for(var i=0;i<6;i++)R(12+i*10,27,4,2,"#C8A750");break;
   case "Simulator":R(20,20,12,11,"#AA8556");R(18,17,16,7,"#D1AF72");R(21,17,3,3,"#4C3932");R(28,17,3,3,"#4C3932");R(23,23,6,2,"#4C3932");R(47,14,15,16,"#638BA1");R(45,12,19,8,"#80BCC1");R(49,14,3,3,"#263E48");R(57,14,3,3,"#263E48");R(68,20,5,5,"#E7D26B");break;
   case "Adventure":R(18,13,43,17,"#606B61");R(23,7,8,23,"#7A8272");R(49,7,8,23,"#7A8272");R(32,17,15,13,"#253931");R(34,14,11,3,"#253931");R(24,5,6,3,"#9CA08B");R(50,5,6,3,"#9CA08B");R(37,26,5,14,"#B39D6C");break;
   default:R(24,18,9,12,"#626C64");R(38,13,9,17,"#88907C");R(52,8,9,22,"#BBC0A5");R(25,16,7,2,"#90B45D");R(39,11,7,2,"#90B45D");R(53,6,7,2,"#90B45D");break;
  }
 }
}
public sealed class Terrain(string kind):Control {
 public override void Render(DrawingContext ctx){var random=new Random(51);var colors=kind=="stone"?new[]{"#202823","#242D27","#29312A","#1E2521"}:new[]{"#342A22","#3B3025","#403327","#30271F"};ctx.FillRectangle(Brush.Parse(colors[0]),Bounds);for(var y=0;y<Bounds.Height;y+=8)for(var x=0;x<Bounds.Width;x+=8)ctx.FillRectangle(Brush.Parse(colors[random.Next(colors.Length)]),new Rect(x,y,8,8));}
}
