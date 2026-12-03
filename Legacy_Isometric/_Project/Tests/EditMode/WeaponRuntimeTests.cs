using NUnit.Framework;
using Umbra.Combat;
using Umbra.Combat.Weapons;
using UnityEngine;

namespace Umbra.Tests
{
    /// <summary>Reglas del arma sin escena: cadencia, cargador y recarga.</summary>
    public sealed class WeaponRuntimeTests
    {
        private WeaponDefinition def;

        [SetUp]
        public void SetUp()
        {
            def = ScriptableObject.CreateInstance<WeaponDefinition>();
            def.roundsPerMinute = 300f; // 0.2 s entre disparos
            def.magazineSize = 3;
            def.reloadTime = 1f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(def);

        [Test]
        public void Fire_RespectsCadence()
        {
            var w = new WeaponRuntime(def);
            Assert.AreEqual(ShotGate.Fired, w.TryConsumeShot(0f));
            Assert.AreEqual(ShotGate.Cooldown, w.TryConsumeShot(0.1f));
            Assert.AreEqual(ShotGate.Fired, w.TryConsumeShot(0.2f));
            Assert.AreEqual(1, w.AmmoInMagazine);
        }

        [Test]
        public void EmptyMagazine_ReturnsEmpty_AndReloadRefills()
        {
            var w = new WeaponRuntime(def);
            for (int i = 0; i < 3; i++) Assert.AreEqual(ShotGate.Fired, w.TryConsumeShot(i));
            Assert.AreEqual(ShotGate.Empty, w.TryConsumeShot(10f));

            bool completed = false;
            w.ReloadCompleted += () => completed = true;
            Assert.IsTrue(w.StartReload());
            Assert.AreEqual(ShotGate.Reloading, w.TryConsumeShot(11f));
            w.Tick(0.5f);
            Assert.That(w.ReloadProgress, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.IsFalse(completed);
            w.Tick(0.6f);
            Assert.IsTrue(completed);
            Assert.AreEqual(3, w.AmmoInMagazine);
            Assert.AreEqual(ShotGate.Fired, w.TryConsumeShot(12f));
        }

        [Test]
        public void Reload_IgnoredWhenFullOrAlreadyReloading()
        {
            var w = new WeaponRuntime(def);
            Assert.IsFalse(w.StartReload(), "Con el cargador lleno no recarga");
            w.TryConsumeShot(0f);
            Assert.IsTrue(w.StartReload());
            Assert.IsFalse(w.StartReload(), "No reinicia una recarga en curso");
        }

        [Test]
        public void DamageInfo_FlattensDirection()
        {
            var info = new DamageInfo(10f, Vector3.zero, Vector3.up, new Vector3(3f, 5f, 4f), null, 0.5f);
            Assert.AreEqual(0f, info.Direction.y);
            Assert.AreEqual(1f, info.Direction.magnitude, 1e-4f);
            Assert.AreEqual(0.5f, info.Knockback);
        }
    }
}
