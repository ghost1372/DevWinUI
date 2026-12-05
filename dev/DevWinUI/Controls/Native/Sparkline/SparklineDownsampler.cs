namespace DevWinUI;

internal static partial class SparklineDownsampler
{
    public static int[] CreateIdentity(int count)
    {
        var indices = new int[count];

        for (var i = 0; i < count; i++)
        {
            indices[i] = i;
        }

        return indices;
    }

    public static int[] Simplify(double[] data, int threshold)
    {
        var finiteCount = 0;
        var minIndex = -1;
        var maxIndex = -1;

        for (var i = 0; i < data.Length; i++)
        {
            var value = data[i];

            if (!double.IsFinite(value))
            {
                continue;
            }

            finiteCount++;

            if (minIndex < 0 || value < data[minIndex])
            {
                minIndex = i;
            }

            if (maxIndex < 0 || value > data[maxIndex])
            {
                maxIndex = i;
            }
        }

        var result = new List<int>(threshold + 8);
        var position = 0;

        while (position < data.Length)
        {
            if (!double.IsFinite(data[position]))
            {
                if (result.Count > 0 && double.IsFinite(data[result[^1]]))
                {
                    result.Add(position);
                }

                position++;
                continue;
            }

            var start = position;

            while (position < data.Length && double.IsFinite(data[position]))
            {
                position++;
            }

            var length = position - start;
            var budget = Math.Max(2, (int)Math.Round((double)threshold * length / finiteCount));
            Lttb(data, start, length, budget, result);
        }

        EnsureIncluded(result, minIndex);
        EnsureIncluded(result, maxIndex);

        return [.. result];
    }

    public static int[] Bucket(double[] data, int bucketCount, double baseline)
    {
        var count = data.Length;
        bucketCount = Math.Clamp(bucketCount, 1, count);

        if (!double.IsFinite(baseline))
        {
            baseline = 0;
        }

        var representatives = new int[bucketCount];
        var deviations = new double[bucketCount];

        Array.Fill(representatives, -1);
        Array.Fill(deviations, double.NegativeInfinity);

        for (var i = 0; i < count; i++)
        {
            var bucket = (int)((long)i * bucketCount / count);

            if (representatives[bucket] < 0)
            {
                representatives[bucket] = i;
            }

            if (!double.IsFinite(data[i]))
            {
                continue;
            }

            var deviation = Math.Abs(data[i] - baseline);

            if (deviation > deviations[bucket])
            {
                deviations[bucket] = deviation;
                representatives[bucket] = i;
            }
        }

        return representatives;
    }

    private static void EnsureIncluded(List<int> indices, int index)
    {
        if (index < 0)
        {
            return;
        }

        var position = indices.BinarySearch(index);

        if (position < 0)
        {
            indices.Insert(~position, index);
        }
    }

    private static void Lttb(double[] data, int start, int length, int threshold, List<int> result)
    {
        var end = start + length;

        if (threshold >= length)
        {
            for (var i = start; i < end; i++)
            {
                result.Add(i);
            }

            return;
        }

        if (threshold <= 2)
        {
            result.Add(start);
            result.Add(end - 1);
            return;
        }

        var bucketSize = (double)(length - 2) / (threshold - 2);
        var anchor = start;

        result.Add(anchor);

        for (var bucket = 0; bucket < threshold - 2; bucket++)
        {
            var nextStart = start + (int)Math.Floor((bucket + 1) * bucketSize) + 1;
            var nextEnd = Math.Min(start + (int)Math.Floor((bucket + 2) * bucketSize) + 1, end);

            if (nextEnd <= nextStart)
            {
                nextStart = end - 1;
                nextEnd = end;
            }

            var averageX = 0.0;
            var averageY = 0.0;

            for (var i = nextStart; i < nextEnd; i++)
            {
                averageX += i;
                averageY += data[i];
            }

            averageX /= nextEnd - nextStart;
            averageY /= nextEnd - nextStart;

            var rangeStart = start + (int)Math.Floor(bucket * bucketSize) + 1;
            var rangeEnd = start + (int)Math.Floor((bucket + 1) * bucketSize) + 1;
            var anchorY = data[anchor];
            var maxArea = -1.0;
            var selected = rangeStart;

            for (var i = rangeStart; i < rangeEnd; i++)
            {
                var area = Math.Abs((anchor - averageX) * (data[i] - anchorY) - (anchor - i) * (averageY - anchorY));

                if (area > maxArea)
                {
                    maxArea = area;
                    selected = i;
                }
            }

            result.Add(selected);
            anchor = selected;
        }

        result.Add(end - 1);
    }
}
