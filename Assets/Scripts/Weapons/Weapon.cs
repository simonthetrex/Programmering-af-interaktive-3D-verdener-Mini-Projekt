using UnityEngine;

public class Weapon : MonoBehaviour
{
    public enum WeaponType
    {
        Knife,
        Bow,
        Pistol,
        Shotgun
    }

    public int maxAmmo = 50;

    [Header("Weapon")]
    public WeaponType weaponType;

    [Header("Stats")]
    public float damage = 25f;
    public int ammo = 10;
    public float cooldown = 0.25f;

    [Header("Shotgun")]
    public int pellets = 1;
    public float spread = 0f;

    [Header("Raycast")]
    public float range = 100f;
    public LayerMask hitLayers = ~0;

    [Header("References")]
    public Camera playerCamera;
    public Transform muzzle;
    public WeaponEffects effects;

    [Header("Audio")]
    public AudioClip fireSound;

    private float nextFireTime = 0f;

    private void OnEnable()
    {
        nextFireTime = 0f;
    }

    public void Fire()
    {
        if (Time.time < nextFireTime)
            return;

        // Knife does not use ammo
        if (weaponType != WeaponType.Knife && ammo <= 0)
        {
            Debug.Log("Out of ammo!");
            return;
        }

        nextFireTime = Time.time + cooldown;

        if (weaponType != WeaponType.Knife)
            ammo--;

        PlayFireSound();

        if (weaponType == WeaponType.Knife)
        {
            FireKnife();
        }
        else
        {
            FireGun();
        }
    }

    private void PlayFireSound()
    {
        if (fireSound != null)
        {
            Vector3 soundPosition = muzzle != null ? muzzle.position : transform.position;
            AudioSource.PlayClipAtPoint(fireSound, soundPosition);
        }
    }

    private void FireGun()
    {
        if (effects != null)
            effects.PlayMuzzleFlash();

        for (int i = 0; i < pellets; i++)
        {
            FireRay();
        }
    }

    private void FireKnife()
    {
        Vector3 origin = playerCamera.transform.position;
        Vector3 direction = playerCamera.transform.forward;

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            3f,
            hitLayers))
        {
            Damageable target = hit.collider.GetComponentInParent<Damageable>();

            if (target == null)
            {
                target = hit.collider.transform.root.GetComponentInChildren<Damageable>();
            }

            if (target != null)
            {
                target.TakeDamage(damage);
            }

            if (effects != null)
                effects.PlayTracer(muzzle.position, hit.point);
        }
        else
        {
            if (effects != null)
                effects.PlayTracer(
                    muzzle.position,
                    origin + direction * 3f
                );
        }
    }

    private void FireRay()
    {
        Vector3 origin = playerCamera.transform.position;

        Vector3 direction = playerCamera.transform.forward;

        // Add shotgun spread
        direction += Random.insideUnitSphere * spread;
        direction.Normalize();

        if (Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            range,
            hitLayers))
        {
            Damageable target = hit.collider.GetComponentInParent<Damageable>();

            if (target == null)
            {
                target = hit.collider.transform.root.GetComponentInChildren<Damageable>();
            }

            if (target != null)
            {
                target.TakeDamage(damage);
            }

            if (effects != null)
                effects.PlayTracer(muzzle.position, hit.point);
        }
        else
        {
            if (effects != null)
                effects.PlayTracer(
                    muzzle.position,
                    origin + direction * range
                );
        }
    }

    public int GetAmmo()
    {
        return ammo;
    }

    public void AddAmmo(int amount)
    {
        ammo += amount;

        if (ammo > maxAmmo)
        {
            ammo = maxAmmo;
        }
    }
}