#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IUHCampus.Guardian.Visual.Tests
{
    // Playtest 30/11 (5): the player walked in the air. ThirdPersonController counts the root as grounded while it is
    // still up to 0.45 m above the floor, then stops gravity (and stops moving entirely when idle), so the root hung
    // 0.25 m above the plaza. The same 0.45 m band made every jump land slowly. IUHPlayerGroundSnap lands the root.
    public sealed class PlayerGroundSnapPlayModeTests
    {
        GameObject player, floor;

        static Type Find(string n) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(n)).First(t => t != null);

        Transform Spawn(float y)
        {
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(30000, -.5f, 30000);   // floor top at y = 0
            floor.transform.localScale = new Vector3(20, 1, 20);
            player = new GameObject("SnapTestPlayer");
            player.transform.position = new Vector3(30000, y, 30000);
            var cc = player.AddComponent<CharacterController>();
            cc.center = new Vector3(0, .93f, 0); cc.height = 1.8f; cc.radius = .28f; cc.skinWidth = .02f;   // production values
            player.AddComponent(Find("IUHCampus.Guardian.Visual.IUHPlayerGroundSnap"));
            Physics.SyncTransforms();
            return player.transform;
        }

        [TearDown] public void TearDown()
        {
            if (player != null) UnityEngine.Object.Destroy(player);
            if (floor != null) UnityEngine.Object.Destroy(floor);
        }

        static IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }

        [UnityTest] public IEnumerator HoveringRoot_LandsOnTheFloorQuickly()
        {
            var root = Spawn(.3f);
            yield return Wait(.25f);
            Assert.That(root.position.y, Is.EqualTo(0f).Within(.04f), "root must rest on the floor, not hang 0.3 m above it");
        }

        [UnityTest] public IEnumerator RisingRoot_IsNotPulledDown()
        {
            var root = Spawn(0f);
            yield return Wait(.2f);
            float start = root.position.y;
            for (int i = 1; i <= 10; i++)
            {
                root.position += Vector3.up * .04f;   // a jump takes off
                yield return null;
            }
            Assert.That(root.position.y, Is.EqualTo(start + .4f).Within(.01f), "a jump must not be cut short");
        }

        [UnityTest] public IEnumerator HighAboveTheFloor_FallingIsLeftToTheController()
        {
            var root = Spawn(2f);
            yield return Wait(.2f);
            Assert.That(root.position.y, Is.EqualTo(2f).Within(.001f));
        }
    }
}
#endif
