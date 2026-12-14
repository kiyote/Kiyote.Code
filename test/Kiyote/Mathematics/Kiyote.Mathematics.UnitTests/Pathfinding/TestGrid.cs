using System.Diagnostics.CodeAnalysis;
using Kiyote.Geometry.Topology;

namespace Kiyote.Mathematics.Pathfinding.UnitTests;

[ExcludeFromCodeCoverage]
internal static class TestGrid {

	public static IGridSource<char> FromRows( params string[] rows ) {
		int height = rows.Length;
		int width = rows[0].Length;
		DenseGridSource<char> grid = new( width, height );
		for( int row = 0; row < height; row++ ) {
			for( int column = 0; column < width; column++ ) {
				char cell = rows[row][column];
				if( cell != ' ' ) {
					_ = grid.TrySetCell( column, row, cell );
				}
			}
		}
		return grid;
	}

}
