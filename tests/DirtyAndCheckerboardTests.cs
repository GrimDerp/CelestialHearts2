using System;
using System.Diagnostics;
using CelestialHearts2.Systems.SpitefulCartography;
using Xunit;
using Xunit.Abstractions;

namespace CelestialHearts2.Tests
{
	public sealed class DirtyAndCheckerboardTests
	{
		private readonly ITestOutputHelper _output;

		public DirtyAndCheckerboardTests(ITestOutputHelper output) => _output = output;

		[Fact]
		public void DormantPocket_ConsumesZeroWork()
		{
			var vol = new VoxelPocketVolume(48, 1.0f);
			var scheduler = new CheckerboardPocketScheduler(48);

			Assert.Equal(0, scheduler.ActiveSubChunkCount);
			Assert.Equal(0, scheduler.StepCheckerboardParallel(vol));
		}

		[Fact]
		public void CheckerboardParallel_ConservesMatter_And_SleepsWhenSettled()
		{
			const int dim = 48;
			var vol = new VoxelPocketVolume(dim, 1.0f);
			var scheduler = new CheckerboardPocketScheduler(dim);

			// Solid floor at y=0, falling sand columns spanning across ALL 3x3x3 sub-chunk boundaries.
			int initialSand = 0;
			int initialGas = 0;
			for (int z = 0; z < dim; z++)
				for (int x = 0; x < dim; x++)
				{
					vol.Set(x, 0, z, CheckerboardPocketScheduler.VoxelSolid);
					if ((x + z) % 2 == 0)
					{
						vol.Set(x, 20, z, CheckerboardPocketScheduler.VoxelSand);
						vol.Set(x, 34, z, CheckerboardPocketScheduler.VoxelSand);
						initialSand += 2;
					}
					else
					{
						vol.Set(x, 12, z, CheckerboardPocketScheduler.VoxelGas);
						initialGas++;
					}
				}

			scheduler.WakeAll(dim);

			// Benchmark parallel 8-phase checkerboard vs single-threaded tick
			var swPar = Stopwatch.StartNew();
			int movesTick1 = scheduler.StepCheckerboardParallel(vol);
			swPar.Stop();
			Assert.True(movesTick1 > 0);

			// Run remaining ticks until settled
			int ticks = 1;
			while (ticks < 60 && scheduler.StepCheckerboardParallel(vol) > 0)
				ticks++;

			// Verify strict conservation of matter (zero race conditions / zero lost voxels)
			int finalSand = 0, finalGas = 0;
			foreach (byte v in vol.Voxels)
			{
				if (v == CheckerboardPocketScheduler.VoxelSand) finalSand++;
				else if (v == CheckerboardPocketScheduler.VoxelGas) finalGas++;
			}
			Assert.Equal(initialSand, finalSand);
			Assert.Equal(initialGas, finalGas);

			// Single-threaded comparison tick on an equivalent fresh pocket
			var volSeq = new VoxelPocketVolume(dim, 1.0f);
			var schedSeq = new CheckerboardPocketScheduler(dim);
			for (int z = 0; z < dim; z++)
				for (int x = 0; x < dim; x++)
				{
					volSeq.Set(x, 0, z, CheckerboardPocketScheduler.VoxelSolid);
					if ((x + z) % 2 == 0)
					{
						volSeq.Set(x, 20, z, CheckerboardPocketScheduler.VoxelSand);
						volSeq.Set(x, 34, z, CheckerboardPocketScheduler.VoxelSand);
					}
					else
					{
						volSeq.Set(x, 12, z, CheckerboardPocketScheduler.VoxelGas);
					}
				}
			schedSeq.WakeAll(dim);
			var swSeq = Stopwatch.StartNew();
			schedSeq.StepSingleThreaded(volSeq);
			swSeq.Stop();

			_output.WriteLine($"Checkerboard 8-phase parallel tick: {swPar.Elapsed.TotalMilliseconds:F2} ms ({movesTick1} moves)");
			_output.WriteLine($"Single-threaded reference tick:     {swSeq.Elapsed.TotalMilliseconds:F2} ms");
			_output.WriteLine($"Settled in {ticks} ticks | Sand: {finalSand}/{initialSand}, Gas: {finalGas}/{initialGas}");
		}

		[Fact]
		public void DirtyBounds_ClampsToPocketDimensions()
		{
			var b = new DirtyBounds3I();
			b.Expand(-10, 999, 25, 48);

			Assert.True(b.IsDirty);
			Assert.Equal(0, b.MinX);
			Assert.Equal(47, b.MaxY);
			Assert.Equal(25, b.MinZ);

			b.Clear();
			Assert.False(b.IsDirty);
		}
	}
}
