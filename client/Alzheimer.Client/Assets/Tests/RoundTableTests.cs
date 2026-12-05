using System;
using Alzheimer.Client.UI;
using Alzheimer.Client.Networking;
using NUnit.Framework;
using UnityEngine;

namespace Alzheimer.Client.Tests
{
    public sealed class RoundTableTests
    {
        [TestCase(1)] [TestCase(4)] [TestCase(10)] [TestCase(216)]
        public void LocalCardsMatchPileSizeWithoutOverlap(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var rect = SeatLayoutCalculator.LocalCardRect(i, count, 395f);
                Assert.That(rect.width, Is.LessThanOrEqualTo(126f));
                Assert.That(rect.xMin, Is.GreaterThanOrEqualTo(-197.501f));
                Assert.That(rect.xMax, Is.LessThanOrEqualTo(197.501f));
                if (count <= 4)
                    Assert.That(SeatLayoutCalculator.LocalCardRect(i, count, 550f).size, Is.EqualTo(new Vector2(126f, 176f)));
                if (i > 0)
                    Assert.That(rect.xMin - SeatLayoutCalculator.LocalCardRect(i - 1, count, 395f).xMax,
                        Is.GreaterThan(0f));
            }
        }

        [Test]
        public void ReactionDragSubmitsOnlyOnPileAndCancelsAfterStateRefresh()
        {
            var go = new GameObject("DragTable", typeof(RectTransform));
            var events = new GameObject("Events", typeof(UnityEngine.EventSystems.EventSystem));
            try
            {
                ((RectTransform)go.transform).sizeDelta = new Vector2(1450, 900);
                var table = go.AddComponent<RoundTableLayout>(); table.Initialize();
                var view = new PublicGameViewV1 { Players = new[] {
                    new PublicPlayerViewV1 { PlayerId = "a", HandCount = 4 },
                    new PublicPlayerViewV1 { PlayerId = "b", HandCount = 4 } } };
                table.Render(view, "a", null, false);
                var target = new GameObject("Discard", typeof(RectTransform));
                target.transform.SetParent(go.transform, false);
                table.ReactionDropTarget = (RectTransform)target.transform;
                table.ReactionDropTarget.sizeDelta = new Vector2(126,176);
                var card = table.Seats["a"].Cards[0];
                var gesture = card.GetComponent<CardMagnifierGesture>();
                var allowed = true; var submitted = 0;
                table.CanDragReaction = c => allowed && c.PlayerId == "a";
                table.ReactionDropped = c => submitted++;
                var data = new UnityEngine.EventSystems.PointerEventData(events.GetComponent<UnityEngine.EventSystems.EventSystem>())
                    { position = Vector2.zero };
                gesture.OnPointerDown(data); gesture.OnBeginDrag(data); gesture.OnEndDrag(data);
                Assert.That(submitted, Is.EqualTo(1));
                data.position = new Vector2(500,500);
                gesture.OnPointerDown(data); gesture.OnBeginDrag(data); gesture.OnEndDrag(data);
                Assert.That(submitted, Is.EqualTo(1), "Outside drops cancel");
                data.position = Vector2.zero;
                gesture.OnPointerDown(data); gesture.OnBeginDrag(data); allowed = false; gesture.OnEndDrag(data);
                Assert.That(submitted, Is.EqualTo(1), "Done, deadline or pending state cancels");
                allowed = true;
                gesture.OnPointerDown(data); gesture.OnBeginDrag(data); table.Render(view, "a", null, false); gesture.OnEndDrag(data);
                Assert.That(submitted, Is.EqualTo(1), "Snapshot changes invalidate the dragged slot");
                allowed = false;
                gesture.OnPointerDown(data); gesture.OnBeginDrag(data); gesture.OnEndDrag(data);
                Assert.That(submitted, Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(events); }
        }

        [Test]
        public void MotionEndpointsAndLocalSettingsDoNotAlterProjection()
        {
            var go = new GameObject("Motion", typeof(RectTransform));
            var volume = TablePresentationSettings.Volume;
            var reduced = TablePresentationSettings.ReducedMotion;
            try
            {
                var motion = go.AddComponent<CardMotionView>(); motion.Initialize();
                var from = new Vector2(-300, -200); var to = new Vector2(30, 40);
                motion.Begin(from, to, .28f, 35, 0, null);
                Assert.That(motion.Rect.anchoredPosition, Is.EqualTo(from));
                motion.Tick(Time.unscaledTime + 1);
                Assert.That(Vector2.Distance(motion.Rect.anchoredPosition, to), Is.LessThan(.001f), "RectTransform float round-trip tolerance");
                Assert.That(motion.IsRunning, Is.False);
                TablePresentationSettings.Volume = 8; Assert.That(TablePresentationSettings.Volume, Is.EqualTo(1));
                TablePresentationSettings.Volume = -2; Assert.That(TablePresentationSettings.Volume, Is.Zero);
                TablePresentationSettings.ReducedMotion = true; Assert.That(TablePresentationSettings.ReducedMotion, Is.True);
                foreach (var name in new[] { "draw", "place", "discard", "flip", "reaction", "invalid", "ability", "swap", "call", "complete" })
                    Assert.That(Resources.Load<AudioClip>("TableAudio/" + name), Is.Not.Null);
            }
            finally
            {
                TablePresentationSettings.Volume = volume;
                TablePresentationSettings.ReducedMotion = reduced;
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ConfirmedKingMotionIsOpaqueBoundedAndCancellable()
        {
            var go = new GameObject("AnimatedTable", typeof(RectTransform));
            var reduced = TablePresentationSettings.ReducedMotion;
            try
            {
                TablePresentationSettings.ReducedMotion = false;
                ((RectTransform)go.transform).sizeDelta = new Vector2(1450, 900);
                var table = go.AddComponent<RoundTableLayout>(); table.Initialize();
                var view = new PublicGameViewV1 { RoundNumber = 1, Phase = GamePhaseV1.AwaitingPostResolutionDecision,
                    Players = new[] { new PublicPlayerViewV1 { PlayerId = "a", HandCount = 4 }, new PublicPlayerViewV1 { PlayerId = "b", HandCount = 4 } } };
                table.Render(view, "a", null, false);
                var draw = new GameObject("Draw", typeof(RectTransform)); draw.transform.SetParent(go.transform, false);
                var discard = new GameObject("Discard", typeof(RectTransform)); discard.transform.SetParent(go.transform, false);
                var coordinator = go.AddComponent<TableAnimationCoordinator>();
                coordinator.Initialize(table, (RectTransform)draw.transform, (RectTransform)discard.transform);
                coordinator.Observe(view);
                var update = new GamePublicUpdateV1 { Sequence = 1, View = view,
                    Presentation = new PresentationActionV1 { Action = GameplayActionV1.ResolveKingAbility,
                        PlayerId = "a", HandIndex = 0, TargetPlayerId = "b", TargetHandIndex = 2 } };
                coordinator.Apply(update);
                Assert.That(coordinator.ActiveMotionCount, Is.EqualTo(3));
                var motions = go.GetComponentsInChildren<CardMotionView>(true);
                Assert.That(motions.Length, Is.EqualTo(3));
                coordinator.Apply(new GamePublicUpdateV1 { Sequence = 2, View = view });
                Assert.That(motions[0].IsRunning, Is.True, "State updates must preserve swap motion.");
                motions[0].Tick(Time.unscaledTime + 1f);
                Assert.That(motions[0].IsRunning, Is.True, "Swaps remain visible for 1.8 seconds.");
                foreach (var motion in motions)
                {
                    Assert.That(motion.transform.Find("TopCorner").GetComponent<UnityEngine.UI.Text>().text, Is.Empty);
                    motion.Tick(Time.unscaledTime + 2f);
                    Assert.That(motion.gameObject.activeSelf, Is.False);
                }
                for (var i = 3; i < 100; i++) { update.Sequence = i; coordinator.Apply(update); }
                Assert.That(go.GetComponentsInChildren<CardMotionView>(true).Length, Is.EqualTo(3));
                coordinator.Cancel(); Assert.That(coordinator.ActiveMotionCount, Is.Zero);
                foreach (var motion in motions) Assert.That(motion.IsRunning, Is.False);
                TablePresentationSettings.ReducedMotion = true;
                update.Sequence = 100; coordinator.Apply(update);
                Assert.That(coordinator.ActiveMotionCount, Is.Zero);
            }
            finally { TablePresentationSettings.ReducedMotion = reduced; UnityEngine.Object.DestroyImmediate(go); }
        }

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

        [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void OrdinaryHandsHaveVisibleGaps(int count)
        {
            foreach (var size in new[] { new Vector2(160, 100), new Vector2(220, 110), new Vector2(285, 143) })
                for (var i = 1; i < count; i++)
                {
                    var previous = SeatLayoutCalculator.CardRect(i - 1, count, size);
                    var current = SeatLayoutCalculator.CardRect(i, count, size);
                    Assert.That(current.xMin - previous.xMax, Is.EqualTo(10f).Within(.001f));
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
                previous = rect.xMax;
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
