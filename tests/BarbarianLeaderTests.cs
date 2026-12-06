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
	}
}
