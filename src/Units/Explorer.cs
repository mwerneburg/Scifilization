// CivOne
//
// To the extent possible under law, the person who associated CC0 with
// CivOne has waived all copyright and related or neighboring rights
// to CivOne.
//
// You should have received a copy of the CC0 legalcode along with this
// work. If not, see <http://creativecommons.org/publicdomain/zero/1.0/>.

using System;
using System.Collections.Generic;
using System.Drawing;
using CivOne.Advances;
using CivOne.Enums;
using CivOne.Tiles;
using CivOne.UserInterface;

namespace CivOne.Units
{
	internal class Explorer : BaseUnitLand
	{
		public bool AutoExplore { get; private set; }

		public override bool Busy
		{
			get => base.Busy;
			set
			{
				base.Busy = value;
				AutoExplore = false;
			}
		}

		// Which way it has been going, the latest steps weighing most (AI.Onward).
		internal (double X, double Y) Heading { get; private set; }

		// The AI's own search, less its taste for huts: the best ground close by, else the nearest
		// unseen land it can walk to. This had a copy of its own, which would pick land across
		// water and gave up once the 8 tiles around it were charted.
		private void SetCourse()
		{
			AI ai = AI.Instance(Player);
			ITile? dest = ai.BestExploreTile(this, huts: false);
			if (dest is null || Common.GotoStep(this, dest.X, dest.Y) is null) dest = ai.NearestFog(this);
			if (dest is not null)
				Goto = new Point(dest.X, dest.Y);
			else
				AutoExplore = false;
		}

		public override void NewTurn()
		{
			base.NewTurn();
			if (AutoExplore && Goto.IsEmpty) SetCourse();
		}

		protected override void MovementDone(ITile previousTile)
		{
			base.MovementDone(previousTile);
			int dx = X - previousTile.X;
			if (Math.Abs(dx) > 1) dx = -Math.Sign(dx);   // round the date line
			Heading = (Heading.X / 2 + dx, Heading.Y / 2 + Y - previousTile.Y);
			if (AutoExplore && Goto.IsEmpty && (MovesLeft > 0 || PartMoves > 0)) SetCourse();
		}

		private MenuItem<int> MenuAutoExplore() => MenuItem<int>
			.Create("Auto Explore")
			.SetShortcut("e")
			.OnSelect((s, a) =>
			{
				AutoExplore = true;
				SetCourse();
			});

		public override IEnumerable<MenuItem<int>> MenuItems
		{
			get
			{
				yield return MenuNoOrders();
				yield return MenuFortify();
				yield return MenuWait();
				yield return MenuSentry();
				yield return MenuGoTo();
				yield return MenuAutoExplore();
				if (Map[X, Y].Irrigation || Map[X, Y].Mine || Map[X, Y].Road || Map[X, Y].RailRoad)
					yield return MenuPillage();
				if (Map[X, Y].City is not null)
					yield return MenuHomeCity();
				var upgrade = MenuUpgrade();
				if (upgrade is not null)
				{
					yield return null!; // separator
					yield return upgrade;
				}
				yield return null!; // separator
				yield return MenuDisbandUnit();
			}
		}

		private static readonly string[] _page1 =
		{
			"The EXPLORER roams freely to chart",
			"the unknown.",
			"",
			"It ignores enemy ZONES OF CONTROL,",
			"slipping past armies that would",
			"halt other units, and cannot",
			"attack.",
		};

		private static readonly string[] _page2 =
		{
			"Send Explorers to lift the fog",
			"from distant lands, find HUTS,",
			"and scout an enemy before you",
			"march.",
			"",
			"Cheap, fast, and fearless — but",
			"defenceless if cornered.",
		};

		public override string[] GetPageText(byte pageNumber) => pageNumber == 1 ? _page1 : _page2;

		public Explorer() : base(2, 0, 1, 2)
		{
			Type = UnitType.Explorer;
			Name = "Explorer";
			RequiredTech = null;
			ObsoleteTech = new Combustion();
			SetIcon('C', 1, 0);
		}
	}
}
