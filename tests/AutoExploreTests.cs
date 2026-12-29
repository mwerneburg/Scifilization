// CivOne tests
//
// Explorers on Auto Explore "always head NW without exception" (the user, Dec 2026). Open ground
// scores the same in every direction, and the scan kept the first tile it met, from the top left.
// The player's Explorer also gave up once the 8 tiles around it were charted, and would set off
// for land across water; it now uses the AI's search (Explorer.SetCourse, AI.Onward).

using System.Drawing;
using System.Linq;
using CivOne.Enums;
using CivOne.Tiles;
using CivOne.Units;

namespace CivOne.Tests
{
	public class AutoExploreTests : System.IDisposable
	{
		private const int CX = 80, CY = 50;
		private readonly bool _auto;
		public AutoExploreTests() { Sim.EnsureRuntime(); _auto = Settings.Instance.Autopilot; }
		public void Dispose() => Settings.Instance.Autopilot = _auto;

		// The player's Explorer at (80,50) on a square of plains, `half` tiles each way, with the
		// ground charted `seen` tiles round it.
		private static (Player us, Explorer explorer) APlain(int half, int seen)
		{
			Sim.NewGame(width: 160, height: 100);
			Settings.Instance.Autopilot = false;
			for (int y = 0; y < Map.HEIGHT; y++)
			for (int x = 0; x < Map.WIDTH; x++)
			{
				bool land = System.Math.Abs(x - CX) <= half && System.Math.Abs(y - CY) <= half;
				Map.Instance.ChangeTileType(x, y, land ? Terrain.Plains : Terrain.Ocean);
				Map.Instance[x, y].Hut = false;
			}
			Map.Instance.RecalculateContinentsIfDirty();
			Game g = Game.Instance;
			Player us = g.HumanPlayer;
			foreach (IUnit u in g.GetUnits().ToArray()) g.DisbandUnit(u);
			us.Explore(CX, CY, range: seen);
			var explorer = (Explorer)g.CreateUnit(UnitType.Explorer, CX, CY, g.PlayerNumber(us), false)!;
			Sim.ClearTasks();
			return (us, explorer);
		}

		private static void AutoExplore(Explorer e)
		{
			e.Goto = Point.Empty;
			typeof(Explorer).GetProperty("AutoExplore")!.SetValue(e, true);
			e.NewTurn();
		}

		private static Point[] Courses(Explorer e) => Enumerable.Range(0, 40).Select(_ => { AutoExplore(e); return e.Goto; }).ToArray();

		[Fact]
		public void OnOpenGroundItGoesAnyWay()
		{
			(Player _, Explorer e) = APlain(half: 20, seen: 1);

			Point[] to = Courses(e);

			Assert.Contains(to, p => p.X > CX);
			Assert.Contains(to, p => p.X < CX);
			Assert.Contains(to, p => p.Y > CY);
			Assert.Contains(to, p => p.Y < CY);
		}

		[Fact]
		public void OnceMovingItKeepsItsCourse()
		{
			(Player _, Explorer e) = APlain(half: 20, seen: 1);
			for (int i = 0; i < 3; i++)
			{
				e.NewTurn();
				Assert.True(e.MoveTo(1, 0), "fixture: could not step east");
				Sim.Settle();
			}
			Assert.Equal(CX + 3, e.X);

			Assert.All(Courses(e), p => Assert.True(p.X > e.X && p.Y == CY, $"turned off for {p}"));
		}

		// Ten tiles charted all round, more than the short scan sees; the fog is as near on every side.
		[Fact]
		public void WithTheGroundNearbyChartedItGoesOnToTheFog()
		{
			(Player us, Explorer e) = APlain(half: 20, seen: 10);
			Assert.Null(AI.Instance(us).BestExploreTile(e, huts: false));

			Point[] to = Courses(e);

			Assert.True(e.AutoExplore, "gave up with unseen land in reach");
			Assert.All(to, p => Assert.Equal(11, Common.DistanceToTile(CX, CY, p.X, p.Y)));
			Assert.Contains(to, p => p.Y > CY);
			Assert.Contains(to, p => p.Y < CY);
		}

		[Fact]
		public void ItDoesNotSetOffForLandAcrossWater()
		{
			(Player us, Explorer e) = APlain(half: 2, seen: 3);
			for (int y = CY - 2; y <= CY + 2; y++)
			for (int x = CX + 5; x <= CX + 9; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Plains);
			Map.Instance.RecalculateContinentsIfDirty();
			Assert.False(us.Visible(CX + 7, CY), "fixture: the far shore is charted");

			AutoExplore(e);

			Assert.True(e.Goto.IsEmpty, $"set off for {e.Goto}");
			Assert.False(e.AutoExplore);
		}

		// A hut can hold Barbarians: the AI's Explorer goes for one, the player's is not sent.
		[Fact]
		public void ItIsNotDrawnToAHut()
		{
			(Player us, Explorer e) = APlain(half: 20, seen: 1);
			Map.Instance[CX + 6, CY].Hut = true;
			Assert.Equal(CX + 6, AI.Instance(us).BestExploreTile(e)!.X);

			Assert.DoesNotContain(new Point(CX + 6, CY), Courses(e));
		}
	}
}
