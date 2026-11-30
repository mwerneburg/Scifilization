// CivOne tests
//
// The interface help shown at the start of a game (Overlay.InterfaceHelp). Its labels were laid out
// on a 320x200 screen and drawn centred in the window, pointers and all; but the menu bar and the
// side panel are pinned to the window's edges, so on any real window the "Menu Bar" and "Active
// Unit" lines pointed into the empty map. And a plain Forest was labelled "Desert" (Nov 30 2026).

using System.Collections;
using System.Linq;
using System.Reflection;
using CivOne.IO;
using CivOne.Screens;
using CivOne.Tiles;

namespace CivOne.Tests
{
	public class InterfaceHelpTests
	{
		[Fact]
		public void APlainForestIsLabelledForest()
		{
			Sim.NewGame(width: 80, height: 50, competition: 4);
			Assert.Equal("Forest", Overlay.TerrainLabel(new Forest(10, 10, false)));
		}

		[Fact]
		public void TheMenuBarAndActiveUnitPointersReachTheWindowsEdges()
		{
			Sim.NewGame(width: 80, height: 50, competition: 4);
			var gamePlay = new GamePlay();
			Common.AddScreen(gamePlay);
			try
			{
				Overlay overlay = Overlay.InterfaceHelp;
				// The test runtime's canvas is 320x200, where centring is a no-op; a real window is bigger.
				typeof(BaseScreen).GetProperty("Bitmap")!.SetValue(overlay, new Bytemap(640, 400));
				int ox = (640 - 320) / 2, oy = (400 - 200) / 2;

				var labels = ((IEnumerable)typeof(Overlay).GetProperty("HelpLabels", BindingFlags.NonPublic | BindingFlags.Instance)!
					.GetValue(overlay)!).Cast<object>().ToList();
				(int x, int y) Pointer(string text)
				{
					object label = labels.Single(l => (string)l.GetType().GetField("Text")!.GetValue(l)! == text);
					return (ox + (int)label.GetType().GetField("PointX")!.GetValue(label)!,
					        oy + (int)label.GetType().GetField("PointY")!.GetValue(label)!);
				}

				(int mx, int my) = Pointer("Menu Bar");
				Assert.True(my < 8 && mx < 320, $"menu bar pointer at {mx},{my}");   // the bar is the top 8 rows

				// Side panel: 80 wide on the left by default; the unit block starts at 8+11+50+50 = 119.
				(int ux, int uy) = Pointer("Active Unit");
				Assert.True(ux < 80 && uy >= 119 && uy < 160, $"active unit pointer at {ux},{uy}");
			}
			finally
			{
				Common.DestroyScreen(gamePlay);
			}
		}
	}
}
