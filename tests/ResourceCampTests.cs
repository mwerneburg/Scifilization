// CivOne tests
//
// Reported: a human settler ordered to build a coal camp never seems to finish — the
// "Build Coal Camp" order is still offered on the same tile afterwards. AI camps do
// appear. These walk the order from BuildCamp() to Game.ResourceCamps.

using System.Linq;
using CivOne;
using CivOne.Enums;
using CivOne.Tiles;
using CivOne.Units;

namespace CivOne.Tests
{
	public class ResourceCampTests
	{
		// Game.ResourceAt reads Coal off any hills tile carrying a special.
		private static (Player owner, Settlers unit) ASettlerOnCoal(bool human)
		{
			Sim.NewGame(width: 80, height: 50);
			Game g = Game.Instance;
			// Specials are position-derived, so lay hills down until one comes up special.
			// A full block row (one special per 4x4 block), so it reaches the coal half of the
			// seams; the other half is copper (BaseTile.SecondSeam).
			for (int y = 20; y < 24; y++)
			for (int x = 25; x < 40; x++) Map.Instance.ChangeTileType(x, y, Terrain.Hills);
			Map.Instance.RecalculateContinentsIfDirty();
			ITile coal = Enumerable.Range(20, 4).SelectMany(y => Enumerable.Range(25, 15).Select(x => Map.Instance[x, y]))
				.First(t => Game.ResourceAt(t) == StrategicResource.Coal);

			Player p = human
				? g.HumanPlayer
				: g.Players.First(x => x is not null && g.PlayerNumber(x) != 0 && x != g.HumanPlayer);
			p.Explore(coal.X, coal.Y, range: 4);
			var u = (Settlers)g.CreateUnit(UnitType.Settlers, coal.X, coal.Y, g.PlayerNumber(p))!;
			Sim.ClearTasks();
			return (p, u);
		}

		[Fact]
		public void TheTileUnderTheSettler_CarriesACoalDeposit()
		{
			var (_, unit) = ASettlerOnCoal(human: false);
			Assert.Equal(StrategicResource.Coal, Game.ResourceAt(Map.Instance[unit.X, unit.Y]));
		}

		// The order is accepted and takes three turns, as for the AI.
		[Fact]
		public void AnAIsCampCompletesAfterThreeTurns()
		{
			var (owner, unit) = ASettlerOnCoal(human: false);

			Assert.True(unit.BuildCamp());
			for (int i = 0; i < 3; i++) unit.NewTurn();

			Assert.True(Game.Instance.ResourceCamps.ContainsKey((unit.X, unit.Y)));
			Assert.True(Game.Instance.HasResource(owner, StrategicResource.Coal));
		}

		// A Settlers at work wears its job's letter, on the map and in the side panel's stack
		// under a Dirigible or a boat. A camp wore none, so a settler that had been told to camp
		// looked exactly like one still waiting for orders (the user, Nov 2026).
		[Fact]
		public void ASettlerBuildingACampWearsAC()
		{
			var (owner, unit) = ASettlerOnCoal(human: true);
			byte colour = Game.Instance.PlayerNumber(owner);
			Assert.Null(unit.JobLetter());

			Assert.True(unit.BuildCamp());

			Assert.Equal('C', unit.JobLetter());
			Assert.Same(CivOne.Graphics.Sprites.Unit.Letter(UnitType.Settlers, 'C', colour).Bitmap, unit.ToBitmap());
		}

		// ── the mouse-over ──────────────────────────────────────────────────

		// A human coal camp, and the cities to found around it: what the side panel says.
		private static (Game g, Player human, ITile coal) AHumanCoalCamp()
		{
			var (human, unit) = ASettlerOnCoal(human: true);
			Game g = Game.Instance;
			ITile coal = Map.Instance[unit.X, unit.Y];
			g.ResourceCamps[(coal.X, coal.Y)] = g.PlayerNumber(human);
			return (g, human, coal);
		}

