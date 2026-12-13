// CivOne tests
//
// A strike on the player's units or city is always shown in Enemy Moves and Watch mode (the
// user, Dec 2026). A barbarian attacking out of the fog was neither animated nor followed by
// the map, which aborted any enemy move from a tile the player could not see.

using System.Linq;
using CivOne.Enums;
using CivOne.Tasks;
using CivOne.Units;

namespace CivOne.Tests
{
	public class StrikeOnUsTests
	{
		// A barbarian Legion in the fog, one tile east of the player's Militia.
		private static (IUnit legion, IUnit militia) ARaid()
		{
			Sim.NewGame(width: 80, height: 50);
			for (int x = 38; x <= 44; x++) Map.Instance.ChangeTileType(x, 25, Terrain.Grassland1);
			Map.Instance.RecalculateContinentsIfDirty();
			Game g = Game.Instance;
			IUnit militia = g.CreateUnit(UnitType.Militia, 40, 25, g.PlayerNumber(g.HumanPlayer))!;
			IUnit legion = g.CreateUnit(UnitType.Legion, 41, 25, 0)!;
			Sim.ClearTasks();
			return (legion, militia);
		}

		private static MoveUnit Strike(IUnit legion)
		{
			legion.MoveTo(-1, 0);
			MoveUnit move = ((BaseUnit)legion).Movement!;
			Sim.ClearTasks();
			return move;
		}

		[Theory]
		[InlineData(true, false)]
		[InlineData(false, true)]
		public void AStrikeOnUsIsShown(bool enemyMoves, bool watch)
		{
			var (legion, _) = ARaid();
			Game.Instance.EnemyMoves = enemyMoves;
			Settings.Instance.WatchMode = watch;
			try
			{
				MoveUnit move = Strike(legion);
				Assert.True(move.StrikeOnHuman, "not marked as a strike on us");
				Assert.True(move.Animating, "a strike on us from the fog was not animated");
			}
			finally { Settings.Instance.WatchMode = false; }
		}

		// The control: with both off, nothing changes.
		[Fact]
		public void WithBothOffItIsNotMarked()
		{
			var (legion, _) = ARaid();
			Game.Instance.EnemyMoves = false;
			Settings.Instance.WatchMode = false;

			Assert.False(Strike(legion).StrikeOnHuman);
		}
	}
}
