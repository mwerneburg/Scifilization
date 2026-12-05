// CivOne tests
//
// There were two Dome Status screens: the Advisors menu's (DomeStatusReport, with the infuse
// buttons) and a second under World. The World one went, and the Advisors one now shows when
// the visitors land, once the approach warning has set the date (the user, Dec 2026).

using System.IO;
using System.Linq;
using System.Reflection;
using CivOne.Graphics;
using CivOne.Screens.Reports;

namespace CivOne.Tests
{
	public class DomeStatusTests
	{
		[Fact]
		public void TheArrivalLineGivesTheYearAndTheTurnsLeft()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			Assert.Null(DomeStatusReport.ArrivalLine());

			g.GameTurn = 300;
			g.OlvirArrivalTurn = 312;
			string line = DomeStatusReport.ArrivalLine()!;
			Assert.Contains(Common.YearString(312), line);
			Assert.Contains("12 turns away", line);
		}

		// The line is drawn, in the alert colour, only while an arrival is scheduled.
		[Fact]
		public void TheScreenShowsTheArrivalOnlyWhenItIsKnown()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			MethodInfo update = typeof(DomeStatusReport).GetMethod("HasUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!;
			int AlertPixels()
			{
				var screen = (DomeStatusReport)typeof(DomeStatusReport)
					.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, System.Type.EmptyTypes, null)!.Invoke(null);
				update.Invoke(screen, new object[] { 0u });
				int n = 0;
				for (int y = 30; y < 50; y++)
					for (int x = 0; x < screen.Bitmap.Width; x++)
						if (screen.Bitmap[x, y] == CassetteTheme.ALERT) n++;
				return n;
			}

			Assert.Equal(0, AlertPixels());
			g.OlvirArrivalTurn = (uint)(g.GameTurn + 20);
			Assert.True(AlertPixels() > 0, "no arrival line drawn");
		}

		// Its columns were offsets from the DOS 320 column while the body ran to the window's
		// edge, so on a 640-wide window the Infuse header and buttons drew off-screen.
		[Fact]
		public void TheInfuseColumnIsOnScreenInAWideWindow()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			typeof(Game).GetMethod("AssignDomeComponents", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(g, null);
			Sim.ClearTasks();
			var screen = (DomeStatusReport)typeof(DomeStatusReport)
				.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, System.Type.EmptyTypes, null)!.Invoke(null);
			typeof(CivOne.Screens.BaseScreen).GetProperty("Bitmap")!.SetValue(screen, new CivOne.IO.Bytemap(640, 400));
			typeof(DomeStatusReport).GetMethod("HasUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(screen, new object[] { 0u });

			int header = 0;   // the "Infuse" heading, in the right quarter of the column-header rows
			for (int y = 30; y < 60; y++)
				for (int x = 480; x < 640; x++)
					if (screen.Bitmap[x, y] == CassetteTheme.INK_LOW) header++;
			Assert.True(header > 0, "no Infuse heading on the right of a 640-wide window");
		}

		[Fact]
		public void ThereIsOneDomeStatusScreen()
		{
			string menus = File.ReadAllText(Path.Combine(Sim.RepoRoot(), "src", "Screens", "GamePlay.cs"));
			Assert.Single(System.Text.RegularExpressions.Regex.Matches(menus, "\"Dome Status\"").Cast<object>());
			Assert.Contains("new DomeStatusReport()", menus);
		}
	}
}
