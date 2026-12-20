using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace MonteCarloTicTacToe;

/*
    CROSS is MAXIMIZER
    CIRCLE goes FIRST
*/

public class TicTacToe : Game
{
    #region Definitions
    private GraphicsDeviceManager _graphics;
    private SpriteBatch spriteBatch;

    private Texture2D line;
    private Texture2D cross;
    private Texture2D circle;

    private Texture2D shape;
    private Color color;

    public bool isCross;

    Square[][] board;

    MonteCarloTree tree;

    #endregion

    public TicTacToe()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    public void InitialIterations()
    {
        int iterations = 0;
        while(tree.head.UCTVals.Count == 0 || tree.head.UCTVals.Min() == double.NegativeInfinity || iterations < 100)
        {
            tree.SelectNode(tree.head, board, tree.head.state == CellState.Cross);
            iterations++;
        }
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here

        _graphics.PreferredBackBufferWidth = Dimensions.WindowWidth; // Set your desired width
        _graphics.PreferredBackBufferHeight = Dimensions.WindowHeight; // Set your desired height
        _graphics.ApplyChanges();

        isCross = false;

        DefineTextures();
        DefineBoard();
        tree = new(CellState.Cross); // BECAUSE CHILDREN ARE CIRCLE & FIRST MOVE

        InitialIterations(); // SOMEHOW PRESETS SQUARE VALUES?

        //board = SetBoard(board);

        base.Initialize();
    }

    #region GraphicDefinitions

    void DefineTextures()
    {
        line = new Texture2D(GraphicsDevice, 1, 1);
        line.SetData(new Color[] { Color.White });

        cross = new Texture2D(GraphicsDevice, 1, 1);
        cross.SetData(new Color[] { Color.Red });

        circle = new Texture2D(GraphicsDevice, 1, 1);
        circle.SetData(new Color[] { Color.Green });
    }


    void DefineBoard()
    {
        board = new Square[3][];
        for(int i = 0; i < board.Length; i ++)
        {
            board[i] = new Square[3];
            for(int j = 0; j < board[i].Length; j ++)
            {
                board[i][j] = new Square(i * Dimensions.SquareSize, 
                                         j * Dimensions.SquareSize,
                                         i, j,
                                         Dimensions.SquareSize);
            }
        }
    }

    #endregion 

    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);

        // TODO: use this.Content to load your game content here
    }

    public Square SquareSelected(CellState state)
    {
        MouseState mouseState = Mouse.GetState();
        if(mouseState.LeftButton != ButtonState.Pressed) return null;

        foreach(Square[] row in board)
        {
            foreach(Square cell in row)
            {
                if(!cell.IsWithinBounds(mouseState.Position.X, mouseState.Position.Y)) continue;
                if(cell == null || cell.state != CellState.None) return null;

                //cell.state = state;

                return cell;
            }
        }

        return null;
    }

    public Square[][] SetBoard(Square[][] board)
    {
        //board = tree.DefineNextMoveTesting(board, board[1][0], false);
        //board = tree.DefineNextMoveTesting(board, board[2][0], true);
        board = tree.DefineNextMoveTesting(board, board[0][1], false);
        board = tree.DefineNextMoveTesting(board, board[1][2], true);
        board = tree.DefineNextMoveTesting(board, board[1][1], false);
        board = tree.DefineNextMoveTesting(board, board[2][2], true);
        return board;
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        // TODO: Add your update logic here

        if(tree.current.isTerminal) return;

        if(Mouse.GetState().LeftButton != ButtonState.Pressed || isCross) return; // CHANGE TO ALLOW USER TO PLAY AS CROSS OR CIRCLE 

        CellState state = isCross ? CellState.Cross : CellState.Circle;
        Square chosen = SquareSelected(state);
        if(chosen == null) return;

        isCross = !isCross;

        board = tree.DefineNextMove(board, chosen);
        isCross = !isCross;
        
        base.Update(gameTime);
    }

    public void DrawTicTacToeBoard()
    {
        spriteBatch.Draw(line, new Rectangle(Dimensions.SquareSize, 
                                             0, 
                                             Dimensions.width, 
                                             Dimensions.SquareSize * Dimensions.SquaresPerSide), Color.White);
        spriteBatch.Draw(line, new Rectangle(Dimensions.SquareSize * Dimensions.SquaresPerSide - Dimensions.SquareSize, 
                                             0, 
                                             Dimensions.width, 
                                             Dimensions.SquareSize * Dimensions.SquaresPerSide), Color.White);
        spriteBatch.Draw(line, new Rectangle(0, 
                                             Dimensions.SquareSize, 
                                             Dimensions.SquareSize * Dimensions.SquaresPerSide, 
                                             Dimensions.width), Color.White);
        spriteBatch.Draw(line, new Rectangle(0, 
                                             Dimensions.SquareSize * Dimensions.SquaresPerSide - Dimensions.SquareSize, 
                                             Dimensions.SquareSize * Dimensions.SquaresPerSide, 
                                             Dimensions.width), Color.White);

        foreach(Square[] row in board)
        {
            foreach(Square cell in row)
            {
                if(cell.state == CellState.None) continue;

                shape = (cell.state == CellState.Cross) ? cross : circle;
                color = (cell.state == CellState.Cross) ? Color.Red : Color.Green;

                spriteBatch.Draw(shape, new Rectangle(cell.pos.x + Dimensions.SquareSize / 2, 
                                                      cell.pos.y + Dimensions.SquareSize / 2, 10, 10), color);
            }
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.BlueViolet);
        spriteBatch.Begin();

        DrawTicTacToeBoard();

        base.Draw(gameTime);
        spriteBatch.End();
    }
}
