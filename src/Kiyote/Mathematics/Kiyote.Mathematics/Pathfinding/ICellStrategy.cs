namespace Kiyote.Mathematics.Pathfinding;

public interface ICellStrategy<TCell, TResult> {

	TResult Evaluate(
		GridCell<TCell> cell
	);

}