		// What, whose, and where its shields go: the nearer of two cities, neither working it.
		[Fact]
		public void HoveringACampNamesItsOwnerAndTheCityItFeeds()
		{
			var (g, human, coal) = AHumanCoalCamp();
			City near = g.AddCity(human, 0, coal.X + 3, coal.Y)!;
			g.AddCity(human, 1, coal.X + 7, coal.Y);

			Assert.Equal(new[] { "Coal camp", human.TribeName, $"{CivOne.Graphics.IconGlyphs.Shield}{near.Name}" },
				CivOne.Screens.GamePlayPanels.SideBar.CampLines(coal.X, coal.Y));
			Assert.Empty(CivOne.Screens.GamePlayPanels.SideBar.CampLines(coal.X + 1, coal.Y));
		}

		// A city that WORKS the tile takes it, though another stands nearer: the panel and the
		// payout must agree, or the nearer city is paid twice over for the same hill.
		[Fact]
		public void ACityWorkingTheCampTileIsWhereItFeedsThoughAnotherIsNearer()
		{
			var (g, human, coal) = AHumanCoalCamp();
			City worker = g.AddCity(human, 0, coal.X + 2, coal.Y)!;
			worker.Size = 8;
			if (!worker.ResourceTiles.Contains(coal)) worker.SetResourceTile(coal);
			Assert.Contains(coal, worker.ResourceTiles);
			City nearer = g.AddCity(human, 1, coal.X - 1, coal.Y)!;
			Assert.Contains(coal, worker.ResourceTiles);

			Assert.Equal($"{CivOne.Graphics.IconGlyphs.Shield}{worker.Name}",
				CivOne.Screens.GamePlayPanels.SideBar.CampLines(coal.X, coal.Y)[2]);
			Assert.Equal(0, g.CampShields(nearer));
		}

		// ── a fallen civilization's camps ───────────────────────────────────

