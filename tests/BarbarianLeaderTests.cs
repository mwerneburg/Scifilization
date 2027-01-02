// CivOne tests
//
// A barbarian leader whose escort was killed marched on the nearest city like any barbarian,
// walked in, and Diplomat.Confront took him for an envoy: barbarians are never formally at
// war (DeclareWar does not record them), so "at peace, no embassy yet" held and the
// Barbarians opened an embassy in the user's frontier town (Dec 2026).

using System.Linq;
using CivOne.Enums;
using CivOne.Units;

namespace CivOne.Tests
{
	public class BarbarianLeaderTests
	{
		[Fact]
		public void ALoneLeaderOpensNoEmbassy()
		{
			Sim.NewGame(width: 80, height: 50);
			for (int y = 18; y <= 22; y++)
			for (int x = 28; x <= 34; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			Game g = Game.Instance;
			Player ai = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != g.HumanPlayer);
			City town = g.AddCity(ai, 0, 30, 20)!;
			IUnit leader = g.CreateUnit(UnitType.Diplomat, 31, 20, 0)!;
			Sim.ClearTasks();

			AI.Instance(g.GetPlayer(0)).Move(leader);
			Sim.Settle();

			Assert.False(g.GetPlayer(0).HasEmbassy(ai), "the Barbarians opened an embassy");
			Assert.Equal(ai, town.Player);
		}

		private static (Game Game, Player Human) OpenField()
		{
			Sim.NewGame(width: 80, height: 50);
			for (int y = 18; y <= 22; y++)
			for (int x = 28; x <= 34; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Game.Instance.Animations = false;   // resolve the kill synchronously
			return (Game.Instance, Game.Instance.HumanPlayer);
		}

		// Real attacks, and twenty of them: a captor without Writing used to have one chance in
		// four of keeping the leader as a captured Diplomat to study, which would pay nothing.
		[Fact]
		public void ALoneLeaderIsAlwaysRansomed()
		{
			(Game g, Player human) = OpenField();
			byte own = g.PlayerNumber(human);
			Assert.False(human.HasAdvance(new Diplomat().RequiredTech!));
			Sim.ClearTasks();
			for (int i = 0; i < 20; i++)
			{
				short before = (short)(human.Gold = 50);
				IUnit leader = g.CreateUnit(UnitType.Diplomat, 31, 20, 0)!;
				IUnit armor = g.CreateUnit(UnitType.Armor, 30, 20, own)!;
				armor.MoveTo(1, 0);
				Sim.Settle();
				Assert.DoesNotContain(leader, g.GetUnits());
				Assert.Equal(before + 100, human.Gold);
				foreach (IUnit u in g.GetUnits().Where(u => u.Owner == own && u is Armor).ToArray()) g.DisbandUnit(u);
			}
		}

		[Fact]
		public void ALeaderKilledAmongHisMenPaysNothing()
		{
			(Game g, Player human) = OpenField();
			int before = human.Gold;
			g.CreateUnit(UnitType.Legion, 31, 20, 0);
			IUnit leader = g.CreateUnit(UnitType.Diplomat, 31, 20, 0)!;
			Assert.True(Screens.DestroyUnit.ResolveIfUnseen(leader, true, human));
			Assert.DoesNotContain(leader, g.GetUnits());
			Assert.Equal(before, human.Gold);
		}

		[Fact]
		public void ACivsOwnDiplomatIsNotRansomed()
		{
			(Game g, Player human) = OpenField();
			Player ai = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0 && p != human);
			int before = human.Gold;
			IUnit envoy = g.CreateUnit(UnitType.Diplomat, 31, 20, g.PlayerNumber(ai))!;
			Assert.True(Screens.DestroyUnit.ResolveIfUnseen(envoy, true, human));
			Assert.Equal(before, human.Gold);
		}
	}
}
