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
        move = new Square(x, y, Dimensions.SquareSize);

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

    public void CalculateUCTVals()
    {
        for(int i = 0; i < children.Count; i++)
        {
            UCTVals[i] = double.PositiveInfinity;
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

        if(PossibleMoves(node, board).Count == 0) return 0;

        CellState a, b, c;

        foreach(int[] set in Lines)
        {
            Func<int, CellState> findState = index => board[set[index]/3][set[index] - set[index]/3 *3].state;
            a = findState(0);
            b = findState(1);
            c = findState(2);

            if(a == b && b == c && a != CellState.None) break;

            if(set == Lines[^1]) return -2;
        }

        int value = (node.state == CellState.Cross) ? 1 : -1;
        return value;
    }

    public void AssessMove(MonteCarloNode node, Square[][] board) // FIX
    {
        board[node.move.x][node.move.y].state = node.state;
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
    }

    public int ExpandNode(MonteCarloNode node, Square[][] board, bool isCross)
    {
        node.children = new List<MonteCarloNode>();
        node.UCTVals = new List<double>();

        List<Square> possible = node.PossibleMoves(node, board);

        for(int i = 0; i < possible.Count; i++)
        {
            node.children.Add(new MonteCarloNode(possible[i].x, possible[i].y, false, possible[i].state, 0));
            node.UCTVals.Add(double.PositiveInfinity);
        }

        node = node.children[node.FindIndex(node.UCTVals.Max())];
        board[node.move.x][node.move.y].state = isCross ? CellState.Cross : CellState.Circle;

        return SimulateAndBackProp(node, board, isCross, 0);
    }

    public int SelectNode(MonteCarloNode node, Square[][] board, bool isCross)
    {
        int status = node.TerminalStateStatus(node, board);
        node.isTerminal = status != -2;

        if(node.isTerminal) return status;

        int value;
        if(node.UCTVals is not null && node.UCTVals.Count > 0)
        {
            node.CalculateUCTVals();
            node = node.children[node.FindIndex(node.UCTVals.Max())];
            node.simCount++;

            int newX = node.move.x / Dimensions.SquareSize;
            int newY = node.move.y / Dimensions.SquareSize;

            board[newX][newY].state = isCross ? CellState.Cross : CellState.Circle;

            value = SelectNode(node, board, !isCross);
            node.value += value;

            return value;
        }

        node.value += ExpandNode(node, board, !isCross);
        board[node.move.x][node.move.y].state = CellState.None;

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

        //X & Y below are positions on screen, not index 10/18
        int newX = possible[index].x / Dimensions.SquareSize;
        int newY = possible[index].y / Dimensions.SquareSize;

        board[newX][newY].state = isCross ? CellState.Cross : CellState.Circle;
        MonteCarloNode nextMove = new MonteCarloNode(newX, newY, false, board[newX][newY].state, 0);

        int value = SimulateAndBackProp(nextMove, board, !isCross, runCount + 1);
        board[newX][newY].state = CellState.None;

        if(node.UCTVals is null) return value;
        
        node.value += value;

        return value;
    }
    
    public Square[][] DefineNextMove(Square[][] board, Square newMove)
    {
        if(current == null) return board;
        current.children ??= new List<MonteCarloNode>();

        foreach(MonteCarloNode child in current.children)
        {
            if(newMove != child.move) continue;

            current = child;
            break;
        }

        if(current == null) return board;
        
        int runCount = 0;
        while(runCount < 5)
        {
            SelectNode(current, board, isMaximizer);
            runCount++;
        }

        MonteCarloNode chosen = current.children[current.FindIndex(current.UCTVals.Max())]; //UCTVals has no elements 10/24
        chosen.AssessMove(chosen, board);

        return board;
    }
}