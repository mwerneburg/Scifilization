// CivOne tests
//
// The AI sent Diplomat after Diplomat to the same city, because the nearest city is always the
// nearest city, and a Police Station that caught each one taught it nothing (the user, Dec 2026).
// A civ now sends one agent at a time, rests a city after a mission, and stays away from one
// whose police have caught an agent for as long as the station stands.

using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using CivOne.Advances;
using CivOne.Buildings;
using CivOne.Enums;
using CivOne.Units;

namespace CivOne.Tests
{
	public class SpyMemoryTests
	{
		// Us at war with them; their near city at (40,25), their far one at (46,25).
		private static (Game g, Player us, City near, City far) AWorld()
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			for (int y = 15; y <= 35; y++)
			for (int x = 28; x <= 56; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			Player[] ps = g.Players.Where(p => p is not null && g.PlayerNumber(p) != 0 && p != g.HumanPlayer).ToArray();
			(Player us, Player them) = (ps[0], ps[1]);
			us.Explore(42, 25, range: 14);
			City near = g.AddCity(them, 0, 40, 25)!, far = g.AddCity(them, 1, 46, 25)!;
			near.Size = far.Size = 5;
			us.Gold = 0;   // no buying the place outright
			us.DeclareWar(them);
			Sim.ClearTasks();
			Assert.True(us.IsAtWar(them), "fixture: they must be at war");
			return (g, us, near, far);
		}

		private static IUnit ASpy(Game g, Player us) => g.CreateUnit(UnitType.Diplomat, 39, 25, g.PlayerNumber(us), false)!;

		private static Point TargetOf(Player us, IUnit spy)
		{
			spy.Goto = Point.Empty;
			typeof(AI).GetMethod("AssignMission", BindingFlags.NonPublic | BindingFlags.Instance)!
				.Invoke(AI.Instance(us), new object[] { spy });
			return spy.Goto;
		}

		private static void RunMission(Game g, Player us, City city)
		{
			IUnit spy = ASpy(g, us);
			typeof(Diplomat).GetMethod("Confront", BindingFlags.NonPublic | BindingFlags.Instance)!
				.Invoke(spy, new object[] { city.X - spy.X, city.Y - spy.Y });
			Sim.ClearTasks();
			if (g.GetUnits().Contains(spy)) g.DisbandUnit(spy);
		}

		private static Point At(City c) => new Point(c.X, c.Y);

		[Fact]
		public void TheFirstAgentGoesToTheNearestCity()
		{
			(Game g, Player us, City near, City _) = AWorld();
			near.AddBuilding(new PoliceStation());   // nobody has met the police yet
			Assert.Equal(At(near), TargetOf(us, ASpy(g, us)));
		}

		[Fact]
		public void ACityIsRestedAfterAMissionThenVisitedAgain()
		{
			(Game g, Player us, City near, City far) = AWorld();
			RunMission(g, us, near);
			IUnit spy = ASpy(g, us);

			Assert.Equal(At(far), TargetOf(us, spy));
			g.GameTurn += (ushort)City.TechStealCooldown;
			Assert.Equal(At(near), TargetOf(us, spy));
		}

		[Fact]
		public void ThePoliceAreRememberedForAsLongAsTheStationStands()
		{
			(Game g, Player us, City near, City far) = AWorld();
			near.AddBuilding(new PoliceStation());
			RunMission(g, us, near);
			g.GameTurn += (ushort)(City.TechStealCooldown * 5);
			IUnit spy = ASpy(g, us);

			Assert.Equal(At(far), TargetOf(us, spy));
			near.RemoveBuilding<PoliceStation>();
			Assert.Equal(At(near), TargetOf(us, spy));
		}

		[Fact]
		public void TwoAgentsDoNotGoToOneCity()
		{
			(Game g, Player us, City near, City far) = AWorld();
			Assert.Equal(At(near), TargetOf(us, ASpy(g, us)));
			Assert.Equal(At(far), TargetOf(us, ASpy(g, us)));
		}

		// Police do not stop an ambassador, so they must not cost a civ its embassy.
		[Fact]
		public void AnEnvoyStillCallsOnAPolicedCity()
		{
			(Game g, Player us, City near, City _) = AWorld();
			near.AddBuilding(new PoliceStation());
			RunMission(g, us, near);
			us.MakePeace(near.Player);
			Sim.ClearTasks();
			Assert.False(us.IsAtWar(near.Player) || us.HasEmbassy(near.Player), "fixture: at peace, no embassy");

			Assert.Equal(At(near), TargetOf(us, ASpy(g, us)));
		}

		[Fact]
		public void TheLessonSurvivesASaveAndLoad()
		{
			(Game g, Player us, City near, City _) = AWorld();
			near.AddBuilding(new PoliceStation());
			RunMission(g, us, near);
			byte slot = g.PlayerNumber(us);
			int turn = g.GameTurn;
			string path = Path.Combine(Settings.Instance.SavesDirectory, "spymemory.cos");

			g.SaveCos(path);
			Sim.ResetState();
			Assert.True(Game.LoadCos(path), "the save just written did not load");
			File.Delete(path);

			Assert.Equal(new[] { 40, 25, turn, 1 }, AI.Instance(Game.Instance.GetPlayer(slot)).SpyMissionEntries().Single());
		}

		// The theft runs from the task queue. The agent must be gone before it does, or it goes
		// on acting and steals again: up to 12 advances in a turn for a civ on Autopilot.
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void OneAgentStealsOneAdvance(bool autopilot)
		{
			(Game g, Player us, City near, City _) = AWorld();
			if (autopilot)
			{
				Settings.Instance.Autopilot = true;
				us = g.HumanPlayer;
				us.Explore(42, 25, range: 14);
				us.Gold = 0;
				us.DeclareWar(near.Player);
				Sim.ClearTasks();
			}
			g.GameTurn = 100;   // a theft on turn 0 reads as none
			foreach (IAdvance a in Common.Advances.Take(20)) near.Player.AddAdvance(a, false);
			int before = us.Advances.Length;
			IUnit spy = ASpy(g, us);
			spy.Goto = At(near);

			for (int i = 0; i < 10 && g.GetUnits().Contains(spy); i++) AI.Instance(us).Move(spy);
			for (int i = 0; i < 200 && GameTask.Any(); i++) GameTask.Update();

			Assert.DoesNotContain(spy, g.GetUnits());
			Assert.True(near.TechStolen, "the city is not locked against another theft");
			Assert.Equal(before + 1, us.Advances.Length);
		}
	}
}
