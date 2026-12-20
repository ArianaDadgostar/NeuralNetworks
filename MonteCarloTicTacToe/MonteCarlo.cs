using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using System.Xml;

namespace MonteCarloTicTacToe;

public class MonteCarloNode
{
    private double C = 1.5;
    public Square move;
    public bool isTerminal;
    public CellState state;


    public int value;
    public int simCount;
    public List<double> UCTVals; 
    public List<MonteCarloNode> children;

    private static readonly int[][] Lines = new int[][]
    {
        new[] {0,1,2}, new[] {3,4,5}, new[] {6,7,8}, // rows
        new[] {0,3,6}, new[] {1,4,7}, new[] {2,5,8}, // columns
        new[] {0,4,8}, new[] {2,4,6}                 // diagonals
    };

    public MonteCarloNode(int x, int y,
                          bool isTerminal, 
                          CellState state, 
                          int value)
    {
        move = new Square(x, y, x/Dimensions.SquareSize, y/Dimensions.SquareSize, Dimensions.SquareSize);

        this.isTerminal = isTerminal;
        this.state = state;
        this.value = value;
        simCount = 0;
        UCTVals = new List<double>();
    }

    public void AddPossibleMove(List<MonteCarloNode> possible, CellState current, Square[][] board, int x, int y, CellState state)
    {
        if(x >= board.Length || x < 0) return;
        else if(y >= board.Length || y < 0) return;
        else if(board[x][y].state == current) return;

        possible.Add(new MonteCarloNode(x, y, false, state, int.MaxValue));
    }

    public bool BoardIsFull(Square[][] board)
    {
        for(int x = 0; x < board.Length; x++)
        {
            for(int y = 0; y < board[x].Length; y++)
            {
                if(board[x][y].state == CellState.None) return false;
            }
        }
        return true;
    }

    public List<Square> PossibleMoves(MonteCarloNode node, Square[][] board)
    {
        List<Square> moves = new List<Square>();

        for(int x = 0; x < board.Length; x++)
        {
            for(int y = 0; y < board[x].Length; y++)
            {
                if(board[x][y].state != CellState.None) continue;

                moves.Add(board[x][y]);
            }
        }
        return moves;
    }

    public void CalculateUCTVals(bool isCross)
    {
        for(int i = 0; i < children.Count; i++)
        {
            UCTVals[i] = isCross ? double.NegativeInfinity : double.PositiveInfinity;
            if(children[i].simCount == 0) continue;
            
            UCTVals[i] = children[i].value/children[i].simCount;
            UCTVals[i] += C * Math.Pow(Math.Log(simCount) / children[i].simCount, 0.5);
        }
    }

    public int FindIndex(double UCTVal)
    {
        for(int i = 0; i < UCTVals.Count; i++)
        {
            if(UCTVals[i] == UCTVal) return i;
        }
        return -1;
    }

    public int TerminalStateStatus(MonteCarloNode node, Square[][] board) // FIX
    {
        //CROSS is the maximizing player, CIRCLE is the minimizing player

        CellState a, b, c;

        foreach(int[] set in Lines)
        {
            Func<int, CellState> findState = index => board[set[index]/3][set[index] - set[index]/3 *3].state;
            a = findState(0);
            b = findState(1);
            c = findState(2);

            if(a == b && b == c && a != CellState.None) break;

            if(set == Lines[^1] && !BoardIsFull(board)) return -2;
            else if(set == Lines[^1])
            {
                return 0;
            }
        }

        int value = (node.state == CellState.Cross) ? 1 : -1;
        return value;
    }

    public void AssessMove(MonteCarloNode node, Square[][] board) // FIX
    {
        board[node.move.a][node.move.b].state = node.state;
    }
}

public class MonteCarloTree
{
    public MonteCarloNode head;
    public MonteCarloNode current;
    public bool isMaximizer; // AKA is CROSS

    public MonteCarloTree(CellState initial)
    {
        head = new MonteCarloNode(-1, -1, false, initial, 0);
        current = head;
        isMaximizer = initial == CellState.Cross;
    }

    public int SelectNode(MonteCarloNode node, Square[][] board, bool isCross)
    {
        int status = node.TerminalStateStatus(node, board);
        node.simCount++;
        node.isTerminal = status != -2;

        if(node.isTerminal) return status;

        int value;
        if(node.UCTVals is not null && node.UCTVals.Count > 0)
        {
            node.CalculateUCTVals(isCross);
            int index = isCross ? node.FindIndex(node.UCTVals.Min()) : node.FindIndex(node.UCTVals.Max());
            MonteCarloNode newNode = node.children[index];

            (int newX, int newY) = (newNode.move.a, newNode.move.b);

            board[newX][newY].state = !isCross ? CellState.Cross : CellState.Circle;

            value = SelectNode(newNode, board, !isCross);

            board[newX][newY].state = CellState.None;
            node.value = newNode.value += value;

            return value;
        }

        int result = ExpandNode(node, board, isCross);
        node.value += result;
        //board[node.move.a][node.move.b].state = CellState.None;

        return result;
    }

