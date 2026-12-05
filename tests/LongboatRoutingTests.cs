// CivOne tests
//
// The path planner routed only four named unarmed units around foreign units, while the move
// itself (BaseUnit.Confront) refuses every unit with no attack. The Longboat fell between them:
// a barbarian Sail lay on the first tile out of Kororareka, the Maori Longboats were planned
// through it, refused, and sat in port from turn 300 on (seed 101, Dec 2026). Routed around
// it, they founded two cities on the next landmass within seven turns.

using System.Linq;
using CivOne.Enums;
using CivOne.Tiles;
using CivOne.Units;

namespace CivOne.Tests
{
	public class LongboatRoutingTests
	{
		// An AI Longboat at sea with a New World to the east, and barbarian Sails across the
		// three tiles ahead of it, so every eastward route starts on one unless it goes round.
		private static (Player p, IUnit boat) Blocked(bool barbarians = true)
		{
			Sim.NewGame(width: 80, height: 50);
			for (int y = 18; y <= 32; y++)
			for (int x = 36; x <= 51; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Ocean);
			for (int y = 22; y <= 28; y++)
			for (int x = 52; x <= 58; x++)
				Map.Instance.ChangeTileType(x, y, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			Game g = Game.Instance;
			Player p = g.Players.First(x => x is not null && g.PlayerNumber(x) != 0 && x != g.HumanPlayer);
			p.Explore(45, 25, range: 14);
			IUnit boat = g.CreateUnit(UnitType.Longboat, 45, 25, g.PlayerNumber(p))!;
			if (barbarians)
				for (int y = 24; y <= 26; y++) g.CreateUnit(UnitType.Sail, 46, y, 0);
			Sim.ClearTasks();
			return (p, boat);
		}

		[Fact]
		public void TheRouteGoesAroundAShipItCannotFight()
		{
			var (_, boat) = Blocked();
			ITile? step = Common.GotoStep(boat, 52, 25);
			Assert.NotNull(step);
			Assert.False(step!.X == 46, $"planned through a barbarian Sail at ({step.X},{step.Y})");
		}

		// A ship moving onto a step already planned: the saved route must not be reused.
		[Fact]
		public void APlannedStepTakenByAShipItCannotFightIsDropped()
		{
			var (_, boat) = Blocked(barbarians: false);
			ITile first = Common.GotoStep(boat, 52, 25)!;
			Game.Instance.CreateUnit(UnitType.Sail, first.X, first.Y, 0);
			Sim.ClearTasks();
			ITile? again = Common.GotoStep(boat, 52, 25);
			Assert.NotNull(again);
			Assert.False(again!.X == first.X && again.Y == first.Y, $"kept the step at ({first.X},{first.Y})");
		}

		[Fact]
		public void TheAiLongboatPutsToSea()
		{
			var (p, boat) = Blocked();
			AI.Instance(p).Move(boat);
			Sim.Settle();
			Assert.False(boat.X == 45 && boat.Y == 25, $"still at (45,25), goto ({boat.Goto.X},{boat.Goto.Y})");
		}
	}
}