		private static void TurnRoll(Game g) =>
			typeof(Game).GetMethod("ProcessResourceCamps", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.Invoke(g, null);

		// A rival with no cities and no units: fallen.
		private static Player AFallenRival(Game g)
		{
			Player rival = g.Players.First(x => x is not null && g.PlayerNumber(x) != 0 && x != g.HumanPlayer);
			foreach (IUnit u in g.GetUnits().Where(u => u.Owner == g.PlayerNumber(rival)).ToArray()) g.DisbandUnit(u);
			Assert.True(rival.IsDestroyed(), "fixture: the rival still stands");
			return rival;
		}

		// Its camp comes free at the turn roll, and a Settlers may build there again. A living
		// civilization's camp beside it is untouched.
		[Fact]
		public void AFallenCivilizationsCampComesFree()
		{
			var (human, unit) = ASettlerOnCoal(human: true);
			Game g = Game.Instance;
			ITile coal = Map.Instance[unit.X, unit.Y];
			g.DisbandUnit(unit);
			Player rival = AFallenRival(g);
			Assert.False(human.IsDestroyed(), "fixture: the human fell too");
			// The human's camp sits on another deposit: one on bare ground is struck regardless.
			ITile other = Enumerable.Range(20, 4).SelectMany(y => Enumerable.Range(25, 15).Select(x => Map.Instance[x, y]))
				.First(t => t != coal && Game.ResourceAt(t) != StrategicResource.None);
			g.ResourceCamps[(coal.X, coal.Y)] = g.PlayerNumber(rival);
			g.ResourceCamps[(other.X, other.Y)] = g.PlayerNumber(human);

			TurnRoll(g);

			Assert.False(g.ResourceCamps.ContainsKey((coal.X, coal.Y)));
			Assert.True(Settlers.CanCampOn(coal));
			Assert.Equal(g.PlayerNumber(human), g.ResourceCamps[(other.X, other.Y)]);
		}

		// One of ours standing on it at the roll seizes it, as from anybody.
		[Fact]
		public void AUnitOnAFallenCivilizationsCampTakesIt()
		{
			var (human, unit) = ASettlerOnCoal(human: true);
			Game g = Game.Instance;
			g.ResourceCamps[(unit.X, unit.Y)] = g.PlayerNumber(AFallenRival(g));

			TurnRoll(g);

			Assert.Equal(g.PlayerNumber(human), g.ResourceCamps[(unit.X, unit.Y)]);
		}

		// The deposit goes (here the hill becomes grassland, as warming or a Settlers' work can
		// do), and the camp goes with it at the roll, though one of ours stands on it.
		[Fact]
		public void ACampWhoseDepositIsGoneIsStruck()
		{
			var (g, human, coal) = AHumanCoalCamp();
			Map.Instance.ChangeTileType(coal.X, coal.Y, Terrain.Grassland1);
			Assert.Equal(StrategicResource.None, Game.ResourceAt(Map.Instance[coal.X, coal.Y]));

			TurnRoll(g);

			Assert.False(g.ResourceCamps.ContainsKey((coal.X, coal.Y)));
		}

		// The same order given by the human player. This is the reported failure.
		[Fact]
		public void AHumansCampCompletesAfterThreeTurns()
		{
			var (owner, unit) = ASettlerOnCoal(human: true);

			Assert.True(unit.BuildCamp());
			for (int i = 0; i < 3; i++) unit.NewTurn();

			Assert.True(Game.Instance.ResourceCamps.ContainsKey((unit.X, unit.Y)));
			Assert.True(Game.Instance.HasResource(owner, StrategicResource.Coal));
		}

		// Once the camp exists the order must stop being offered. This was the reported
		// symptom, and it does NOT reproduce — the gate in MenuItems is correct, so a
		// still-offered order means the camp never landed, not that the menu is stale.
		[Fact]
		public void OnceACampExists_TheOrderIsNoLongerOffered()
		{
			var (_, unit) = ASettlerOnCoal(human: true);
			unit.BuildCamp();
			for (int i = 0; i < 3; i++) unit.NewTurn();

			Assert.True(Game.Instance.ResourceCamps.ContainsKey((unit.X, unit.Y)), "camp did not land");
			Assert.DoesNotContain(unit.MenuItems, o => o is not null && o.Text is not null && o.Text.Contains("Camp"));
		}

		// The camp's tile yield is shipped to the nearest owned city. A Hills special
		// is 2 shields, and until this change a remote camp produced nothing at all.
		[Fact]
		public void ACampShipsItsTileShieldsToTheNearestOwnedCity()
		{
			var (owner, unit) = ASettlerOnCoal(human: false);
			Game g = Game.Instance;
			owner.Explore(unit.X + 6, 30, range: 4);
			City near = g.AddCity(owner, 0, unit.X + 6, 30)!;

			int before = near.ShieldIncome;
			unit.BuildCamp();
			for (int i = 0; i < 3; i++) unit.NewTurn();
			foreach (City c in g.GetCities()) c.InvalidateCache();

			Assert.Equal(before + Map.Instance[unit.X, unit.Y].Shield, near.ShieldIncome);
		}

		// "Nearest" means nearest: a second, closer city takes the delivery instead.
		[Fact]
		public void ACloserCityTakesTheDeliveryInstead()
		{
			var (owner, unit) = ASettlerOnCoal(human: false);
			Game g = Game.Instance;
			owner.Explore(unit.X + 10, 30, range: 4);
			owner.Explore(unit.X + 2, 22, range: 4);
			City far   = g.AddCity(owner, 0, unit.X + 10, 30)!;
			City close = g.AddCity(owner, 1, unit.X + 2, 22)!;

			int farBefore = far.ShieldIncome, closeBefore = close.ShieldIncome;
			unit.BuildCamp();
			for (int i = 0; i < 3; i++) unit.NewTurn();
			foreach (City c in g.GetCities()) c.InvalidateCache();

			Assert.Equal(farBefore, far.ShieldIncome);
			Assert.Equal(closeBefore + Map.Instance[unit.X, unit.Y].Shield, close.ShieldIncome);
		}

		// A rival's camp must not pay into our cities.
		[Fact]
		public void ARivalsCampPaysNothingToUs()
		{
			var (mine, unit) = ASettlerOnCoal(human: false);
			Game g = Game.Instance;
			Player theirs = g.Players.First(p => p is not null && g.PlayerNumber(p) != 0
			                                  && p != g.HumanPlayer && p != mine);
			theirs.Explore(unit.X + 3, 22, range: 4);
			City ours = g.AddCity(theirs, 0, unit.X + 3, 22)!;

			int before = ours.ShieldIncome;
			unit.BuildCamp();                       // owned by `mine`, who has no cities
			for (int i = 0; i < 3; i++) unit.NewTurn();
			foreach (City c in g.GetCities()) c.InvalidateCache();

			Assert.Equal(before, ours.ShieldIncome);
		}
	}
}
