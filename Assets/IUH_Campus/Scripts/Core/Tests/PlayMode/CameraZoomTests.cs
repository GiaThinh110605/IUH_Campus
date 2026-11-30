using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IUHCampus.Core.Tests
{
    // Playtest 30/11: the camera sat too close (legs cut off). Wanted: whole body in view, a bit
    // farther back, and mouse-wheel zoom like other third-person games.
    public sealed class CameraZoomTests
    {
        private Type zoomType;
        private readonly List<GameObject> trash = new List<GameObject>();
        private Transform player, pivot;
        private Camera cam;

        private float Const(string name) => (float)zoomType.GetField(name, BindingFlags.Public | BindingFlags.Static).GetValue(null);

        [SetUp] public void SetUp()
        {
            zoomType = Type.GetType("IUHCampus.Core.IUHCameraZoom, Assembly-CSharp", true);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.localScale = new Vector3(200f, 1f, 200f);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            trash.Add(ground);

            var go = new GameObject("Player") { tag = "Player" };
            go.AddComponent<CapsuleCollider>().center = Vector3.up * 0.9f;
            player = go.transform;
            trash.Add(go);
            pivot = new GameObject("PlayerCameraRoot").transform;
            pivot.SetParent(player, false);
            pivot.localPosition = new Vector3(0f, 1.45f, 0f);

            var camGo = new GameObject("TestMainCamera");
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<CinemachineBrain>();
            trash.Add(camGo);
        }

        [TearDown] public void TearDown()
        {
            foreach (var go in trash) if (go != null) Object.Destroy(go);
            trash.Clear();
        }

        private void Rig()
        {
            var go = new GameObject("PlayerFollowCamera");
            trash.Add(go);
            var vcam = go.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens; lens.FieldOfView = 40f; vcam.Lens = lens;
            var follow = go.AddComponent<CinemachineThirdPersonFollow>();
            vcam.Follow = pivot;
            zoomType.GetMethod("ConfigureFollow").Invoke(null, new object[] { follow });
            follow.CameraDistance = Const("DefaultDistance");
            Physics.SyncTransforms();
        }

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        [Test] public void Wheel_ZoomsWithinLimits()
        {
            var step = zoomType.GetMethod("Step");
            float d = Const("DefaultDistance");
            Assert.Less((float)step.Invoke(null, new object[] { d, 1f }), d, "wheel up = closer");
            Assert.Greater((float)step.Invoke(null, new object[] { d, -1f }), d, "wheel down = farther");
            Assert.AreEqual(Const("MinDistance"), (float)step.Invoke(null, new object[] { d, 100f }), 1e-4f);
            Assert.AreEqual(Const("MaxDistance"), (float)step.Invoke(null, new object[] { d, -100f }), 1e-4f);
            Assert.GreaterOrEqual(Const("DefaultDistance"), 5f, "farther than the old 3.6 m");
        }

        [UnityTest] public IEnumerator DefaultView_ShowsWholeBody()
        {
            Rig();
            pivot.rotation = Quaternion.identity;
            yield return Frames(5);
            Vector3 feet = cam.WorldToViewportPoint(player.position);
            Vector3 head = cam.WorldToViewportPoint(player.position + Vector3.up * 1.8f);
            Assert.Greater(feet.y, 0.05f, "feet in view");
            Assert.Less(head.y, 0.95f, "head in view");
        }

        // The Guardian drone hovers right behind the player; its solid parts pulled the camera in to 2 m.
        [UnityTest] public IEnumerator GuardianDrone_DoesNotPullCameraIn()
        {
            var droneType = Type.GetType("IUHCampus.Guardian.IUHGuardianDroneController, Assembly-CSharp", true);
            var drone = new GameObject("IUH_GUARDIAN_DRONE");
            trash.Add(drone);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(drone.transform, false);
            drone.AddComponent(droneType);
            Rig();
            yield return null;
            var filter = Object.FindAnyObjectByType<CinemachineThirdPersonFollow>().AvoidObstacles.CollisionFilter;
            Assert.AreEqual(0, filter.value & (1 << body.layer), "camera avoidance ignores the drone");
            Physics.SyncTransforms();
            var b = body.GetComponent<Collider>().bounds;
            Assert.IsFalse(Physics.Raycast(b.center + Vector3.back * 3f, Vector3.forward, 6f, Physics.DefaultRaycastLayers),
                "aim rays pass through the drone");
        }

        [UnityTest] public IEnumerator WallBehindPlayer_CameraStaysInFront()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 2f, -3f);
            wall.transform.localScale = new Vector3(20f, 6f, 0.5f);
            trash.Add(wall);
            Rig();
            pivot.rotation = Quaternion.identity;
            yield return Frames(10);
            Assert.Greater(cam.transform.position.z, -2.75f, "camera must not sit inside or behind the wall");
        }
    }
}
