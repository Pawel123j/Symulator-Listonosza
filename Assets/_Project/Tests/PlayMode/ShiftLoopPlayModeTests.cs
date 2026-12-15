using System.Collections;
using Listonosz.Core;
using Listonosz.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Listonosz.Tests
{
    /// <summary>
    /// PlayMode: the real Playground scene boots into the briefing and one shift goes
    /// DayStart -> Working -> DayEnd -> next DayStart, with a single GameManager.
    /// </summary>
    public class ShiftLoopPlayModeTests
    {
        [UnityTest]
        public IEnumerator PlaygroundScene_RunsOneShiftAndStartsTheNextDay()
        {
            yield return SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            yield return null; // Start() runs on the first frame

            var loop = Object.FindFirstObjectByType<GameLoopManager>();
            Assert.IsNotNull(loop, "GameLoopManager not found in Playground");
            Assert.IsNotNull(GameManager.Instance, "GameManager not bootstrapped");
            Assert.AreEqual(1, Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(GameState.DayStart, loop.State, "scene must open on the briefing");
            Assert.Greater(loop.Goal, 0, "day has no parcels");
            Assert.IsTrue(MobileInput.MovementLocked, "the postman must not walk during the briefing");

            loop.BeginWork();
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(GameState.Working, loop.State);
            Assert.Less(loop.TimeRemaining, loop.DayDuration, "timer is not running");
            Assert.IsFalse(MobileInput.MovementLocked, "movement must be free while working");

            loop.EndDay();
            Assert.AreEqual(GameState.DayEnd, loop.State);
            Assert.AreEqual(loop.Goal, loop.LastReport.Goal);
            Assert.AreEqual(loop.Score, loop.LastReport.Score);
            Assert.IsFalse(loop.CanAdvanceByTap, "the summary must not be skippable by a tap at once");

            loop.StartDay();
            Assert.AreEqual(GameState.DayStart, loop.State);
            Assert.AreEqual(0, loop.CompletedCount);
            Assert.AreEqual(loop.DayDuration, loop.TimeRemaining);
        }
    }
}
