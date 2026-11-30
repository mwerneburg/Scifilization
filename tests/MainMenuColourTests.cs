// CivOne tests
//
// The start menu and the other pre-game menus kept the DOS palette's colour numbers: text in
// slot 5, the highlight in slot 11. In our palette slot 5 is the dark border brown, so every
// unselected item was dark brown on black (reported Nov 2026). They now use the dialogs'
// colours: light text on a faint amber highlight.

using System.Linq;
using System.Reflection;
using CivOne.Graphics;
using CivOne.Screens;

namespace CivOne.Tests
{
	public class MainMenuColourTests
	{
		private static double Luma(Colour c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;

		[Fact]
		public void TheStartMenuTextIsLightAndStandsOffItsHighlight()
		{
			Sim.EnsureRuntime();
			var credits = new Credits();
			typeof(Credits).GetMethod("CreateMenu", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(credits, null);
			var menus = (System.Collections.Generic.List<IMenu>)typeof(BaseScreen)
				.GetField("_menus", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(credits)!;
			Menu menu = (Menu)menus.Single();

			double text = Luma(menu.Palette[menu.TextColour]);
			double bar  = Luma(menu.Palette[menu.ActiveColour]);

			Assert.True(text >= 150, $"menu text luma {text:0}");
			Assert.True(text - bar >= 100, $"text {text:0} vs highlight {bar:0}");
			menu.Close();
		}

		// The panel the title screen draws behind the menu was a DOS raised box in slots 8, 15
		// and 7 (dark grey, white, light grey), which in our palette are cream and white: cream
		// text on a cream box. The panel beside the menu text must be as dark as the highlight.
		[Fact]
		public void TheStartMenuPanelIsDark()
		{
			Sim.EnsureRuntime();
			var credits = new Credits();
			MethodInfo update = typeof(Credits).GetMethod("HasUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!;
			for (uint t = 0; t < 3; t++) update.Invoke(credits, new object[] { t });

			int mx = (credits.Bitmap.Width - 120) / 2, my = credits.Bitmap.Height - 59;
			byte beside = credits.Bitmap[mx + 1, my + 24];   // inside the panel, left of the menu text

			Assert.True(Luma(credits.Palette[beside]) <= 60, $"panel slot {beside}, luma {Luma(credits.Palette[beside]):0}");
			foreach (IMenu m in (System.Collections.Generic.List<IMenu>)typeof(BaseScreen)
				.GetField("_menus", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(credits)!) m.Close();
		}

		// The difficulty, competition and tribe menus sat on a cream panel face, so the cream
		// menu text was all but invisible (reported Nov 30 2026). Their title and text must
		// stand off the panel they are drawn on.
		[Fact]
		public void TheNewGameMenuTextStandsOffItsPanel()
		{
			Sim.EnsureRuntime();
			var screen = new NewGame();
			Menu menu = (Menu)typeof(NewGame).GetMethod("CreateMenu", BindingFlags.NonPublic | BindingFlags.Instance)!
				.Invoke(screen, new object?[] { "Difficulty Level...", null, new[] { "Chieftain (easiest)" } })!;
			byte face = Free.Instance.Difficulties[143 + 60, 29 + 120];   // inside the menu panel, below the list

			double panel = Luma(screen.Palette[face]);
			Assert.True(Luma(screen.Palette[menu.TextColour]) - panel >= 100, $"text vs panel slot {face}, luma {panel:0}");
			Assert.True(Luma(screen.Palette[menu.TitleColour]) - panel >= 100, $"title vs panel slot {face}, luma {panel:0}");
		}
	}
}
