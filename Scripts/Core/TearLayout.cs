using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TearableUI
{
    /// <summary>Flow layout used to rearrange blocks on a torn piece: rows, left to right, wrapping.</summary>
    internal static class TearLayout
    {
        internal struct Placement
        {
            public TearBlock block;
            /// <summary>Top-left corner: x from the content's left edge, y downwards from its top edge (canvas units).</summary>
            public Vector2 pos;
            public Vector2 size;
        }

        /// <summary>Original reading order: rows top to bottom, left to right, then each block's explicit order.</summary>
        internal static List<TearBlock> ReadingOrder(IEnumerable<TearBlock> blocks)
        {
            var byTop = blocks.OrderBy(b => b.designTopLeft.y).ToList();
            var ordered = new List<TearBlock>(byTop.Count);
            int i = 0;
            while (i < byTop.Count)
            {
                float top = byTop[i].designTopLeft.y;
                float tol = Mathf.Max(1f, byTop[i].designSize.y * 0.5f);
                int j = i + 1;
                while (j < byTop.Count && byTop[j].designTopLeft.y - top < tol) j++;
                ordered.AddRange(byTop.GetRange(i, j - i).OrderBy(b => b.designTopLeft.x));
                i = j;
            }
            return ordered.Select((b, idx) => (b, idx)).OrderBy(t => t.b.order).ThenBy(t => t.idx).Select(t => t.b).ToList();
        }

        internal static List<Placement> Flow(IEnumerable<TearBlock> blocks, float contentWidth, float pad, float gap,
            Func<TearBlock, float, float> measureHeight, out float neededHeight)
        {
            float aw = Mathf.Max(1f, contentWidth - 2f * pad);
            var result = new List<Placement>();
            var row = new List<(TearBlock b, float w)>();
            float used = 0f, y = pad;

            void Flush()
            {
                if (row.Count == 0) return;
                float sum = row.Sum(r => r.w) + gap * (row.Count - 1);
                float extra = aw - sum;
                float stretchW = row.Where(r => r.b.stretch).Sum(r => r.w);
                var widths = new float[row.Count];
                var heights = new float[row.Count];
                float rowH = 0f;
                for (int k = 0; k < row.Count; k++)
                {
                    float add = extra > 0f && stretchW > 0f && row[k].b.stretch ? extra * row[k].w / stretchW : 0f;
                    widths[k] = row[k].w + add;
                    heights[k] = measureHeight(row[k].b, widths[k]);
                    rowH = Mathf.Max(rowH, heights[k]);
                }
                float x = pad;
                for (int k = 0; k < row.Count; k++)
                {
                    result.Add(new Placement { block = row[k].b, pos = new Vector2(x, y), size = new Vector2(widths[k], heights[k]) });
                    x += widths[k] + gap;
                }
                y += rowH + gap;
                row.Clear();
                used = 0f;
            }

            foreach (var b in ReadingOrder(blocks))
            {
                if (b.fullBleed)
                {
                    // edge-to-edge blocks (header bars, footers) keep a whole row and the full width
                    Flush();
                    float top = result.Count == 0 && b.designTopLeft.y < 0.5f ? 0f : y;
                    float bh = measureHeight(b, contentWidth);
                    result.Add(new Placement { block = b, pos = new Vector2(0f, top), size = new Vector2(contentWidth, bh) });
                    y = top + bh + gap;
                    continue;
                }
                float w = Mathf.Min(b.designSize.x, aw);
                if (row.Count > 0 && used + gap + w > aw + 0.5f) Flush();
                used += (row.Count > 0 ? gap : 0f) + w;
                row.Add((b, w));
            }
            Flush();

            neededHeight = (result.Count > 0 ? y - gap : y) + pad;
            return result;
        }

        internal static float EaseOutBack(float t)
        {
            const float s = 1.25f;
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (s + 1f) * t * t * t + s * t * t;
        }

        internal static float EaseOutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }
    }
}
