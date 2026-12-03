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
            return new Vector2(Mathf.Min(270f, size.x * (count >= 8 ? 0.165f : 0.21f)),
                Mathf.Min(210f, size.y * (count >= 8 ? 0.17f : 0.25f)));
        }

        public static Rect CardRect(int index, int count, Vector2 space)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            var width = Mathf.Min(space.y * 0.70f, space.x / Mathf.Min(count, 4));
            var step = count <= 1 ? 0f : Mathf.Min(width + 4f, (space.x - width) / (count - 1));
            return new Rect(-((count - 1) * step + width) / 2f + index * step,
                -width / 1.4f, width, width / 0.7f);
        }
    }
}
