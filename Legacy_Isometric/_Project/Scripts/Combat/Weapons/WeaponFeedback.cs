using Umbra.Core;
using Umbra.Core.Pooling;
using UnityEngine;

namespace Umbra.Combat.Weapons
{
    /// <summary>
    /// Presentación del arma: fogonazo, trazadora, impactos diferenciados (entorno / carne),
    /// sonidos, sacudida e indicador de recarga en el cursor. Solo escucha a WeaponController.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponFeedback : MonoBehaviour
    {
        [SerializeField] private WeaponController weapon;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private IsometricCameraRig cameraRig;

        [Header("Pools (objeto Pools de la escena)")]
        [SerializeField] private EffectPool muzzleFlashPool;
        [SerializeField] private EffectPool tracerPool;
        [SerializeField] private EffectPool impactEnvironmentPool;
        [SerializeField] private EffectPool impactFleshPool;

        [Header("Cursor")]
        [Tooltip("Marcador del cursor: se encoge y vuelve a crecer durante la recarga.")]
        [SerializeField] private Transform aimCursor;

        private Vector3 cursorBaseScale = Vector3.one;

        private void Awake()
        {
            if (weapon == null) weapon = GetComponent<WeaponController>();
            if (aimCursor != null) cursorBaseScale = aimCursor.localScale;
        }

        private void OnEnable()
        {
            weapon.Fired += OnFired;
            weapon.DryFired += OnDryFired;
            weapon.ReloadStarted += OnReloadStarted;
            weapon.ReloadFinished += OnReloadFinished;
        }

        private void OnDisable()
        {
            weapon.Fired -= OnFired;
            weapon.DryFired -= OnDryFired;
            weapon.ReloadStarted -= OnReloadStarted;
            weapon.ReloadFinished -= OnReloadFinished;
            if (aimCursor != null) aimCursor.localScale = cursorBaseScale;
        }

        private WeaponDefinition Def => weapon.Definition;

        private void OnFired(ShotResult shot)
        {
            Vector3 dir = shot.End - shot.Muzzle;
            Quaternion look = dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir) : transform.rotation;

            if (muzzleFlashPool != null) muzzleFlashPool.Spawn(shot.Muzzle, look);
            if (tracerPool != null) tracerPool.Spawn<TracerEffect>(shot.Muzzle, look)?.SetPoints(shot.Muzzle, shot.End);

            Play(Def.shotClip, 0.04f);
            if (cameraRig != null) cameraRig.AddShake(Def.cameraShakePerShot);

            Quaternion impactRot = Quaternion.LookRotation(shot.Normal.sqrMagnitude > 1e-6f ? shot.Normal : -dir);
            switch (shot.Surface)
            {
                case SurfaceKind.Environment:
                    if (impactEnvironmentPool != null) impactEnvironmentPool.Spawn(shot.End, impactRot);
                    Play(Def.impactEnvironmentClip, 0.08f, 0.5f);
                    break;
                case SurfaceKind.Damageable:
                    if (impactFleshPool != null) impactFleshPool.Spawn(shot.End, impactRot);
                    Play(Def.impactFleshClip, 0.06f, 0.8f);
                    break;
            }
        }

        private void OnDryFired() => Play(Def.dryFireClip, 0f);

        private void OnReloadStarted() => Play(Def.reloadStartClip, 0.03f);

        private void OnReloadFinished() => Play(Def.reloadEndClip, 0.03f);

        private void LateUpdate()
        {
            if (aimCursor == null || weapon.Runtime == null) return;
            float t = weapon.Runtime.IsReloading ? Mathf.Lerp(0.2f, 1f, weapon.Runtime.ReloadProgress) : 1f;
            aimCursor.localScale = new Vector3(cursorBaseScale.x * t, cursorBaseScale.y, cursorBaseScale.z * t);
        }

        private void Play(AudioClip clip, float pitchJitter, float volume = 1f)
        {
            if (clip == null || audioSource == null) return;
            audioSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            audioSource.PlayOneShot(clip, volume);
        }
    }
}
