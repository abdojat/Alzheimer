using System;
using UnityEngine;

namespace Alzheimer.Client.UI
{
    // Presentation geometry only. Indices always refer to the unchanged server player array.
    public static class SeatLayoutCalculator
    {
        public static int RelativeIndex(int serverIndex, int localIndex, int count)
        {
            if (count < 2 || count > 10) throw new ArgumentOutOfRangeException(nameof(count));
            return (serverIndex - localIndex + count) % count;
        }

        public static Vector2 Position(int relativeIndex, int count, Vector2 size)
        {
            if (count < 2 || count > 10) throw new ArgumentOutOfRangeException(nameof(count));
            var angle = relativeIndex * (2f * Mathf.PI / count);
            return new Vector2(-Mathf.Sin(angle) * size.x * 0.37f, -Mathf.Cos(angle) * size.y * 0.36f);
        }

        public static Vector2 SeatSize(int count, Vector2 size)
        {
            // Fixed bounding boxes fit the closest vertical neighbours of the ten-seat ellipse.
            return new Vector2(Mathf.Min(295f, size.x * (count >= 8 ? 0.165f : 0.21f)),
                Mathf.Min(210f, size.y * (count >= 8 ? 0.17f : 0.25f)));
        }

        public static readonly Vector2 PileCardSize = new Vector2(126f, 176f);

        public static Rect LocalCardRect(int index, int count, float width)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            var gap = Mathf.Min(10f, width / (count * 2f));
            var cardWidth = Mathf.Min(PileCardSize.x, (width - gap * (count - 1)) / count);
            var height = cardWidth * PileCardSize.y / PileCardSize.x;
            var step = cardWidth + gap;
            return new Rect(-((count - 1) * step + cardWidth) / 2f + index * step,
                -height / 2f, cardWidth, height);
        }

        public static Rect CardRect(int index, int count, Vector2 space)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            const float gap = 10f;
            var visibleCount = Mathf.Min(count, 4);
            var width = Mathf.Min(space.y * 0.70f,
                Mathf.Max(1f, space.x - gap * (visibleCount - 1)) / visibleCount);
            var step = count <= 1 ? 0f : Mathf.Min(width + gap, (space.x - width) / (count - 1));
            return new Rect(-((count - 1) * step + width) / 2f + index * step,
                -width / 1.4f, width, width / 0.7f);
        }
    }
}
