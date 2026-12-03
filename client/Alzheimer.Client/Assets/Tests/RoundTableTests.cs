using System;
using Alzheimer.Client.UI;
using Alzheimer.Client.Networking;
using NUnit.Framework;
using UnityEngine;

namespace Alzheimer.Client.Tests
{
    public sealed class RoundTableTests
    {
        [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(6)] [TestCase(8)] [TestCase(10)]
        public void SeatsPreserveOrderAndStayInsideTable(int count)
        {
            foreach (var size in new[] { new Vector2(1450, 900), new Vector2(1100, 900), new Vector2(1800, 900) })
            {
                var seat = SeatLayoutCalculator.SeatSize(count, size);
                for (var local = 0; local < count; local++)
                {
                    var bottom = SeatLayoutCalculator.Position(0, count, size);
                    Assert.That(bottom.x, Is.EqualTo(0f).Within(0.001f));
                    Assert.That(bottom.y, Is.LessThan(0f));
                    for (var i = 0; i < count; i++)
                    {
                        var relative = SeatLayoutCalculator.RelativeIndex(i, local, count);
                        Assert.That(relative, Is.EqualTo((i - local + count) % count));
                        var point = SeatLayoutCalculator.Position(relative, count, size);
                        Assert.That(Mathf.Abs(point.x) + seat.x / 2f, Is.LessThan(size.x / 2f));
                        Assert.That(Mathf.Abs(point.y) + seat.y / 2f, Is.LessThan(size.y / 2f));
                        var normalized = new Vector2(point.x / (size.x * .37f), point.y / (size.y * .36f));
                        Assert.That(normalized.magnitude, Is.EqualTo(1f).Within(.0001f));
                        var next = SeatLayoutCalculator.Position((relative + 1) % count, count, size);
                        var normalNext = new Vector2(next.x / (size.x * .37f), next.y / (size.y * .36f));
                        Assert.That(Vector2.Angle(normalized, normalNext), Is.EqualTo(360f / count).Within(.001f));
                        for (var j = i + 1; j < count; j++)
                        {
                            var other = SeatLayoutCalculator.Position(SeatLayoutCalculator.RelativeIndex(j, local, count), count, size);
                            Assert.That(Mathf.Abs(point.x - other.x) >= seat.x || Mathf.Abs(point.y - other.y) >= seat.y,
                                Is.True, "Seat bounding boxes must not overlap.");
                        }
                    }
                }
            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(10)] [TestCase(30)] [TestCase(216)]
        public void VariableHandsHaveDistinctVisibleSlotsInsideSeat(int count)
        {
            var size = new Vector2(220, 110);
            var previous = float.NegativeInfinity;
            for (var i = 0; i < count; i++)
            {
                var rect = SeatLayoutCalculator.CardRect(i, count, size);
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-size.x / 2f - .001f));
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(size.x / 2f + .001f));
                Assert.That(rect.height, Is.LessThanOrEqualTo(size.y + .001f));
                Assert.That(rect.x, Is.GreaterThan(previous));
                previous = rect.x;
            }
        }

        [Test]
        public void PublicSeatsHaveIndividualHiddenCardsAndReuseThem()
        {
            var go = new GameObject("TestTable", typeof(RectTransform));
            try
            {
                ((RectTransform)go.transform).sizeDelta = new Vector2(1450, 900);
                var table = go.AddComponent<RoundTableLayout>(); table.Initialize();
                var view = new PublicGameViewV1 { Players = new PublicPlayerViewV1[10] };
                for (var i = 0; i < 10; i++) view.Players[i] = new PublicPlayerViewV1
                    { PlayerId = "p" + i, DisplayName = "Player " + i, HandCount = i };
                table.Render(view, "p5", null, false);
                Assert.That(table.Seats.Count, Is.EqualTo(10));
                foreach (var player in view.Players)
                {
                    var seat = table.Seats[player.PlayerId];
                    Assert.That(seat.Cards.Count, Is.EqualTo(player.HandCount));
                    foreach (var card in seat.Cards)
                    {
                        Assert.That(card.PlayerId, Is.EqualTo(player.PlayerId));
                        Assert.That(card.IsRevealed, Is.False);
                    }
                }
                var original = table.Seats["p5"].Cards[0];
                table.Render(view, "p5", null, false);
                Assert.That(table.Seats["p5"].Cards[0], Is.SameAs(original));
                Assert.That(((RectTransform)table.Seats["p5"].transform).anchoredPosition.y, Is.LessThan(0));
                view.Players[5].HandCount = 0;
                table.Render(view, "p5", null, false);
                Assert.That(original.gameObject.activeSelf, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
