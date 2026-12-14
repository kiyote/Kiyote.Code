namespace Kiyote.Mathematics.Pathfinding;

public interface ICellsStrategy<TCell, TResult> {

	TResult Evaluate(
		GridCell<TCell> source,
		GridCell<TCell> destination
	);

}
