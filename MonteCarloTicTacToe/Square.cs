using System;
using Microsoft.VisualBasic;

namespace MonteCarloTicTacToe;

public enum CellState
{
    Cross,
    Circle,
    None
};

public class Position { 
    public int x, y; 
    public Position(int x, int y) => (this.x, this.y) = (x, y); 
    public static bool operator ==(Position a, Position b) => a.x == b.x && a.y == b.y;
    public static bool operator !=(Position a, Position b) => !(a == b);
}

public class Square
{
    public Position pos;
    public int a, b;
    public int side;
    public CellState state;

    public Square(int x, int y, int a, int b, int side, CellState state = CellState.None)
    {
        pos = new Position(x, y);
        (this.a, this.b) = (a, b);
        this.side = side;
        this.state = state;
    }

    public bool IsWithinBounds(int userX, int userY)
    {
        if(userX >= pos.x + side || userX < pos.x) return false;

        if(userY >= pos.y + side || userY < pos.y) return false;

        return true;
    }
}