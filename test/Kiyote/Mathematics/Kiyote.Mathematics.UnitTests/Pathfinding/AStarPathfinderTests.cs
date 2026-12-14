using System.Diagnostics.CodeAnalysis;
using Kiyote.Geometry.Topology;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kiyote.Mathematics.Pathfinding.UnitTests;

[TestFixture]
[ExcludeFromCodeCoverage]
internal sealed class AStarPathfinderTests {

	private IPathfinder _pathfinder;

	[SetUp]
	public void SetUp() {
		_pathfinder = new AStarPathfinder( NullLogger<AStarPathfinder>.Instance );
	}

	[Test]
	public void TryFindPath_NullGrid_Throws() {
		Assert.That(
			() => _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
				null!,
				0,
				0,
				0,
				0,
				default,
				default,
				out _
			),
			Throws.ArgumentNullException
		);
	}

	[Test]
	public void TryFindPath_StartOutOfBounds_ReturnsFalse() {
		IGridSource<char> grid = TestGrid.FromRows( "..." );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			-1,
			0,
			2,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_EndOutOfBounds_ReturnsFalse() {
		IGridSource<char> grid = TestGrid.FromRows( "..." );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			3,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_StartNotPassable_ReturnsFalse() {
		IGridSource<char> grid = TestGrid.FromRows( "#.." );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			2,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_EndNotPassable_ReturnsFalse() {
		IGridSource<char> grid = TestGrid.FromRows( "..#" );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			2,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_StartEqualsEnd_ReturnsSingleStep() {
		IGridSource<char> grid = TestGrid.FromRows( "..." );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			1,
			0,
			1,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.True );
		Assert.That( path, Is.EqualTo( [new GridCell<char>( 1, 0, '.' )] ) );
	}

	[Test]
	public void TryFindPath_OpenStraightLine_ReturnsShortestPath() {
		IGridSource<char> grid = TestGrid.FromRows( "....." );

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			4,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.True );
		Assert.That(
			path,
			Is.EqualTo(
				[
					new GridCell<char>( 0, 0, '.' ),
					new GridCell<char>( 1, 0, '.' ),
					new GridCell<char>( 2, 0, '.' ),
					new GridCell<char>( 3, 0, '.' ),
					new GridCell<char>( 4, 0, '.' ),
				]
			)
		);
	}

	[Test]
	public void TryFindPath_DiagonalOpen_UsesDiagonalMove() {
		IGridSource<char> grid = TestGrid.FromRows(
			"..",
			".."
		);

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			1,
			1,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.True );
		Assert.That(
			path,
			Is.EqualTo(
				[
					new GridCell<char>( 0, 0, '.' ),
					new GridCell<char>( 1, 1, '.' ),
				]
			)
		);
	}

	[Test]
	public void TryFindPath_DiagonalWithOneOrthogonalOpen_AllowsDiagonalMove() {
		IGridSource<char> grid = TestGrid.FromRows(
			"..",
			"#."
		);

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			1,
			1,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.True );
		Assert.That(
			path,
			Is.EqualTo(
				[
					new GridCell<char>( 0, 0, '.' ),
					new GridCell<char>( 1, 1, '.' ),
				]
			)
		);
	}

	[Test]
	public void TryFindPath_DiagonalWithBothOrthogonalsBlocked_DoesNotCutCorner() {
		IGridSource<char> grid = TestGrid.FromRows(
			".#",
			"#."
		);

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			1,
			1,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_NoRoute_ReturnsFalse() {
		IGridSource<char> grid = TestGrid.FromRows(
			".#.",
			".#.",
			".#."
		);

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			2,
			0,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[Test]
	public void TryFindPath_HigherCostCell_PathAvoidsSlowCell() {
		IGridSource<char> grid = TestGrid.FromRows(
			"...",
			".S.",
			"..."
		);

		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, AvoidSlowCellCostStrategy>(
			grid,
			0,
			0,
			2,
			2,
			default,
			default,
			out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.True );
		Assert.That( path, Has.None.Matches<GridCell<char>>( step => step.Cell == 'S' ) );
	}

	[Test]
	public void TryVisitPath_NullVisitor_Throws() {
		IGridSource<char> grid = TestGrid.FromRows( "..." );

		Assert.That(
			() => _pathfinder.TryVisitPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
				grid,
				0,
				0,
				2,
				0,
				default,
				default,
				null!
			),
			Throws.ArgumentNullException
		);
	}

	[Test]
	public void TryVisitPath_ValidPath_VisitsEachStepInOrder() {
		IGridSource<char> grid = TestGrid.FromRows( "..." );
		List<GridCell<char>> visited = [];

		bool result = _pathfinder.TryVisitPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			2,
			0,
			default,
			default,
			step => {
				visited.Add( step );
				return true;
			}
		);

		Assert.That( result, Is.True );
		Assert.That(
			visited,
			Is.EqualTo(
				[
					new GridCell<char>( 0, 0, '.' ),
					new GridCell<char>( 1, 0, '.' ),
					new GridCell<char>( 2, 0, '.' ),
				]
			)
		);
	}

	[TestCase( " ..", 0, 2 )]
	[TestCase( ".. ", 0, 2 )]
	[TestCase( ". .", 0, 2 )]
	[TestCase( " .", 0, 0 )]
	public void TryFindPath_MissingRequiredCell_ReturnsFalse( string row, int start, int end ) {
		bool result = _pathfinder.TryFindPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			TestGrid.FromRows( row ), start, 0, end, 0, default, default, out IReadOnlyList<GridCell<char>> path
		);

		Assert.That( result, Is.False );
		Assert.That( path, Is.Empty );
	}

	[TestCase( ". ", " .", false )]
	[TestCase( "..", " .", true )]
	public void TryVisitPath_DiagonalWithMissingSideCells_RequiresOneOpenSide( string firstRow, string secondRow, bool expected ) {
		List<GridCell<char>> visited = [];
		bool result = _pathfinder.TryVisitPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			TestGrid.FromRows( firstRow, secondRow ), 0, 0, 1, 1, default, default,
			step => {
				visited.Add( step );
				return true;
			}
		);

		Assert.That( result, Is.EqualTo( expected ) );
		IReadOnlyList<GridCell<char>> expectedSteps = expected
			? [new GridCell<char>( 0, 0, '.' ), new GridCell<char>( 1, 1, '.' )]
			: [];
		Assert.That( visited, Is.EqualTo( expectedSteps ) );
	}

	[Test]
	public void TryVisitPath_NoRoute_VisitorNotInvoked() {
		IGridSource<char> grid = TestGrid.FromRows(
			".#.",
			".#.",
			".#."
		);
		List<GridCell<char>> visited = [];

		bool result = _pathfinder.TryVisitPath<char, NotWallPassabilityStrategy, UniformCostStrategy>(
			grid,
			0,
			0,
			2,
			0,
			default,
			default,
			step => {
				visited.Add( step );
				return true;
			}
		);

		Assert.That( result, Is.False );
		Assert.That( visited, Is.Empty );
	}

}
