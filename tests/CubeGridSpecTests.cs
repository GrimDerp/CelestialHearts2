using CelestialHearts2.Systems.MarchingHex;
using Xunit;

namespace CelestialHearts2.Tests
{
	public sealed class CubeGridSpecTests
	{
		[Fact]
		public void FillBox_And_RotateLayerY90_WorkWithinBounds_WithoutExceptions()
		{
			var spec = new CubeGridSpec(1.0f);
			spec.FillBox(8, 0, 8, 23, 15, 23, 9);
			Assert.Equal(9, spec.Get(8, 0, 8));
			Assert.Equal(0, spec.Get(0, 0, 0));

			// Place asymmetric marker on layer 16 and rotate CW 90 degrees.
			spec.Set(5, 16, 2, 42);
			spec.RotateLayerY90(16, clockwise: true);
			Assert.Equal(0, spec.Get(5, 16, 2));
			Assert.Equal(42, spec.Get(CubeGridSpec.SizeZ - 1 - 2, 16, 5));

			// Out-of-bounds access returns 0 safely instead of throwing.
			Assert.Equal(0, spec.Get(-1, 0, 0));
			Assert.Equal(0, spec.Get(0, 999, 0));
			spec.RotateLayerY90(-1);
			spec.RotateLayerY90(999);
		}
	}
}
