using System;

namespace BioDoku.Data
{
    /// <summary>
    /// Liaison ADN entre deux cases : (x1,y1) doit contenir le complement
    /// de (x2,y2) — A<->T, C<->G. Several liaisons peuvent coexister
    /// dans un meme puzzle (tableau dnaLinks de PuzzleData).
    /// </summary>
    [Serializable]
    public class DNAAfterLink
    {
        public int x1;
        public int y1;
        public int x2;
        public int y2;

        public DNAAfterLink() { }

        public DNAAfterLink(int x1, int y1, int x2, int y2)
        {
            this.x1 = x1;
            this.y1 = y1;
            this.x2 = x2;
            this.y2 = y2;
        }

        public override string ToString() => $"({x1},{y1})<->({x2},{y2})";
    }
}