    public Square[][] DefineNewBoard(Square[][] oldBoard)
    {
        Square[][] newBoard = new Square[oldBoard.Length][];
        for(int i = 0; i < newBoard.Length; i++)
        {
            newBoard[i] = new Square[oldBoard[i].Length];
            for(int j = 0; j < newBoard[i].Length; j++)
            {
                newBoard[i][j] = new Square(oldBoard[i][j].pos.x, 
                                     oldBoard[i][j].pos.y, 
                                     oldBoard[i][j].a, 
                                     oldBoard[i][j].b, 
                                     oldBoard[i][j].side,
                                     oldBoard[i][j].state);
            }
        }
        return newBoard;
    }

    public int ExpandNode(MonteCarloNode node, Square[][] board, bool isCross)
    {
        node.children = new List<MonteCarloNode>();
        node.UCTVals = new List<double>();

        List<Square> possible = node.PossibleMoves(node, board);

        for(int i = 0; i < possible.Count; i++)
        {
            CellState state = !isCross ? CellState.Cross : CellState.Circle;
            // if(node == head) 
            // {
            //     state = isCross ? CellState.Cross : CellState.Circle;
            // }

            node.children.Add(new MonteCarloNode(possible[i].pos.x, possible[i].pos.y, false, state, 0));
            node.UCTVals.Add(isCross ? double.NegativeInfinity : double.PositiveInfinity);
        }
        double targetVal = isCross ? node.UCTVals.Min() : node.UCTVals.Max();
        node = node.children[node.FindIndex(targetVal)];
        var newBoard = DefineNewBoard(board);
        newBoard[node.move.a][node.move.b].state = !isCross ? CellState.Cross : CellState.Circle;

        int result = SimulateAndBackProp(node, newBoard, !isCross, 0);
        node.value += result;
        node.simCount++;

        return node.value;
    }

    public int SimulateAndBackProp(MonteCarloNode node, Square[][] board, bool isCross, int runCount)
    {
        int status = node.TerminalStateStatus(node, board);
        node.isTerminal = status != -2;

        if(node.isTerminal || runCount >= 30) return status;

        List<Square> possible = node.PossibleMoves(node, board);

        Random random = new();
        int index = random.Next(possible.Count);

        int newX = possible[index].a;
        int newY = possible[index].b;

        board[newX][newY].state = !isCross ? CellState.Cross : CellState.Circle; //hereeeeeeeeeeee
        MonteCarloNode nextMove = new MonteCarloNode(newX, newY, false, board[newX][newY].state, 0);

        int value = SimulateAndBackProp(nextMove, board, !isCross, runCount + 1);
        board[newX][newY].state = CellState.None;

        if(node.UCTVals is null) return value;
        
        node.value += value;

        return value;
    }
    
    public void DefineChildren(Square[][] board, bool isCross)
    {
        for(int i = 0; i < board.Length; i++)
            {
                for(int j = 0; j < board[i].Length; j++)
                {
                    if(board[i][j].state != CellState.None) continue;

                    CellState state = isCross ? CellState.Cross : CellState.Circle;
                    current.children.Add(new MonteCarloNode(i * Dimensions.SquareSize, 
                                                            j * Dimensions.SquareSize, 
                                                            false, state, 0));
                }
            }
    }
    
    public Square[][] DefineNextMoveTesting(Square[][] board, Square newMove, bool isCross)
    {
        if(current == null) return board;
        current.children ??= new List<MonteCarloNode>();

        if(current.children.Count == 0)
        {
            DefineChildren(board, isCross);
        }

        foreach(MonteCarloNode child in current.children)
        {
            if(newMove.pos != child.move.pos) continue;

            current = child;
            break;
        }

        board[current.move.a][current.move.b].state = isCross ? CellState.Cross : CellState.Circle;

        return board;
    }

    public Square[][] DefineNextMove(Square[][] board, Square newMove)
    {
        if(current == null) return board;
        current.children ??= new List<MonteCarloNode>();

        if(current.children.Count == 0)
        {
            DefineChildren(board, !isMaximizer);
        }

        MonteCarloNode previousNode = current;

        foreach(MonteCarloNode child in current.children)
        {
            if(newMove.pos != child.move.pos) continue;
            
            board[child.move.a][child.move.b].state = isMaximizer ? CellState.Circle : CellState.Cross; // oppsite bc player move
            current = child;
            break;
        }

        if(current == previousNode || current.isTerminal) return board;
        
        Square[][] boardCopy = DefineNewBoard(board);
        int runCount = 0;
        while(current.UCTVals.Count == 0 || current.UCTVals.Max() == double.PositiveInfinity || runCount < 15)
        {
            int result = SelectNode(current, boardCopy, !isMaximizer); // makes nodes based on "possible moves"
            runCount++; // bc don't set move in board beforehand causes problems 12/12
        }
        if(current.isTerminal) return board;

        double idealValue = isMaximizer ? current.UCTVals.Max() : current.UCTVals.Min();
        MonteCarloNode chosen = current.children[current.FindIndex(idealValue)];
        chosen.AssessMove(chosen, board);

        current = chosen;

        return board;
    }
}