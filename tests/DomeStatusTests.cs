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
using CivOne.Units;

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

		// An AI civ with a Dome part under way in one city and something else in another.
		private static (Game g, City site, City other, IUnit caravan) ADomeUnderWay()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			typeof(Game).GetMethod("AssignDomeComponents", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(g, null);
			var kv = g.DomeAssignments.First(k => g.GetPlayer(k.Key) != g.HumanPlayer);
			Player ai = g.GetPlayer(kv.Key);
			ai.Explore(30, 20, range: 12);
			City site = g.AddCity(ai, 0, 30, 20)!;
			site.SetProduction(Reflect.GetWonders().First(w => w.Id == (byte)kv.Value[0]));
			site.Shields = 100;
			City other = g.AddCity(ai, 1, 38, 20)!;
			other.SetProduction(new CivOne.Buildings.Granary());
			other.Shields = 10;
			IUnit caravan = g.CreateUnit(CivOne.Enums.UnitType.Caravan, 37, 20, g.PlayerNumber(g.HumanPlayer))!;
			Sim.ClearTasks();
			return (g, site, other, caravan);
		}

		// The shields reach the Dome part wherever the caravan arrives (Dec 2026: caravans
		// sent to another of the civ's cities fed its granary and the Dome never moved).
		[Fact]
		public void ACaravanAssistsTheDomePartNotTheCityItReached()
		{
			var (g, site, other, caravan) = ADomeUnderWay();

			CivOne.Units.CaravanActions.AssistDome(caravan, other);

			Assert.Equal(150, site.Shields);
			Assert.Equal(10, other.Shields);
			Assert.DoesNotContain(caravan, g.GetUnits());
		}

		// Infusing redraws the table in place; the new figure must not print over the old one.
		[Fact]
		public void ARedrawMatchesAFreshScreen()
		{
			var (g, site, _, _) = ADomeUnderWay();
			ConstructorInfo ctor = typeof(DomeStatusReport).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, System.Type.EmptyTypes, null)!;
			MethodInfo update = typeof(DomeStatusReport).GetMethod("HasUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!;
			MethodInfo setUpdate = typeof(BaseReport).GetMethod("SetUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!;

			var screen = (DomeStatusReport)ctor.Invoke(null);
			update.Invoke(screen, new object[] { 0u });
			site.Shields = 190;                       // 33% -> 63%
			setUpdate.Invoke(screen, null);
			update.Invoke(screen, new object[] { 0u });

			var fresh = (DomeStatusReport)ctor.Invoke(null);
			update.Invoke(fresh, new object[] { 0u });
			for (int y = 0; y < fresh.Bitmap.Height; y++)
				for (int x = 0; x < fresh.Bitmap.Width; x++)
					Assert.True(fresh.Bitmap[x, y] == screen.Bitmap[x, y], $"redraw differs at {x},{y}");
		}

		// "Assist dome construction" ran past the right edge of a fixed 140px box.
		[Fact]
		public void TheCaravanDialogFitsItsLongestChoice()
		{
			var (g, _, other, caravan) = ADomeUnderWay();
			var gamePlay = new CivOne.Screens.GamePlay();   // the dialog borrows its palette
			Common.AddScreen(gamePlay);
			try
			{
				var dialog = (CivOne.Screens.BaseScreen)typeof(CivOne.Screens.Dialogs.CaravanChoice)
					.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(CivOne.Units.ICaravan), typeof(City) }, null)!
					.Invoke(new object[] { caravan, other });
				typeof(CivOne.Screens.Dialogs.CaravanChoice).GetMethod("HasUpdate", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(dialog, new object[] { 0u });

				var menus = (System.Collections.Generic.List<CivOne.Screens.IMenu>)typeof(CivOne.Screens.BaseScreen)
					.GetField("_menus", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(dialog)!;
				var menu = (CivOne.Screens.Menu)menus.Single();
				Assert.Equal(3, menu.Items.Count);   // the assist choice is offered
				Assert.True(menu.MenuWidth >= Resources.Instance.GetTextSize(0, "Assist dome construction").Width + 4,
					$"menu {menu.MenuWidth}px");
				menu.Close();
			}
			finally { Common.DestroyScreen(gamePlay); }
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
