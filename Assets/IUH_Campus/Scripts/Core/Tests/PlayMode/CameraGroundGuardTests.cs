using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace IUHCampus.Core.Tests
{
    // Playtest 2026-11-29: looking up at the sky put the third-person camera under the ground,
    // because the campus turns Cinemachine obstacle avoidance off (it made the camera jitter).
    public sealed class CameraGroundGuardTests
    {
        private readonly List<GameObject> trash = new List<GameObject>();
        private Transform pivot;
        private Camera cam;

        [SetUp] public void SetUp()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.localScale = new Vector3(200f, 1f, 200f);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            trash.Add(ground);

            var player = new GameObject("Player");
            player.AddComponent<CapsuleCollider>().center = Vector3.up;
            trash.Add(player);
            pivot = new GameObject("PlayerCameraRoot").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0f, 1.5f, 0f);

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

        private CinemachineCamera FollowCamera(bool guarded)
        {
            var go = new GameObject("PlayerFollowCamera");
            trash.Add(go);
            var vcam = go.AddComponent<CinemachineCamera>();
            var follow = go.AddComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = 3.6f;
            follow.ShoulderOffset = new Vector3(0.5f, 0.45f, 0f);
            follow.AvoidObstacles.Enabled = false;
            follow.Damping = Vector3.zero;
            vcam.Follow = pivot;
            if (guarded)
                go.AddComponent(Type.GetType("IUHCampus.Core.IUHCameraGroundGuard, Assembly-CSharp", true));
            // Batchmode runs frames faster than the physics step: make the new colliders queryable now.
            Physics.SyncTransforms();
            return vcam;
        }

        private static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        [UnityTest] public IEnumerator LookingUp_WithoutGuard_CameraGoesUnderground()
        {
            FollowCamera(guarded: false);
            pivot.rotation = Quaternion.Euler(-45f, 0f, 0f);
            yield return Frames(5);
            Assert.Less(cam.transform.position.y, 0f, "baseline: the bug this guard fixes");
        }

        [UnityTest] public IEnumerator LookingUp_CameraStaysAboveGround()
        {
            FollowCamera(guarded: true);
            pivot.rotation = Quaternion.Euler(-45f, 0f, 0f);
            yield return Frames(5);
            Assert.GreaterOrEqual(cam.transform.position.y, 0.25f);
            Assert.Greater(cam.transform.forward.y, 0.5f, "camera still looks up at the sky");
        }

        [UnityTest] public IEnumerator LookingUp_UnderLowAwning_UsesFloorNotAwning()
        {
            var awning = GameObject.CreatePrimitive(PrimitiveType.Cube);
            awning.transform.position = new Vector3(0.5f, 1.5f, -3f);
            awning.transform.localScale = new Vector3(6f, 0.3f, 6f);
            trash.Add(awning);
            FollowCamera(guarded: true);
            pivot.rotation = Quaternion.Euler(-45f, 0f, 0f);
            yield return Frames(5);
            Assert.GreaterOrEqual(cam.transform.position.y, 0.25f);
            Assert.Less(cam.transform.position.y, 1f, "the awning is not the ground");
        }

        [UnityTest] public IEnumerator LookingAhead_CameraUntouched()
        {
            pivot.rotation = Quaternion.Euler(10f, 0f, 0f);
            var plain = FollowCamera(guarded: false);
            yield return Frames(5);
            Vector3 unguarded = cam.transform.position;
            Object.Destroy(plain.gameObject);
            FollowCamera(guarded: true);
            yield return Frames(5);
            Assert.Less(Vector3.Distance(unguarded, cam.transform.position), 0.05f);
        }
    }
}
