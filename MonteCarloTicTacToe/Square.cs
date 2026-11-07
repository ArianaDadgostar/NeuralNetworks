namespace MonteCarloTicTacToe;

public enum CellState
{
    Cross,
    Circle,
    None
};

public class Square
{
    public int x;
    public int y;
    public int side;
    public CellState state;

    public Square(int x, int y, int side)
    {
        this.x = x;
        this.y = y;
        this.side = side;
        state = CellState.None;
    }

    public bool IsWithinBounds(int userX, int userY)
    {
        if(userX >= x + side || userX < x) return false;

        if(userY >= y + side || userY < y) return false;

        return true;
    }
}