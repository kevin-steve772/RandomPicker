using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace ClassIsland.RandomPicker.Services;

/// <summary>
/// 带权重的随机选取。
/// </summary>
/// <remarks>
/// 随机数仍然来自 <see cref="RandomNumberGenerator"/>，和普通抽选用同一个熵源。
/// 权重全部为 0 时退回等概率——总不能让「所有人都设成 0」变成抽不出来。
/// </remarks>
internal static class WeightedRandom
{
    /// <summary>
    /// 按权重从 <paramref name="items"/> 里挑一个。
    /// </summary>
    /// <param name="items">候选集合，不能为空。</param>
    /// <param name="weightSelector">取每个候选项的权重，负数和 NaN 当作 0。</param>
    public static T Choose<T>(IReadOnlyList<T> items, Func<T, double> weightSelector)
    {
        if (items.Count == 0)
        {
            throw new ArgumentException("候选集合不能为空。", nameof(items));
        }

        var total = 0.0;
        for (var i = 0; i < items.Count; i++)
        {
            var weight = weightSelector(items[i]);
            if (weight > 0 && !double.IsNaN(weight) && !double.IsInfinity(weight))
            {
                total += weight;
            }
        }

        if (!(total > 0))
        {
            return items[RandomNumberGenerator.GetInt32(items.Count)];
        }

        var target = NextDouble() * total;
        for (var i = 0; i < items.Count; i++)
        {
            var weight = weightSelector(items[i]);
            if (!(weight > 0) || double.IsNaN(weight) || double.IsInfinity(weight))
            {
                continue;
            }

            target -= weight;
            if (target < 0)
            {
                return items[i];
            }
        }

        // 浮点累减的舍入可能让 target 刚好没落到 0 以下，兜底取最后一个正权重项。
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var weight = weightSelector(items[i]);
            if (weight > 0 && !double.IsNaN(weight) && !double.IsInfinity(weight))
            {
                return items[i];
            }
        }

        return items[^1];
    }

    /// <summary>[0, 1) 之间的随机数。</summary>
    private static double NextDouble() =>
        RandomNumberGenerator.GetInt32(int.MaxValue) / (double)int.MaxValue;
}
