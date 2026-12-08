namespace PoeHelper.Domain.Crafting;

internal static class LinearSolver
{
    public static double[][]? Solve(double[,] a, double[][] bs)
    {
        var n = a.GetLength(0);
        var k = bs.Length;
        var rows = new double[n][];
        for (var r = 0; r < n; r++)
        {
            var row = rows[r] = new double[n + k];
            for (var c = 0; c < n; c++)
                row[c] = a[r, c];
            for (var q = 0; q < k; q++)
                row[n + q] = bs[q][r];
        }
        for (var col = 0; col < n; col++)
        {
            var pivot = col;
            for (var r = col + 1; r < n; r++)
                if (Math.Abs(rows[r][col]) > Math.Abs(rows[pivot][col]))
                    pivot = r;
            if (Math.Abs(rows[pivot][col]) < 1e-12)
                return null;
            (rows[col], rows[pivot]) = (rows[pivot], rows[col]);
            var top = rows[col];
            var inv = 1 / top[col];
            for (var r = col + 1; r < n; r++)
            {
                var row = rows[r];
                if (row[col] == 0)
                    continue;
                var f = row[col] * inv;
                for (var c = col; c < n + k; c++)
                    row[c] -= f * top[c];
            }
        }
        var xs = new double[k][];
        for (var q = 0; q < k; q++)
        {
            var x = xs[q] = new double[n];
            for (var r = n - 1; r >= 0; r--)
            {
                var row = rows[r];
                var sum = row[n + q];
                for (var c = r + 1; c < n; c++)
                    sum -= row[c] * x[c];
                x[r] = sum / row[r];
            }
        }
        return xs;
    }
}
