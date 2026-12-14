namespace Kiyote.Mathematics.Pathfinding;

public readonly record struct GridCell<TCell>(
	int Column,
	int Row,
	TCell? Cell
);
