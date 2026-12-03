using System.Collections;
using NUnit.Framework;
using Umbra.Core;
using Umbra.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Umbra.Tests
{
    /// <summary>
    /// Criterios de aceptación del Hito 1 sobre la escena real Run_Sector01,
    /// con teclado y ratón virtuales (InputTestFixture).
    /// </summary>
    public sealed class Hito1MovementAimTests : InputTestFixture
    {
        private Keyboard keyboard;
        private Mouse mouse;
        private PlayerMotor player;
        private Camera cam;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadArena()
        {
            SceneManager.LoadScene("Run_Sector01");
            yield return null;
            yield return null;
            player = Object.FindAnyObjectByType<PlayerMotor>();
            cam = Camera.main;
            Assert.IsNotNull(player, "No hay PlayerMotor en la escena");
            Assert.IsNotNull(cam, "No hay Main Camera");
            // Cursor sobre el propio jugador: no provoca giros durante las pruebas de movimiento.
            Set(mouse.position, (Vector2)cam.WorldToScreenPoint(player.transform.position));
            yield return null;
        }

        private static Vector3 CamForwardXZ(Camera c) => Vector3.ProjectOnPlane(c.transform.forward, Vector3.up).normalized;
        private static Vector3 CamRightXZ(Camera c) => Vector3.ProjectOnPlane(c.transform.right, Vector3.up).normalized;

        private IEnumerator Hold(ButtonControl[] keys, float seconds)
        {
            foreach (var k in keys) Press(k);
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; yield return null; }
            foreach (var k in keys) Release(k);
        }

        [UnityTest]
        public IEnumerator Camera_IsOrthographicIsometricAndFixed()
        {
            yield return LoadArena();
            Assert.IsTrue(cam.orthographic, "La cámara debe ser ortográfica");
            float pitch = cam.transform.eulerAngles.x;
            Assert.That(pitch, Is.InRange(40f, 50f), "Ángulo de tres cuartos 40-50°");
            Assert.IsNotNull(cam.GetComponent<IsometricCameraRig>());
            Quaternion before = cam.transform.rotation;
            yield return Hold(new[] { keyboard.dKey }, 0.5f);
            Assert.Less(Quaternion.Angle(before, cam.transform.rotation), 0.01f, "La cámara no debe rotar");
        }

        [UnityTest]
        public IEnumerator W_MovesAwayFromCamera_D_MovesRight()
        {
            yield return LoadArena();
            Vector3 start = player.transform.position;
            yield return Hold(new[] { keyboard.wKey }, 0.6f);
            Vector3 d = player.transform.position - start;
            Assert.Greater(Vector3.Dot(d, CamForwardXZ(cam)), 1.5f, $"W debe alejar al jugador de la cámara en XZ (start={start}, end={player.transform.position}, vel={player.PlanarVelocity}, enabled={player.enabled}, kb={keyboard.wKey.isPressed}, dev={InputSystem.devices.Count})");
            Assert.Less(Mathf.Abs(Vector3.Dot(d, CamRightXZ(cam))), 0.1f, "W no debe desplazar lateralmente");
            Assert.Less(Mathf.Abs(d.y), 0.1f, "El movimiento es en el plano XZ");

            yield return new WaitForSeconds(0.3f);
            start = player.transform.position;
            yield return Hold(new[] { keyboard.dKey }, 0.6f);
            d = player.transform.position - start;
            Assert.Greater(Vector3.Dot(d, CamRightXZ(cam)), 1.5f, "D debe mover a la derecha de la pantalla");
        }

        [UnityTest]
        public IEnumerator Diagonal_IsNormalized()
        {
            yield return LoadArena();
            yield return Hold(new[] { keyboard.wKey, keyboard.dKey }, 0.4f);
            Press(keyboard.wKey); Press(keyboard.dKey);
            yield return null;
            float diagonal = player.PlanarVelocity.magnitude;
            Release(keyboard.wKey); Release(keyboard.dKey);
            yield return new WaitForSeconds(0.3f);
            yield return Hold(new[] { keyboard.wKey }, 0.4f);
            Press(keyboard.wKey);
            yield return null;
            float straight = player.PlanarVelocity.magnitude;
            Release(keyboard.wKey);
            Assert.Greater(straight, 1f);
            Assert.AreEqual(straight, diagonal, 0.05f, "La diagonal no debe ser más rápida");
        }

        [UnityTest]
        public IEnumerator Player_TurnsTowardMouseGroundPoint()
        {
            yield return LoadArena();
            var aim = player.GetComponent<AimController>();
            Vector3[] dirs = { Vector3.right, Vector3.back, Vector3.left, Vector3.forward };
            foreach (var dir in dirs)
            {
                Vector3 target = player.transform.position + dir * 5f;
                Set(mouse.position, (Vector2)cam.WorldToScreenPoint(target));
                yield return new WaitForSeconds(0.4f);
                Assert.IsTrue(aim.HasAimPoint, $"El rayo del cursor debe cortar el suelo (screen={Screen.width}x{Screen.height}, rect={cam.pixelRect}, mouse={mouse.position.ReadValue()}, target={target}, aimEnabled={aim.enabled})");
                Assert.Less(Vector3.Distance(aim.AimPoint, target), 0.1f, "AimPoint = punto del suelo bajo el cursor");
                Assert.Less(Vector3.Angle(player.transform.forward, dir), 3f, $"El jugador debe mirar hacia {dir}");
                Assert.Less(Mathf.Abs(player.transform.eulerAngles.x) % 360f, 0.01f, "Solo rota en Y");
            }
        }

        [UnityTest]
        public IEnumerator Walls_BlockPlayer()
        {
            yield return LoadArena();
            // W+D con cámara a 45° = eje +X (ruta libre hasta el muro este). Debe chocar y quedarse dentro.
            Vector3 start = player.transform.position;
            yield return Hold(new[] { keyboard.wKey, keyboard.dKey }, 5f);
            Vector3 p = player.transform.position;
            Assert.Greater(Vector3.Distance(start, p), 15f, "El jugador debe haber recorrido la arena hasta el muro");
            Assert.Greater(p.x, 18.5f, "Debe llegar al muro este");
            Assert.Less(Mathf.Abs(p.x), 20f);
            Assert.Less(Mathf.Abs(p.z), 20f);
            Assert.Greater(p.y, -0.2f, "No debe caer del suelo");
        }
    }
}
