using Kiyote.Geometry.Topology;

namespace Kiyote.Mathematics.Pathfinding;

/// <summary>Finds paths in source-local coordinates. Unoccupied cells are always impassable.</summary>
/// <remarks>The source must remain unchanged during a search.</remarks>
public interface IPathfinder {

	bool TryFindPath<T, TPassability, TCost>(
		IGridSource<T> grid,
		int startColumn,
		int startRow,
		int endColumn,
		int endRow,
		TPassability isPassable,
		TCost cost,
		out IReadOnlyList<GridCell<T>> path
	)
		where TPassability : ICellStrategy<T, bool>
		where TCost : ICellsStrategy<T, double>;

	bool TryVisitPath<T, TPassability, TCost>(
		IGridSource<T> grid,
		int startColumn,
		int startRow,
		int endColumn,
		int endRow,
		TPassability isPassable,
		TCost cost,
		Func<GridCell<T>, bool> visitor
	)
		where TPassability : ICellStrategy<T, bool>
		where TCost : ICellsStrategy<T, double>;

}
