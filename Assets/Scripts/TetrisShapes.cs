using System.Collections.Generic;

public static class TETRIS_SHAPES
{
    public static Dictionary<string, int[,]> Shapes = new Dictionary<string, int[,]>()
    {
        { "a", new int[,] {
            {1},
            {1},
            {1},
            {1}
        }},

        { "b", new int[,] {
            {1,1,1,1}
        }},

        { "c", new int[,] {
            {1,1},
            {1,1}
        }},

        { "d", new int[,] {
            {1,1,1},
            {0,1,0}
        }},

        { "e", new int[,] {
            {0,1,0},
            {1,1,1}
        }},

        { "f", new int[,] {
            {1,0},
            {1,1},
            {1,0}
        }},

        { "g", new int[,] {
            {0,1},
            {1,1},
            {0,1}
        }},

        { "h", new int[,] {
            {0,1,1},
            {1,1,0}
        }},

        { "i", new int[,] {
            {1,1,0},
            {0,1,1}
        }},

        { "j", new int[,] {
            {1,0},
            {1,1},
            {0,1}
        }},

        { "k", new int[,] {
            {0,1},
            {1,1},
            {1,0}
        }},

        { "l", new int[,] {
            {1,0},
            {1,0},
            {1,1}
        }},

        { "m", new int[,] {
            {0,1},
            {0,1},
            {1,1}
        }},

        { "n", new int[,] {
            {1,1},
            {1,0},
            {1,0}
        }},

        { "o", new int[,] {
            {1,1},
            {0,1},
            {0,1}
        }},

        { "p", new int[,] {
            {1,1,1},
            {0,0,1}
        }},

        { "q", new int[,] {
            {1,1,1},
            {1,0,0}
        }},

        { "r", new int[,] {
            {0,0,1},
            {1,1,1}
        }},

        { "s", new int[,] {
            {1,0,0},
            {1,1,1}
        }},

        { "t", new int[,] {
            {1,1,1},
            {1,0,1}
        }},

        { "u", new int[,] {
            {1,0,1},
            {1,1,1}
        }},

        { "V", new int[,] {
            {1,0,1},
            {1,0,1},
            {0,1,0}
        }},
    };

    public static List<string> KeysList = new List<string>(Shapes.Keys);
}