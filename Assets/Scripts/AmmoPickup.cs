using UnityEngine;

public class AmmoPickup : MonoBehaviour
{
    public Weapon.WeaponType weaponType;
    public int ammoAmount = 10;

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Ammo pickup touched by: " + other.name);

        WeaponManager weaponManager =
            other.GetComponentInParent<WeaponManager>();

        if (weaponManager == null)
        {
            Debug.Log("No WeaponManager found!");
            return;
        }

        Weapon weapon = weaponManager.GetWeapon(weaponType);

        if (weapon == null)
        {
            Debug.Log("No weapon found of type: " + weaponType);
            return;
        }

        Debug.Log(
            "Giving " + ammoAmount +
            " ammo to " + weaponType +
            ". Before: " + weapon.ammo
        );

        weapon.AddAmmo(ammoAmount);

        Debug.Log(
            "After: " + weapon.ammo
        );

        Destroy(gameObject);
    }
}