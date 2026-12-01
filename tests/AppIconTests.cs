// CivOne tests
//
// The window icon is set from runtime/sdl/Resources/WindowIcon.gif at startup, and on macOS it
// replaces the Dock icon while the game runs. It was 16px, so the Dock showed a blur; it is now
// 128px, drawn by design/build_app_icon.py with the app's .icns and .ico (Dec 2026). GifFile
// gives up quietly on a file it cannot read, leaving the window with no icon, so this reads it
// the way the game does.

using System.IO;
using CivOne.Graphics;
using CivOne.Graphics.ImageFormats;

namespace CivOne.Tests
{
	public class AppIconTests
	{
		[Fact]
		public void TheWindowIconLoadsLargeWithTransparentCorners()
		{
			string path = Path.Combine(Sim.RepoRoot(), "runtime/sdl/Resources/WindowIcon.gif");
			using var gif = new GifFile(File.ReadAllBytes(path));
			IBitmap? icon = gif.GetBitmap();

			Assert.NotNull(icon);
			Assert.True(icon!.Bitmap.Width >= 128 && icon.Bitmap.Height >= 128, $"{icon.Bitmap.Width}x{icon.Bitmap.Height}");
			Assert.Equal(Colour.Transparent, icon.Palette[icon.Bitmap[0, 0]]);            // outside the rounded square
			Assert.NotEqual(Colour.Transparent, icon.Palette[icon.Bitmap[64, 64]]);       // the panel
		}

		[Fact]
		public void ThePackagedIconsExist()
		{
			Assert.True(File.Exists(Path.Combine(Sim.RepoRoot(), "resources/macos/CivOne.icns")));
			Assert.True(File.Exists(Path.Combine(Sim.RepoRoot(), "resources/windows/CivOne.ico")));
		}
	}
}
